using System.Diagnostics;
using Novolis.Transports.Torrent.PeerWireProtocol.Messages;
using Novolis.Transports.Torrent.PeerWireProtocol.TorrentEventArgs;

namespace Novolis.Transports.Torrent.PeerWireProtocol;

internal static class PeerDownloadDriver
{
    public static void Run(Peer.PeerDownloadBindings host)
    {
        var timeout = TimeSpan.FromMilliseconds(250);
        var chokeTimeout = TimeSpan.FromSeconds(10);
        var stopwatch = Stopwatch.StartNew();
        var state = new DownloadState();

        host.EnsurePieceBuffer();

        while (!host.IsDisposed)
        {
            if (host.IsTransferComplete)
                break;

            ProcessMessages(host, ref state);

            if (host.HandshakeState == HandshakeState.SendAndReceived)
                AdvanceSeeding(host, ref state, stopwatch, chokeTimeout, timeout);

            Thread.Sleep(timeout);
        }
    }

    private static void ProcessMessages(Peer.PeerDownloadBindings host, ref DownloadState state)
    {
        foreach (var message in host.DequeueDownloadMessages())
        {
            if (message is PieceMessage pm)
                ApplyPieceMessage(ref state, pm, host.BlockLength);
            else if (message is ChokeMessage)
                state.OnChoked(host);
            else if (message is UnchokeMessage)
                state.OnUnchoked(host);
        }
    }

    private static void ApplyPieceMessage(ref DownloadState state, PieceMessage pm, int blockLength)
    {
        var piece = state.Piece;
        if (piece is null)
            return;

        if (piece.PieceIndex != pm.PieceIndex)
            return;

        if (piece.BitField[pm.BlockOffset / blockLength])
            return;

        piece.PutBlock(pm.BlockOffset);
        if (piece.IsCompleted || piece.IsCorrupted)
            state.Piece = null;
    }

    private static void AdvanceSeeding(
        Peer.PeerDownloadBindings host,
        ref DownloadState state,
        Stopwatch stopwatch,
        TimeSpan chokeTimeout,
        TimeSpan timeout)
    {
        if (host.SeedingState == SeedingState.Choked)
            HandleChoked(host, ref state, stopwatch, chokeTimeout, timeout);
        else if (host.SeedingState == SeedingState.Unchoked)
            HandleUnchoked(host, ref state);
    }

    private static void HandleChoked(
        Peer.PeerDownloadBindings host,
        ref DownloadState state,
        Stopwatch stopwatch,
        TimeSpan chokeTimeout,
        TimeSpan timeout)
    {
        if (stopwatch.Elapsed <= chokeTimeout)
        {
            Thread.Sleep(timeout);
            return;
        }

        host.EnqueueSendMessage(new InterestedMessage());
        if (++state.UnchokeMessagesSent > 10)
            host.RaiseCommunicationError(
                $"Choked for more than {TimeSpan.FromSeconds(chokeTimeout.TotalSeconds * 10)}.",
                disconnect: true);

        stopwatch.Restart();
    }

    private static void HandleUnchoked(Peer.PeerDownloadBindings host, ref DownloadState state)
    {
        if (state.Piece is not null)
        {
            RequestMissingBlocks(host, state.Piece);
            return;
        }

        if (!TryCheckoutPiece(host, ref state))
            return;

        if (state.Piece is not null)
            RequestMissingBlocks(host, state.Piece);
    }

    private static bool TryCheckoutPiece(Peer.PeerDownloadBindings host, ref DownloadState state)
    {
        var pieceIndex = host.GetNextRequestablePiece();
        if (pieceIndex < 0)
            return false;

        state.EnsureBuffers(host, pieceIndex);
        state.Piece = host.CheckOutPiece(pieceIndex, state.PieceData, state.BitFieldData);
        if (state.Piece is not null)
            host.SetCommunicatorPieceData(state.PieceData);

        return state.Piece is not null;
    }

    private static void RequestMissingBlocks(Peer.PeerDownloadBindings host, Piece piece)
    {
        for (var i = 0; i < piece.BitField.Length; i++)
        {
            if (piece.BitField[i])
                continue;

            var offset = (int)piece.GetBlockOffset(i);
            var length = (int)piece.GetBlockLength(piece.GetBlockOffset(i));
            host.EnqueueSendMessage(new RequestMessage(piece.PieceIndex, offset, length));
        }
    }

    private sealed class DownloadState
    {
        public Piece? Piece;
        public bool[] BitFieldData = Array.Empty<bool>();
        public byte[] PieceData = Array.Empty<byte>();
        public int UnchokeMessagesSent;

        public void OnChoked(Peer.PeerDownloadBindings host)
        {
            host.MarkChoked();
            Piece = null;
        }

        public void OnUnchoked(Peer.PeerDownloadBindings host)
        {
            host.MarkUnchoked();
            UnchokeMessagesSent = 0;
        }

        public void EnsureBuffers(Peer.PeerDownloadBindings host, int pieceIndex)
        {
            var pieceLength = host.GetPieceLength(pieceIndex);
            if (PieceData.LongLength != pieceLength)
                PieceData = new byte[(int)pieceLength];

            var blockCount = host.GetBlockCount(pieceIndex);
            if (BitFieldData.Length != blockCount)
                BitFieldData = new bool[blockCount];
        }
    }
}