namespace Novolis.Transports.Torrent.PeerWireProtocol.Messages;

internal static class PeerWireBlockPayloadDecoder
{
    public static bool TryDecode(
        byte[] buffer,
        ref int offsetFrom,
        int offsetTo,
        int expectedMessageLength,
        byte expectedMessageId,
        int payloadByteCount,
        out int pieceIndex,
        out int blockOffset,
        out int blockLength,
        out bool isIncomplete)
    {
        pieceIndex = 0;
        blockOffset = 0;
        blockLength = 0;
        isIncomplete = false;

        if (!CanReadPayload(buffer, offsetFrom, offsetTo, payloadByteCount))
            return false;

        if (!TryReadBlockFields(
                buffer,
                ref offsetFrom,
                offsetTo,
                expectedMessageLength,
                expectedMessageId,
                out pieceIndex,
                out blockOffset,
                out blockLength,
                out isIncomplete))
            return false;

        return true;
    }

    private static bool TryReadBlockFields(
        byte[] buffer,
        ref int offsetFrom,
        int offsetTo,
        int expectedMessageLength,
        byte expectedMessageId,
        out int pieceIndex,
        out int blockOffset,
        out int blockLength,
        out bool isIncomplete)
    {
        pieceIndex = 0;
        blockOffset = 0;
        blockLength = 0;
        isIncomplete = false;

        var cursor = offsetFrom;
        var messageLength = Message.ReadInt(buffer, ref cursor);
        var messageId = Message.ReadByte(buffer, ref cursor);
        pieceIndex = Message.ReadInt(buffer, ref cursor);
        blockOffset = Message.ReadInt(buffer, ref cursor);
        blockLength = Message.ReadInt(buffer, ref cursor);

        if (!IsValidBlockHeader(messageLength, messageId, expectedMessageLength, expectedMessageId, pieceIndex, blockOffset, blockLength))
            return false;

        if (cursor > offsetTo)
        {
            isIncomplete = true;
            return false;
        }

        offsetFrom = cursor;
        return true;
    }

    private static bool CanReadPayload(byte[]? buffer, int offsetFrom, int offsetTo, int payloadByteCount) =>
        buffer is not null
        && buffer.Length >= offsetFrom + payloadByteCount
        && offsetFrom >= 0
        && offsetTo >= offsetFrom
        && offsetTo <= buffer.Length;

    private static bool IsValidBlockHeader(
        int messageLength,
        byte messageId,
        int expectedMessageLength,
        byte expectedMessageId,
        int pieceIndex,
        int blockOffset,
        int blockLength) =>
        messageLength == expectedMessageLength
        && messageId == expectedMessageId
        && pieceIndex >= 0
        && blockOffset >= 0
        && blockLength >= 0;
}