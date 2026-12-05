namespace Novolis.Transports.Torrent;

internal static class TorrentSingleFileCreateValidator
{
    public static void ValidateInputs(string filePath, string torrentPath, long pieceLength, IReadOnlyList<Uri> announces)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(torrentPath);
        if (!File.Exists(filePath))
            throw new FileNotFoundException("Payload file not found.", filePath);
        if (pieceLength <= 0)
            throw new ArgumentOutOfRangeException(nameof(pieceLength));
        if (announces.Count == 0)
            throw new ArgumentException("At least one announce URL is required.", nameof(announces));
    }

    public static long RequireNonEmptyPayloadLength(string filePath)
    {
        var length = new FileInfo(filePath).Length;
        if (length <= 0)
            throw new InvalidOperationException("Payload file is empty.");

        return length;
    }
}