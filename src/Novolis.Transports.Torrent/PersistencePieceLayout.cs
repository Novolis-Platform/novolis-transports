using System.Collections.Generic;

namespace Novolis.Transports.Torrent;

internal static class PersistencePieceLayout
{
    public static void ComputePieceByteLength(
        long pieceIndex,
        long pieceLength,
        IEnumerable<KeyValuePair<TorrentFileInfo, FileStream>> files,
        out int totalLength)
    {
        long torrentStartOffset = 0;
        totalLength = 0;

        foreach (var file in files)
        {
            var torrentEndOffset = torrentStartOffset + file.Key.Length;
            if (!TryGetPieceRange(torrentStartOffset, torrentEndOffset, pieceLength, out var pieceStart, out var pieceEnd))
            {
                torrentStartOffset = torrentEndOffset;
                continue;
            }

            if (pieceIndex >= pieceStart && pieceIndex <= pieceEnd)
            {
                var fileOffset = ComputeFileOffset(pieceIndex, pieceStart, pieceLength, torrentStartOffset);
                totalLength += (int)Math.Min(pieceLength - totalLength, file.Key.Length - fileOffset);
            }
            else if (pieceIndex < pieceStart)
            {
                break;
            }

            torrentStartOffset = torrentEndOffset;
        }
    }

    public static void ComputePieceByteLength(
        long pieceIndex,
        long pieceLength,
        IEnumerable<TorrentFileInfo> files,
        out int totalLength)
    {
        long torrentStartOffset = 0;
        totalLength = 0;

        foreach (var file in files)
        {
            var torrentEndOffset = torrentStartOffset + file.Length;
            if (!TryGetPieceRange(torrentStartOffset, torrentEndOffset, pieceLength, out var pieceStart, out var pieceEnd))
            {
                torrentStartOffset = torrentEndOffset;
                continue;
            }

            if (pieceIndex >= pieceStart && pieceIndex <= pieceEnd)
            {
                var fileOffset = ComputeFileOffset(pieceIndex, pieceStart, pieceLength, torrentStartOffset);
                totalLength += (int)Math.Min(pieceLength - totalLength, file.Length - fileOffset);
            }
            else if (pieceIndex < pieceStart)
            {
                break;
            }

            torrentStartOffset = torrentEndOffset;
        }
    }

    public static bool TryGetPieceRange(
        long torrentStartOffset,
        long torrentEndOffset,
        long pieceLength,
        out long pieceStart,
        out long pieceEnd)
    {
        pieceStart = (torrentStartOffset - torrentStartOffset % pieceLength) / pieceLength;
        pieceEnd = (torrentEndOffset - torrentEndOffset % pieceLength) / pieceLength;
        pieceEnd -= torrentEndOffset % pieceLength == 0 ? 1 : 0;
        return true;
    }

    public static long ComputeFileOffset(long pieceIndex, long pieceStart, long pieceLength, long torrentStartOffset)
    {
        var fileOffset = (pieceIndex - pieceStart) * pieceLength;
        fileOffset -= pieceIndex > pieceStart ? torrentStartOffset % pieceLength : 0;
        return fileOffset;
    }
}