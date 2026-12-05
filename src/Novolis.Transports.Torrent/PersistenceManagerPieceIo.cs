using System.Collections.Generic;
using Novolis.Transports.Torrent.Exceptions;

namespace Novolis.Transports.Torrent;

internal static class PersistenceManagerPieceIo
{
    public delegate void StreamIo(FileStream stream, long offset, int length, byte[] buffer, int bufferOffset);

    public static byte[] ReadPiece(
        long pieceIndex,
        long pieceLength,
        Dictionary<TorrentFileInfo, FileStream> files,
        StreamIo read)
    {
        PersistencePieceLayout.ComputePieceByteLength(pieceIndex, pieceLength, files, out var length);
        if (length <= 0)
            throw new TorrentPersistanceException("File cannot be empty.");

        var pieceData = new byte[length];
        ReadPieceIntoBuffer(pieceIndex, pieceLength, files, pieceData, read);
        return pieceData;
    }

    public static void WritePiece(
        long pieceIndex,
        long pieceLength,
        IEnumerable<TorrentFileInfo> declaredFiles,
        Dictionary<TorrentFileInfo, FileStream> openFiles,
        byte[] pieceData,
        StreamIo write)
    {
        PersistencePieceLayout.ComputePieceByteLength(pieceIndex, pieceLength, declaredFiles, out var expectedLength);
        if (expectedLength != pieceData.Length)
            throw new TorrentPersistanceException("Invalid length.");

        WritePieceFromBuffer(pieceIndex, pieceLength, openFiles, pieceData, write);
    }

    private static void ReadPieceIntoBuffer(
        long pieceIndex,
        long pieceLength,
        Dictionary<TorrentFileInfo, FileStream> files,
        byte[] pieceData,
        StreamIo read)
    {
        long torrentStartOffset = 0;
        var pieceOffset = 0;

        foreach (var file in files)
        {
            var torrentEndOffset = torrentStartOffset + file.Key.Length;
            PersistencePieceLayout.TryGetPieceRange(torrentStartOffset, torrentEndOffset, pieceLength, out var pieceStart, out var pieceEnd);

            if (pieceIndex >= pieceStart && pieceIndex <= pieceEnd)
            {
                var fileOffset = PersistencePieceLayout.ComputeFileOffset(pieceIndex, pieceStart, pieceLength, torrentStartOffset);
                var length = (int)Math.Min(pieceLength - pieceOffset, file.Key.Length - fileOffset);
                if (file.Key.Download)
                    read(file.Value, fileOffset, length, pieceData, pieceOffset);
                pieceOffset += length;
            }
            else if (pieceIndex < pieceStart)
            {
                break;
            }

            torrentStartOffset = torrentEndOffset;
        }
    }

    private static void WritePieceFromBuffer(
        long pieceIndex,
        long pieceLength,
        Dictionary<TorrentFileInfo, FileStream> files,
        byte[] pieceData,
        StreamIo write)
    {
        long torrentStartOffset = 0;
        var pieceOffset = 0;

        foreach (var file in files)
        {
            var torrentEndOffset = torrentStartOffset + file.Key.Length;
            PersistencePieceLayout.TryGetPieceRange(torrentStartOffset, torrentEndOffset, pieceLength, out var pieceStart, out var pieceEnd);

            if (pieceIndex >= pieceStart && pieceIndex <= pieceEnd)
            {
                var fileOffset = PersistencePieceLayout.ComputeFileOffset(pieceIndex, pieceStart, pieceLength, torrentStartOffset);
                var length = (int)Math.Min(pieceLength - pieceOffset, file.Key.Length - fileOffset);
                if (file.Key.Download)
                    write(file.Value, fileOffset, length, pieceData, pieceOffset);
                pieceOffset += length;
            }
            else if (pieceIndex < pieceStart)
            {
                break;
            }

            torrentStartOffset = torrentEndOffset;
        }
    }
}