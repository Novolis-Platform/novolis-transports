using Novolis.Transports.Torrent.PeerWireProtocol.Messages;

namespace Novolis.Transports.Torrent.PeerWireProtocol;

internal static class PeerUploadDriver
{
    public static void Run(Peer.PeerUploadBindings host)
    {
        var timeout = TimeSpan.FromMilliseconds(250);
        Piece? piece = null;

        while (!host.IsDisposed)
        {
            foreach (var message in host.DequeueUploadMessages())
                piece = ApplyUploadMessage(host, piece, message);

            Thread.Sleep(timeout);
        }
    }

    private static Piece? ApplyUploadMessage(Peer.PeerUploadBindings host, Piece? piece, PeerMessage message)
    {
        if (message is RequestMessage rm)
            return HandleRequest(host, piece, rm);

        if (message is InterestedMessage)
        {
            host.LeechingState = LeechingState.Interested;
            host.EnqueueSendMessage(new UnchokeMessage());
        }
        else if (message is UninterestedMessage)
        {
            host.LeechingState = LeechingState.Uninterested;
            host.EnqueueSendMessage(new ChokeMessage());
        }

        return piece;
    }

    private static Piece? HandleRequest(Peer.PeerUploadBindings host, Piece? piece, RequestMessage rm)
    {
        if (piece is null || piece.PieceIndex != rm.PieceIndex)
            piece = host.GetPiece(rm.PieceIndex);

        if (piece is null || piece.PieceLength <= rm.BlockOffset)
            return piece;

        var block = piece.GetBlock(rm.BlockOffset);
        host.EnqueueSendMessage(new PieceMessage(rm.PieceIndex, rm.BlockOffset, block.Length, block));
        return piece;
    }
}