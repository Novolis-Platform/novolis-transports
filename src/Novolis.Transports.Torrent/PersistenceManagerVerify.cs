using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Novolis.Transports.Torrent.Extensions;
using Novolis.Transports.Torrent.PeerWireProtocol;

namespace Novolis.Transports.Torrent;

internal static class PersistenceManagerVerify
{
    public delegate void StreamIo(FileStream stream, long offset, int length, byte[] buffer, int bufferOffset);

    public delegate PieceStatus StatusResolver(bool ignore, bool download, string pieceHash, string calculatedPieceHash);

    public static PieceStatus[] VerifyPieces(
        IEnumerable<string> pieceHashes,
        long pieceLength,
        Dictionary<TorrentFileInfo, FileStream> files,
        StreamIo read,
        StatusResolver getStatus)
    {
        var bitField = new PieceStatus[pieceHashes.Count()];
        var pieceData = new byte[pieceLength];
        long previousPieceIndex = 0;
        var pieceOffset = 0;
        var ignore = false;
        var download = false;
        long torrentStartOffset = 0;

        foreach (var file in files)
        {
            VerifyFilePieces(
                file,
                read,
                getStatus,
                pieceHashes,
                pieceLength,
                torrentStartOffset,
                bitField,
                pieceData,
                ref previousPieceIndex,
                ref pieceOffset,
                ref ignore,
                ref download,
                out torrentStartOffset);
        }

        SealLastPiece(bitField, pieceHashes, pieceData, getStatus, previousPieceIndex, pieceOffset, ignore, download);

        return bitField;
    }

    private static void VerifyFilePieces(
        KeyValuePair<TorrentFileInfo, FileStream> file,
        StreamIo read,
        StatusResolver getStatus,
        IEnumerable<string> pieceHashes,
        long pieceLength,
        long torrentStartOffset,
        PieceStatus[] bitField,
        byte[] pieceData,
        ref long previousPieceIndex,
        ref int pieceOffset,
        ref bool ignore,
        ref bool download,
        out long nextTorrentStartOffset)
    {
        var torrentEndOffset = torrentStartOffset + file.Key.Length;
        PersistencePieceLayout.TryGetPieceRange(torrentStartOffset, torrentEndOffset, pieceLength, out var pieceStart, out var pieceEnd);

        Debug.WriteLine($"verifying file {file.Value.Name}");

        for (var pieceIndex = pieceStart; pieceIndex <= pieceEnd; pieceIndex++)
        {
            (previousPieceIndex, pieceOffset, ignore, download) = AdvancePieceWindow(
                bitField,
                pieceHashes,
                pieceData,
                getStatus,
                pieceIndex,
                previousPieceIndex,
                pieceOffset,
                ignore,
                download);

            pieceOffset = AccumulatePieceBytes(
                file,
                read,
                pieceIndex,
                pieceStart,
                pieceLength,
                torrentStartOffset,
                pieceData,
                pieceOffset,
                ref ignore,
                ref download);
        }

        nextTorrentStartOffset = torrentEndOffset;
    }

    private static void SealLastPiece(
        PieceStatus[] bitField,
        IEnumerable<string> pieceHashes,
        byte[] pieceData,
        StatusResolver getStatus,
        long previousPieceIndex,
        int pieceOffset,
        bool ignore,
        bool download) =>
        bitField[previousPieceIndex] = getStatus(
            ignore,
            download,
            pieceHashes.ElementAt((int)previousPieceIndex),
            pieceData.CalculateSha1Hash(0, pieceOffset).ToHexaDecimalString());

    private static (long PreviousPieceIndex, int PieceOffset, bool Ignore, bool Download) AdvancePieceWindow(
        PieceStatus[] bitField,
        IEnumerable<string> pieceHashes,
        byte[] pieceData,
        StatusResolver getStatus,
        long pieceIndex,
        long previousPieceIndex,
        int pieceOffset,
        bool ignore,
        bool download)
    {
        if (pieceIndex <= previousPieceIndex)
            return (previousPieceIndex, pieceOffset, ignore, download);

        bitField[previousPieceIndex] = getStatus(
            ignore,
            download,
            pieceHashes.ElementAt((int)previousPieceIndex),
            pieceData.CalculateSha1Hash(0, pieceOffset).ToHexaDecimalString());

        return (pieceIndex, 0, false, false);
    }

    private static int AccumulatePieceBytes(
        KeyValuePair<TorrentFileInfo, FileStream> file,
        StreamIo read,
        long pieceIndex,
        long pieceStart,
        long pieceLength,
        long torrentStartOffset,
        byte[] pieceData,
        int pieceOffset,
        ref bool ignore,
        ref bool download)
    {
        var fileOffset = PersistencePieceLayout.ComputeFileOffset(pieceIndex, pieceStart, pieceLength, torrentStartOffset);
        var length = (int)Math.Min(pieceLength - pieceOffset, file.Key.Length - fileOffset);

        if (file.Key.Download)
        {
            read(file.Value, fileOffset, length, pieceData, pieceOffset);
            download = true;
        }
        else
        {
            ignore = true;
        }

        ignore = ignore && !file.Key.Download;
        download = download || file.Key.Download;
        return pieceOffset + length;
    }
}