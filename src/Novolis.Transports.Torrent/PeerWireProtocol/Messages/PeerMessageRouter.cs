namespace Novolis.Transports.Torrent.PeerWireProtocol.Messages;

internal static class PeerMessageRouter
{
    public static bool TryDecodePayload(
        byte messageId,
        byte[] buffer,
        ref int offset,
        int offsetTo,
        out PeerMessage? message,
        out bool isIncomplete)
    {
        message = null;
        isIncomplete = false;

        return messageId switch
        {
            ChokeMessage.MessageId => TryChoke(buffer, ref offset, offsetTo, out message, out isIncomplete),
            UnchokeMessage.MessageId => TryUnchoke(buffer, ref offset, offsetTo, out message, out isIncomplete),
            InterestedMessage.MessageId => TryInterested(buffer, ref offset, offsetTo, out message, out isIncomplete),
            UninterestedMessage.MessageId => TryUninterested(buffer, ref offset, offsetTo, out message, out isIncomplete),
            HaveMessage.MessageId => TryHave(buffer, ref offset, offsetTo, out message, out isIncomplete),
            BitFieldMessage.MessageId => TryBitfield(buffer, ref offset, offsetTo, out message, out isIncomplete),
            RequestMessage.MessageId => TryRequest(buffer, ref offset, offsetTo, out message, out isIncomplete),
            CancelMessage.MessageId => TryCancel(buffer, ref offset, offsetTo, out message, out isIncomplete),
            PortMessage.MessageId => TryPort(buffer, ref offset, offsetTo, out message, out isIncomplete),
            PieceMessage.MessageId => TryPiece(buffer, ref offset, offsetTo, out message, out isIncomplete),
            _ => TryHandshake(buffer, ref offset, offsetTo, out message, out isIncomplete),
        };
    }

    private static bool TryChoke(byte[] buffer, ref int offset, int offsetTo, out PeerMessage? message, out bool isIncomplete)
    {
        ChokeMessage decoded;
        ChokeMessage.TryDecode(buffer, ref offset, offsetTo, out decoded, out isIncomplete);
        message = decoded;
        return decoded is not null;
    }

    private static bool TryUnchoke(byte[] buffer, ref int offset, int offsetTo, out PeerMessage? message, out bool isIncomplete)
    {
        UnchokeMessage decoded;
        UnchokeMessage.TryDecode(buffer, ref offset, offsetTo, out decoded, out isIncomplete);
        message = decoded;
        return decoded is not null;
    }

    private static bool TryInterested(byte[] buffer, ref int offset, int offsetTo, out PeerMessage? message, out bool isIncomplete)
    {
        InterestedMessage decoded;
        InterestedMessage.TryDecode(buffer, ref offset, offsetTo, out decoded, out isIncomplete);
        message = decoded;
        return decoded is not null;
    }

    private static bool TryUninterested(byte[] buffer, ref int offset, int offsetTo, out PeerMessage? message, out bool isIncomplete)
    {
        UninterestedMessage decoded;
        UninterestedMessage.TryDecode(buffer, ref offset, offsetTo, out decoded, out isIncomplete);
        message = decoded;
        return decoded is not null;
    }

    private static bool TryHave(byte[] buffer, ref int offset, int offsetTo, out PeerMessage? message, out bool isIncomplete)
    {
        HaveMessage decoded;
        HaveMessage.TryDecode(buffer, ref offset, offsetTo, out decoded, out isIncomplete);
        message = decoded;
        return decoded is not null;
    }

    private static bool TryBitfield(byte[] buffer, ref int offset, int offsetTo, out PeerMessage? message, out bool isIncomplete)
    {
        BitFieldMessage decoded;
        BitFieldMessage.TryDecode(buffer, ref offset, offsetTo, out decoded, out isIncomplete);
        message = decoded;
        return decoded is not null;
    }

    private static bool TryRequest(byte[] buffer, ref int offset, int offsetTo, out PeerMessage? message, out bool isIncomplete)
    {
        RequestMessage decoded;
        RequestMessage.TryDecode(buffer, ref offset, offsetTo, out decoded, out isIncomplete);
        message = decoded;
        return decoded is not null;
    }

    private static bool TryCancel(byte[] buffer, ref int offset, int offsetTo, out PeerMessage? message, out bool isIncomplete)
    {
        CancelMessage decoded;
        CancelMessage.TryDecode(buffer, ref offset, offsetTo, out decoded, out isIncomplete);
        message = decoded;
        return decoded is not null;
    }

    private static bool TryPort(byte[] buffer, ref int offset, int offsetTo, out PeerMessage? message, out bool isIncomplete)
    {
        PortMessage decoded;
        PortMessage.TryDecode(buffer, ref offset, offsetTo, out decoded, out isIncomplete);
        message = decoded;
        return decoded is not null;
    }

    private static bool TryPiece(byte[] buffer, ref int offset, int offsetTo, out PeerMessage? message, out bool isIncomplete)
    {
        PieceMessage decoded;
        PieceMessage.TryDecode(buffer, ref offset, offsetTo, out decoded, out isIncomplete);
        message = decoded;
        return decoded is not null;
    }

    private static bool TryHandshake(byte[] buffer, ref int offset, int offsetTo, out PeerMessage? message, out bool isIncomplete)
    {
        HandshakeMessage decoded;
        HandshakeMessage.TryDecode(buffer, ref offset, offsetTo, out decoded, out isIncomplete);
        message = decoded;
        return decoded is not null;
    }
}