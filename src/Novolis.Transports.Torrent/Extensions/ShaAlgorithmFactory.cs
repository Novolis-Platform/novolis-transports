using System.Security.Cryptography;

namespace Novolis.Transports.Torrent.Extensions;

internal static class ShaAlgorithmFactory
{
    public static HashAlgorithm Create(int hashSize) =>
        hashSize switch
        {
            128 => SHA1.Create(),
            256 => SHA256.Create(),
            384 => SHA384.Create(),
            512 => SHA512.Create(),
            _ => SHA512.Create(),
        };
}