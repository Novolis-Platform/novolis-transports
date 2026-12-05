namespace Novolis.Transports.Torrent.BEncoding;

internal static class BEncodedListEncoder
{
    public static int EncodeItems(IReadOnlyList<BEncodedValue> items, byte[] buffer, int offset)
    {
        buffer[offset] = (byte)'l';
        var written = 1 + EncodeElements(items, buffer, offset + 1);
        buffer[offset + written] = (byte)'e';
        return written + 1;
    }

    private static int EncodeElements(IReadOnlyList<BEncodedValue> items, byte[] buffer, int offset)
    {
        var written = 0;
        for (var i = 0; i < items.Count; i++)
            written += items[i].Encode(buffer, offset + written);
        return written;
    }
}