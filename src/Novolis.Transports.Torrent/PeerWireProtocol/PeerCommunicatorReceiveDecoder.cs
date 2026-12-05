using Novolis.Transports.Torrent.PeerWireProtocol.Messages;
using Novolis.Transports.Torrent.PeerWireProtocol.TorrentEventArgs;

namespace Novolis.Transports.Torrent.PeerWireProtocol;

internal sealed class PeerCommunicatorReceiveDecoder
{
    private readonly Action<object?, PeerMessgeReceivedEventArgs> onMessage;

    public PeerCommunicatorReceiveDecoder(Action<object?, PeerMessgeReceivedEventArgs> onMessage) =>
        this.onMessage = onMessage;

    public void DecodeAvailable(AsyncReadData data, byte[]? pieceData, object sender)
    {
        var offset = data.OffsetStart;
        while (offset <= data.OffsetEnd)
        {
            if (TryDecodeOne(data, pieceData, sender, ref offset, out var isIncomplete))
                data.OffsetStart = offset;
            else if (isIncomplete)
                break;
            else
                offset++;
        }
    }

    private bool TryDecodeOne(
        AsyncReadData data,
        byte[]? pieceData,
        object sender,
        ref int offset,
        out bool isIncomplete)
    {
        isIncomplete = false;
        if (PieceMessage.TryDecode(data.Buffer, ref offset, data.OffsetEnd, out var pieceMessage, out isIncomplete, pieceData))
        {
            onMessage(sender, new PeerMessgeReceivedEventArgs(pieceMessage));
            return true;
        }

        if (PeerMessage.TryDecode(data.Buffer, ref offset, data.OffsetEnd, out var message, out isIncomplete))
        {
            onMessage(sender, new PeerMessgeReceivedEventArgs(message));
            return true;
        }

        return false;
    }

    public static void CompactBuffer(AsyncReadData data)
    {
        if (data.OffsetStart == data.OffsetEnd)
        {
            data.OffsetStart = 0;
            data.OffsetEnd = 0;
            return;
        }

        if (data.OffsetStart > 0 && data.OffsetStart < data.OffsetEnd)
        {
            ShiftBufferLeft(data);
            return;
        }

        if (data.OffsetStart > data.OffsetEnd)
            throw new InvalidOperationException("Invalid buffer offsets.");
    }

    private static void ShiftBufferLeft(AsyncReadData data)
    {
        for (var i = data.OffsetStart; i < data.OffsetEnd; i++)
            data.Buffer[i - data.OffsetStart] = data.Buffer[i];

        data.OffsetEnd -= data.OffsetStart;
        data.OffsetStart = 0;
    }
}