namespace Novolis.Transports.Torrent.BEncoding;

internal static class BEncodedNumberEncoder
{
    public static int Encode(long number, byte[] buffer, int offset)
    {
        var written = WritePrefix(buffer, offset, ref number);
        written = AppendCoreDigits(buffer, written, number);
        buffer[written++] = (byte)'e';
        return written - offset;
    }

    private static int WritePrefix(byte[] buffer, int offset, ref long number)
    {
        var written = offset;
        buffer[written++] = (byte)'i';
        if (number >= 0)
            return written;

        buffer[written++] = (byte)'-';
        number = -number;
        return written;
    }

    private static int AppendCoreDigits(byte[] buffer, int written, long number)
    {
        written = AppendReversedDigits(buffer, written, number);
        if (number == 0)
            buffer[written++] = (byte)'0';
        return AppendTrailingZeros(buffer, written, number);
    }

    private static int AppendReversedDigits(byte[] buffer, int written, long number)
    {
        var reversed = BuildReversedDigits(number);
        return WriteReversedDigits(buffer, written, reversed);
    }

    private static long BuildReversedDigits(long number)
    {
        long reversed = 0;
        for (var i = number; i != 0; i /= 10)
            reversed = reversed * 10 + i % 10;
        return reversed;
    }

    private static int WriteReversedDigits(byte[] buffer, int written, long reversed)
    {
        for (var i = reversed; i != 0; i /= 10)
            buffer[written++] = (byte)(i % 10 + '0');
        return written;
    }

    private static int AppendTrailingZeros(byte[] buffer, int written, long number)
    {
        for (var i = number; i % 10 == 0 && number != 0; i /= 10)
            buffer[written++] = (byte)'0';
        return written;
    }
}