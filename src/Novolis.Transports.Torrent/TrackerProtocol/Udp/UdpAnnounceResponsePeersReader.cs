using System.Net;
using Novolis.Transports.Torrent.PeerWireProtocol.Messages;
using Novolis.Transports.Torrent.TrackerProtocol.Udp.Messages;

namespace Novolis.Transports.Torrent.TrackerProtocol.Udp;

internal static class UdpAnnounceResponsePeersReader
{
    private const int IpAddressLength = 4;
    private const int PortLength = 2;

    public static Dictionary<string, IPEndPoint> ReadPeers(byte[] buffer, ref int offset)
    {
        var peers = new Dictionary<string, IPEndPoint>();
        while (offset <= buffer.Length - IpAddressLength - PortLength)
        {
            var endpoint = Message.ReadEndpoint(buffer, ref offset);
            if (!peers.ContainsKey(endpoint.Address.ToString()))
                peers.Add(endpoint.Address.ToString(), endpoint);
        }

        return peers;
    }
}