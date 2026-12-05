using DefensiveProgrammingFramework;
using Novolis.Transports.Torrent.TrackerProtocol.Udp.Messages;

namespace Novolis.Transports.Torrent.TrackerProtocol.Udp;

internal static class UdpTrackerMessageDispatcher
{
    public static bool TryDecode(byte[] buffer, int offset, MessageType messageType, out TrackerMessage message)
    {
        message = null!;
        if (!buffer.IsNotNullOrEmpty())
            return false;

        var action = TrackerMessage.ReadInt(buffer, ref offset);
        return action switch
        {
            (int)TrackingAction.Connect => TryDecodeConnect(buffer, messageType, out message),
            (int)TrackingAction.Announce => TryDecodeAnnounce(buffer, messageType, out message),
            (int)TrackingAction.Scrape => TryDecodeScrape(buffer, messageType, out message),
            (int)TrackingAction.Error => TryDecodeError(buffer, messageType, out message),
            _ => false,
        };
    }

    private static bool TryDecodeConnect(byte[] buffer, MessageType messageType, out TrackerMessage message)
    {
        message = null!;
        if (messageType == MessageType.Request)
        {
            ConnectMessage decoded;
            ConnectMessage.TryDecode(buffer, 0, out decoded);
            message = decoded;
            return decoded is not null;
        }

        ConnectResponseMessage response;
        ConnectResponseMessage.TryDecode(buffer, 0, out response);
        message = response;
        return response is not null;
    }

    private static bool TryDecodeAnnounce(byte[] buffer, MessageType messageType, out TrackerMessage message)
    {
        message = null!;
        if (messageType == MessageType.Request)
        {
            AnnounceMessage decoded;
            AnnounceMessage.TryDecode(buffer, 0, out decoded);
            message = decoded;
            return decoded is not null;
        }

        AnnounceResponseMessage response;
        AnnounceResponseMessage.TryDecode(buffer, 0, out response);
        message = response;
        return response is not null;
    }

    private static bool TryDecodeScrape(byte[] buffer, MessageType messageType, out TrackerMessage message)
    {
        message = null!;
        if (messageType == MessageType.Request)
        {
            ScrapeMessage decoded;
            ScrapeMessage.TryDecode(buffer, 0, out decoded);
            message = decoded;
            return decoded is not null;
        }

        ScrapeResponseMessage response;
        ScrapeResponseMessage.TryDecode(buffer, 0, out response);
        message = response;
        return response is not null;
    }

    private static bool TryDecodeError(byte[] buffer, MessageType messageType, out TrackerMessage message)
    {
        message = null!;
        ErrorMessage decoded;
        ErrorMessage.TryDecode(buffer, 0, out decoded);
        message = decoded;
        return decoded is not null;
    }
}