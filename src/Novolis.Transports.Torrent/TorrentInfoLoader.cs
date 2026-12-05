using System.Collections.ObjectModel;
using System.Text;
using Novolis.Transports.Torrent.BEncoding;
using Novolis.Transports.Torrent.Exceptions;
using Novolis.Transports.Torrent.Extensions;
using Novolis.Transports.Torrent.PeerWireProtocol.Messages;

namespace Novolis.Transports.Torrent;

internal static class TorrentInfoLoader
{
    private static readonly BEncodedString InfoKey = new("info");
    private static readonly BEncodedString PieceLengthKey = new("piece length");
    private static readonly BEncodedString PiecesKey = new("pieces");
    private static readonly BEncodedString PrivateKey = new("private");
    private static readonly BEncodedString NameKey = new("name");
    private static readonly BEncodedString LengthKey = new("length");
    private static readonly BEncodedString Md5SumKey = new("md5sum");
    private static readonly BEncodedString FilesKey = new("files");
    private static readonly BEncodedString PathKey = new("path");
    private static readonly BEncodedString AnnounceKey = new("announce");
    private static readonly BEncodedString AnnounceListKey = new("announce-list");
    private static readonly BEncodedString CreationDateKey = new("creation date");
    private static readonly BEncodedString CommentKey = new("comment");
    private static readonly BEncodedString CreatedByKey = new("created by");
    private static readonly BEncodedString EncodingKey = new("encoding");

    public static bool TryLoad(byte[] data, out TorrentInfo torrentInfo)
    {
        torrentInfo = null!;

        BEncodedValue value;
        try
        {
            value = BEncodedValue.Decode(data);
        }
        catch (BEncodingException)
        {
            return false;
        }

        if (value is not BEncodedDictionary general)
            return false;

        return TryBuild(general, out torrentInfo);
    }

    private static bool TryBuild(BEncodedDictionary general, out TorrentInfo torrentInfo)
    {
        torrentInfo = null!;
        if (!general.ContainsKey(InfoKey) || general[InfoKey] is not BEncodedDictionary info)
            return false;

        if (!TryReadPieceLength(info, out var pieceLength))
            return false;

        if (!TryReadPieceHashes(info, out var pieceHashes))
            return false;

        var isPrivate = ReadIsPrivate(info);
        if (!TryReadFiles(info, out var files))
            return false;

        if (!TryReadPrimaryAnnounce(general, out var announceList))
            return false;

        MergeAnnounceList(general, announceList);
        ReadOptionalTopLevel(general, out var creationDate, out var comment, out var createdBy, out var encoding);

        torrentInfo = new TorrentInfo(
            general,
            info.Encode().CalculateSha1Hash().ToHexaDecimalString(),
            pieceLength,
            new ReadOnlyCollection<string>(pieceHashes),
            isPrivate,
            new ReadOnlyCollection<Uri>(announceList),
            creationDate,
            comment,
            createdBy,
            encoding,
            new ReadOnlyCollection<TorrentFileInfo>(files));

        return true;
    }

    private static bool TryReadPieceLength(BEncodedDictionary info, out long pieceLength)
    {
        pieceLength = 0;
        if (info.ContainsKey(PieceLengthKey) && info[PieceLengthKey] is BEncodedNumber n)
        {
            pieceLength = n.Number;
            return true;
        }

        return false;
    }

    private static bool TryReadPieceHashes(BEncodedDictionary info, out List<string> pieceHashes)
    {
        pieceHashes = new List<string>();
        if (!info.ContainsKey(PiecesKey) || info[PiecesKey] is not BEncodedString pieces)
            return false;

        var bytes = pieces.TextBytes;
        if (bytes.Length % 20 != 0)
            return false;

        for (var i = 0; i < bytes.Length; i += 20)
        {
            var tmpBytes = new byte[20];
            Array.Copy(bytes, i, tmpBytes, 0, tmpBytes.Length);
            pieceHashes.Add(tmpBytes.ToHexaDecimalString());
        }

        return pieceHashes.Count > 0;
    }

    private static bool ReadIsPrivate(BEncodedDictionary info) =>
        info.ContainsKey(PrivateKey)
        && info[PrivateKey] is BEncodedNumber n
        && n.Number == 1;

    private static bool TryReadFiles(BEncodedDictionary info, out List<TorrentFileInfo> files)
    {
        files = new List<TorrentFileInfo>();
        if (TryReadSingleFile(info, out var single))
        {
            files.Add(single);
            return true;
        }

        return TryReadMultiFile(info, files);
    }

    private static bool TryReadSingleFile(BEncodedDictionary info, out TorrentFileInfo file)
    {
        file = null!;
        if (!info.ContainsKey(NameKey) || info[NameKey] is not BEncodedString name)
            return false;
        if (!info.ContainsKey(LengthKey) || info[LengthKey] is not BEncodedNumber length)
            return false;

        var fileHash = ReadOptionalMd5(info);
        file = new TorrentFileInfo(name.Text, fileHash, length.Number);
        return true;
    }

    private static bool TryReadMultiFile(BEncodedDictionary info, List<TorrentFileInfo> files)
    {
        if (!info.ContainsKey(NameKey) || info[NameKey] is not BEncodedString rootName)
            return false;
        if (!info.ContainsKey(FilesKey) || info[FilesKey] is not BEncodedList fileEntries)
            return false;

        var root = rootName.Text;
        foreach (var item in fileEntries)
        {
            if (!TryReadMultiFileEntry(root, item, out var entry))
                return false;

            files.Add(entry);
        }

        return files.Count > 0;
    }

    private static bool TryReadMultiFileEntry(string root, BEncodedValue item, out TorrentFileInfo file)
    {
        file = null!;
        if (item is not BEncodedDictionary dict)
            return false;
        if (!dict.ContainsKey(PathKey) || dict[PathKey] is not BEncodedList pathList)
            return false;
        if (!pathList.All(x => x is BEncodedString))
            return false;
        if (!dict.ContainsKey(LengthKey) || dict[LengthKey] is not BEncodedNumber length)
            return false;

        var segments = pathList.Select(x => x.As<BEncodedString>().Text).ToArray();
        var filePath = Path.Combine(root, Path.Combine(segments));
        var fileHash = dict.ContainsKey(Md5SumKey) && dict[Md5SumKey] is BEncodedString md5 ? md5.Text : null;
        file = new TorrentFileInfo(filePath, fileHash, length.Number);
        return true;
    }

    private static string? ReadOptionalMd5(BEncodedDictionary info) =>
        info.ContainsKey(Md5SumKey) && info[Md5SumKey] is BEncodedString md5 ? md5.Text : null;

    private static bool TryReadPrimaryAnnounce(BEncodedDictionary general, out List<Uri> announceList)
    {
        announceList = new List<Uri>();
        if (!general.ContainsKey(AnnounceKey) || general[AnnounceKey] is not BEncodedString announce)
            return false;

        return Uri.TryCreate(announce.Text, UriKind.Absolute, out var tmpUri)
            && announceList.Append(tmpUri).Count == 1;
    }

    private static void MergeAnnounceList(BEncodedDictionary general, List<Uri> announceList)
    {
        if (!general.ContainsKey(AnnounceListKey) || general[AnnounceListKey] is not BEncodedList tiers)
            return;

        foreach (var item in tiers)
        {
            if (item is not BEncodedList tier)
                continue;

            foreach (var item2 in tier)
            {
                if (Uri.TryCreate(item2.As<BEncodedString>().Text, UriKind.Absolute, out var tmpUri))
                    announceList.Add(tmpUri);
            }
        }

        var distinct = announceList.Select(x => x.AbsoluteUri).Distinct().Select(x => new Uri(x)).ToList();
        announceList.Clear();
        announceList.AddRange(distinct);
    }

    private static void ReadOptionalTopLevel(
        BEncodedDictionary general,
        out DateTime? creationDate,
        out string? comment,
        out string? createdBy,
        out Encoding encoding)
    {
        creationDate = null;
        comment = null;
        createdBy = null;
        encoding = Encoding.ASCII;

        if (general.ContainsKey(CreationDateKey) && general[CreationDateKey] is BEncodedNumber cd)
            creationDate = new DateTime(1970, 1, 1, 0, 0, 0, 0).AddSeconds(cd.Number).ToLocalTime();

        if (general.ContainsKey(CommentKey) && general[CommentKey] is BEncodedString c)
            comment = c.Text;

        if (general.ContainsKey(CreatedByKey) && general[CreatedByKey] is BEncodedString cb)
            createdBy = cb.Text;

        if (general.ContainsKey(EncodingKey) && general[EncodingKey] is BEncodedString enc
            && enc.Text == "UTF8")
            encoding = Encoding.UTF8;
    }
}