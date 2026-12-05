using System.Security.Cryptography;

namespace Novolis.Transports.Torrent;

internal static class TorrentPieceHashBuilder
{
    public static byte[] BuildFromFile(string filePath, long pieceLength)
    {
        var pieceBytes = new List<byte>();
        var buffer = new byte[pieceLength];
        using var stream = File.OpenRead(filePath);
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            var hash = SHA1.HashData(buffer.AsSpan(0, read));
            pieceBytes.AddRange(hash);
        }

        return pieceBytes.ToArray();
    }
}