using Novolis.Transports.Torrent.BEncoding;
using Novolis.Transports.Torrent.Extensions;

namespace Novolis.Transports.Torrent;

/// <summary>
///     Creates single-file <c>.torrent</c> metadata (BEncode) for dogfood and tests.
/// </summary>
public static class TorrentCreator
{
    /// <summary>
    ///     Builds a single-file torrent for <paramref name="filePath"/> and writes it to <paramref name="torrentPath"/>.
    /// </summary>
    public static TorrentInfo CreateSingleFile(
        string filePath,
        string torrentPath,
        long pieceLength = 256 * 1024,
        IEnumerable<Uri>? announceUrls = null,
        string? comment = null)
    {
        var announces = (announceUrls ?? DefaultAnnounceUrls()).ToList();
        TorrentSingleFileCreateValidator.ValidateInputs(filePath, torrentPath, pieceLength, announces);

        var name = Path.GetFileName(filePath);
        var length = TorrentSingleFileCreateValidator.RequireNonEmptyPayloadLength(filePath);

        var pieceHashes = TorrentPieceHashBuilder.BuildFromFile(filePath, pieceLength);
        var info = TorrentSingleFileMetadataBuilder.BuildInfo(name, length, pieceLength, pieceHashes);
        var root = TorrentSingleFileMetadataBuilder.BuildRoot(announces, info, name, comment);

        var encoded = root.Encode();
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(torrentPath))!);
        File.WriteAllBytes(torrentPath, encoded);

        if (!TorrentInfo.TryLoad(encoded, out var torrent) || torrent is null)
            throw new InvalidOperationException("Created torrent failed to parse.");

        return torrent;
    }

    static IEnumerable<Uri> DefaultAnnounceUrls() =>
    [
        new Uri("udp://tracker.opentrackr.org:1337/announce"),
        new Uri("udp://open.stealth.si:80/announce"),
        // openbittorrent.com returns HTTP 403; opentrackr speaks HTTP on the same host/port as UDP.
        new Uri("http://tracker.opentrackr.org:1337/announce")
    ];
}
