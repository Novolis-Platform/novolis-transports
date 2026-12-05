using System.Collections.ObjectModel;
using System.Net;
using System.Text;
using DefensiveProgrammingFramework;
using Novolis.Transports.Torrent.BEncoding;
using Novolis.Transports.Torrent.PeerWireProtocol.Messages;

namespace Novolis.Transports.Torrent.TrackerProtocol.Http.Messages;

internal static class HttpTrackerAnnounceResponseParser
{
    private static readonly BEncodedString FailureReasonKey = new("failure reason");
    private static readonly BEncodedString IntervalKey = new("interval");
    private static readonly BEncodedString CompleteKey = new("complete");
    private static readonly BEncodedString IncompleteKey = new("incomplete");
    private static readonly BEncodedString PeersKey = new("peers");
    private static readonly BEncodedString PeerIdKey = new("peer id");
    private static readonly BEncodedString IpAddressKey = new("ip");
    private static readonly BEncodedString PortKey = new("port");

    public static bool TryParse(byte[] data, out AnnounceResponseMessage message)
    {
        message = null!;
        if (!data.IsNotNullOrEmpty())
            return false;

        var root = BEncodedValue.Decode(data) as BEncodedDictionary;
        if (root is null)
            return false;

        var failureReason = ReadOptionalFailureReason(root);
        if (!TryReadInterval(root, out var interval))
            return false;
        if (!TryReadCount(root, CompleteKey, out var complete))
            return false;
        if (!TryReadCount(root, IncompleteKey, out var incomplete))
            return false;
        if (!TryReadPeers(root, out var peers))
            return false;

        message = AnnounceResponseMessage.CreateFromParse(failureReason, interval, complete, incomplete, peers);
        return true;
    }

    private static string? ReadOptionalFailureReason(BEncodedDictionary root) =>
        root.ContainsKey(FailureReasonKey) && root[FailureReasonKey] is BEncodedString s ? s.Text : null;

    private static bool TryReadInterval(BEncodedDictionary root, out TimeSpan interval)
    {
        interval = TimeSpan.Zero;
        if (!root.ContainsKey(IntervalKey) || root[IntervalKey] is not BEncodedNumber n)
            return false;

        interval = TimeSpan.FromSeconds(n.Number);
        return true;
    }

    private static bool TryReadCount(BEncodedDictionary root, BEncodedString key, out int count)
    {
        count = -1;
        if (!root.ContainsKey(key) || root[key] is not BEncodedNumber n)
            return false;

        count = (int)n.Number;
        return true;
    }

    private static bool TryReadPeers(BEncodedDictionary root, out Collection<IPEndPoint> peers)
    {
        peers = new Collection<IPEndPoint>();
        if (!root.ContainsKey(PeersKey) || root[PeersKey] is not BEncodedList list)
            return false;

        var map = new Dictionary<string, IPEndPoint>();
        foreach (var item in list)
        {
            if (item is BEncodedDictionary dict)
            {
                if (!TryAddDictionaryPeer(dict, map))
                    return false;
            }
            else
            {
                AddCompactPeers(item, map);
            }
        }

        foreach (var endpoint in map.Values)
            peers.Add(endpoint);

        return true;
    }

    private static bool TryAddDictionaryPeer(BEncodedDictionary dict, IDictionary<string, IPEndPoint> map)
    {
        if (!dict.ContainsKey(PeerIdKey) || dict[PeerIdKey] is not BEncodedString peerIdRaw)
            return false;
        if (!dict.ContainsKey(IpAddressKey) || dict[IpAddressKey] is not BEncodedString ipRaw)
            return false;
        if (!dict.ContainsKey(PortKey) || dict[PortKey] is not BEncodedNumber portRaw)
            return false;

        _ = Message.ToPeerId(Encoding.ASCII.GetBytes(peerIdRaw.Text));
        var peerIp = ipRaw.Text;
        var peerPort = (int)portRaw.Number;
        return TryAddEndpoint(map, peerIp, peerPort);
    }

    private static void AddCompactPeers(BEncodedValue item, IDictionary<string, IPEndPoint> map)
    {
        var data = item.Encode();
        for (var i = 0; i < data.Length; i += 6)
        {
            var endpoint = new IPEndPoint(
                new IPAddress(IPAddress.NetworkToHostOrder(BitConverter.ToInt32(data, i))),
                IPAddress.NetworkToHostOrder(BitConverter.ToInt16(data, i + 4)));

            if (!map.ContainsKey(endpoint.ToString()))
                map.Add(endpoint.ToString(), endpoint);
        }
    }

    private static bool TryAddEndpoint(IDictionary<string, IPEndPoint> map, string peerIp, int peerPort)
    {
        if (!IPAddress.TryParse(peerIp, out var address)
            || peerPort < IPEndPoint.MinPort
            || peerPort > IPEndPoint.MaxPort)
            return false;

        var endpoint = new IPEndPoint(address, (ushort)peerPort);
        if (!map.ContainsKey(endpoint.ToString()))
            map.Add(endpoint.ToString(), endpoint);
        return true;
    }
}