using Novolis.Transports.Torrent.PeerWireProtocol.Messages;
using Novolis.Transports.Torrent.TrackerProtocol.Udp.Messages;

namespace Novolis.Transports.Torrent.TrackerProtocol.Udp;

internal static class UdpAnnounceResponseDecoder
{
    private const int ActionLength = 4;
    private const int TransactionIdLength = 4;
    private const int IntervalLength = 4;
    private const int LeechersLength = 4;
    private const int SeedersLength = 4;

    public static bool TryDecode(byte[] buffer, int offset, out AnnounceResponseMessage message)
    {
        message = null!;
        if (buffer is null
            || buffer.Length < offset + ActionLength + TransactionIdLength + IntervalLength + LeechersLength + SeedersLength
            || offset < 0)
            return false;

        var action = Message.ReadInt(buffer, ref offset);
        var transactionId = Message.ReadInt(buffer, ref offset);
        var interval = Message.ReadInt(buffer, ref offset);
        var leechers = Message.ReadInt(buffer, ref offset);
        var seeders = Message.ReadInt(buffer, ref offset);

        if (!IsValidHeader(action, transactionId, interval, leechers, seeders))
            return false;

        var peers = UdpAnnounceResponsePeersReader.ReadPeers(buffer, ref offset);
        message = new AnnounceResponseMessage(
            transactionId,
            TimeSpan.FromSeconds(interval),
            leechers,
            seeders,
            peers.Values);

        return true;
    }

    private static bool IsValidHeader(int action, int transactionId, int interval, int leechers, int seeders) =>
        action == (int)TrackingAction.Announce
        && transactionId >= 0
        && interval > 0
        && leechers >= 0
        && seeders >= 0;
}