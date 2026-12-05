using Novolis.Transports.Torrent.PeerWireProtocol.Messages;
using Novolis.Transports.Torrent.TrackerProtocol.Udp.Messages;

namespace Novolis.Transports.Torrent.TrackerProtocol.Udp;

internal static class UdpScrapeResponseEntriesReader
{
    private const int SeedersLength = 4;
    private const int CompletedLength = 4;
    private const int LeechersLength = 4;

    public static List<ScrapeDetails> ReadAll(byte[] buffer, ref int offset)
    {
        var scrapeInfo = new List<ScrapeDetails>();
        while (offset <= buffer.Length - SeedersLength - CompletedLength - LeechersLength)
        {
            var seeds = Message.ReadInt(buffer, ref offset);
            var completed = Message.ReadInt(buffer, ref offset);
            var leechers = Message.ReadInt(buffer, ref offset);
            scrapeInfo.Add(new ScrapeDetails(seeds, leechers, completed));
        }

        return scrapeInfo;
    }
}