namespace Novolis.Transports.Torrent.PeerWireProtocol.Messages;

internal static class PieceMessagePayloadDecoder
{
    private const int MessageLengthLength = 4;
    private const int MessageIdLength = 1;
    private const int PieceIndexLength = 4;
    private const int BlockOffsetLength = 4;
    private const int HeaderAfterLength = MessageIdLength + PieceIndexLength + BlockOffsetLength;

    public static bool TryDecode(
        byte[] buffer,
        ref int offsetFrom,
        int offsetTo,
        byte expectedMessageId,
        out int pieceIndex,
        out int blockOffset,
        out int blockDataLength,
        out bool isIncomplete)
    {
        pieceIndex = 0;
        blockOffset = 0;
        blockDataLength = 0;
        isIncomplete = false;

        var cursor = offsetFrom;
        if (!HasMinimumHeader(buffer, cursor, offsetTo))
            return false;

        var messageLength = Message.ReadInt(buffer, ref cursor);
        var messageId = Message.ReadByte(buffer, ref cursor);
        pieceIndex = Message.ReadInt(buffer, ref cursor);
        blockOffset = Message.ReadInt(buffer, ref cursor);
        blockDataLength = messageLength - HeaderAfterLength;

        if (!IsValidHeader(messageLength, messageId, expectedMessageId, pieceIndex, blockOffset, blockDataLength))
            return false;

        if (cursor + blockDataLength > offsetTo)
        {
            isIncomplete = true;
            return false;
        }

        offsetFrom = cursor;
        return true;
    }

    private static bool HasMinimumHeader(byte[]? buffer, int offsetFrom, int offsetTo) =>
        buffer is not null
        && buffer.Length > offsetFrom + MessageLengthLength + HeaderAfterLength
        && offsetFrom >= 0
        && offsetFrom < buffer.Length
        && offsetTo >= offsetFrom
        && offsetTo <= buffer.Length;

    private static bool IsValidHeader(
        int messageLength,
        byte messageId,
        byte expectedMessageId,
        int pieceIndex,
        int blockOffset,
        int blockDataLength) =>
        messageLength > HeaderAfterLength
        && messageId == expectedMessageId
        && pieceIndex >= 0
        && blockOffset >= 0
        && blockDataLength >= 0;
}