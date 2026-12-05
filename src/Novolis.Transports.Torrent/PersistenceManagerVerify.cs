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
            var torrentEndOffset = torrentStartOffset + file.Key.Length;
            PersistencePieceLayout.TryGetPieceRange(torrentStartOffset, torrentEndOffset, pieceLength, out var pieceStart, out var pieceEnd);

            Debug.WriteLine($"verifying file {file.Value.Name}");

            for (var pieceIndex = pieceStart; pieceIndex <= pieceEnd; pieceIndex++)
            {
                if (pieceIndex > previousPieceIndex)
                {
                    bitField[previousPieceIndex] = getStatus(
                        ignore,
                        download,
                        pieceHashes.ElementAt((int)previousPieceIndex),
                        pieceData.CalculateSha1Hash(0, pieceOffset).ToHexaDecimalString());

                    previousPieceIndex = pieceIndex;
                    pieceOffset = 0;
                    ignore = false;
                    download = false;
                }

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
                pieceOffset += length;
            }

            torrentStartOffset = torrentEndOffset;
        }

        bitField[previousPieceIndex] = getStatus(
            ignore,
            download,
            pieceHashes.ElementAt((int)previousPieceIndex),
            pieceData.CalculateSha1Hash(0, pieceOffset).ToHexaDecimalString());

        return bitField;
    }
}