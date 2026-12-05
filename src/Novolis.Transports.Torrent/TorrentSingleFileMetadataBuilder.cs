using Novolis.Transports.Torrent.BEncoding;

namespace Novolis.Transports.Torrent;

internal static class TorrentSingleFileMetadataBuilder
{
    public static BEncodedDictionary BuildInfo(string name, long length, long pieceLength, byte[] pieceHashes) =>
        new()
        {
            [new BEncodedString("piece length")] = new BEncodedNumber(pieceLength),
            [new BEncodedString("pieces")] = new BEncodedString(pieceHashes),
            [new BEncodedString("name")] = new BEncodedString(name),
            [new BEncodedString("length")] = new BEncodedNumber(length),
        };

    public static BEncodedDictionary BuildRoot(IReadOnlyList<Uri> announces, BEncodedDictionary info, string fileName, string? comment)
    {
        var announceList = new BEncodedList();
        foreach (var uri in announces.DistinctBy(u => u.AbsoluteUri))
            announceList.Add(new BEncodedList { new BEncodedString(uri.AbsoluteUri) });

        return new BEncodedDictionary
        {
            [new BEncodedString("announce")] = new BEncodedString(announces[0].AbsoluteUri),
            [new BEncodedString("announce-list")] = announceList,
            [new BEncodedString("creation date")] = new BEncodedNumber(DateTimeOffset.UtcNow.ToUnixTimeSeconds()),
            [new BEncodedString("created by")] = new BEncodedString("Novolis.Transports.Torrent"),
            [new BEncodedString("comment")] = new BEncodedString(comment ?? $"Novolis dogfood torrent for {fileName}"),
            [new BEncodedString("encoding")] = new BEncodedString("UTF8"),
            [new BEncodedString("info")] = info,
        };
    }
}