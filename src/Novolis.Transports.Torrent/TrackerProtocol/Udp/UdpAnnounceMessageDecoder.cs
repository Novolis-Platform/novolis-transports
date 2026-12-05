using System.Net;
using DefensiveProgrammingFramework;
using Novolis.Transports.Torrent.Extensions;
using Novolis.Transports.Torrent.PeerWireProtocol.Messages;
using Novolis.Transports.Torrent.TrackerProtocol.Udp.Messages;

namespace Novolis.Transports.Torrent.TrackerProtocol.Udp;

internal static class UdpAnnounceMessageDecoder
{
    private const int ConnectionIdLength = 8;
    private const int ActionLength = 4;
    private const int TransactionIdLength = 4;
    private const int InfoHashLength = 20;
    private const int PeerIdLength = 20;
    private const int DownloadedLength = 8;
    private const int LeftLength = 8;
    private const int UploadedLength = 8;
    private const int TrackingEventLength = 4;
    private const int IpAddressLength = 4;
    private const int KeyLength = 4;
    private const int NumWantLength = 4;
    private const int PortLength = 2;

    public static bool TryDecode(byte[] buffer, int offset, out AnnounceMessage message)
    {
        message = null!;
        if (!HasMinimumLength(buffer, offset))
            return false;

        var fields = ReadFields(buffer, ref offset);
        if (!IsValid(fields))
            return false;

        message = new AnnounceMessage(
            fields.ConnectionId,
            fields.TransactionId,
            fields.InfoHash,
            fields.PeerId,
            fields.Downloaded,
            fields.Left,
            fields.Uploaded,
            (TrackingEvent)fields.TrackingEvent,
            fields.Key,
            fields.NumberWanted,
            new IPEndPoint(new IPAddress(BitConverter.GetBytes(fields.IpAddress)), fields.Port));

        return true;
    }

    private static bool HasMinimumLength(byte[]? buffer, int offset) =>
        buffer is not null
        && buffer.Length >= offset + ConnectionIdLength + ActionLength + TransactionIdLength + InfoHashLength
            + PeerIdLength + DownloadedLength + LeftLength + UploadedLength + TrackingEventLength
            + IpAddressLength + KeyLength + NumWantLength + PortLength
        && offset >= 0;

    private static AnnounceFields ReadFields(byte[] buffer, ref int offset) => new(
        Message.ReadLong(buffer, ref offset),
        Message.ReadInt(buffer, ref offset),
        Message.ReadInt(buffer, ref offset),
        Message.ReadBytes(buffer, ref offset, InfoHashLength).ToHexaDecimalString(),
        Message.ToPeerId(Message.ReadBytes(buffer, ref offset, PeerIdLength)),
        Message.ReadLong(buffer, ref offset),
        Message.ReadLong(buffer, ref offset),
        Message.ReadLong(buffer, ref offset),
        Message.ReadInt(buffer, ref offset),
        Message.ReadInt(buffer, ref offset),
        (uint)Message.ReadInt(buffer, ref offset),
        Message.ReadInt(buffer, ref offset),
        (ushort)Message.ReadShort(buffer, ref offset));

    private static bool IsValid(AnnounceFields fields) =>
        fields.ConnectionId >= 0
        && fields.Action == (int)TrackingAction.Announce
        && fields.TransactionId >= 0
        && fields.InfoHash.IsNotNullOrEmpty()
        && fields.PeerId.IsNotNullOrEmpty()
        && fields.Downloaded >= 0
        && fields.Left >= 0
        && fields.Uploaded >= 0
        && fields.TrackingEvent is >= 0 and <= 3
        && fields.Port >= IPEndPoint.MinPort
        && fields.Port <= IPEndPoint.MaxPort;

    private readonly record struct AnnounceFields(
        long ConnectionId,
        int Action,
        int TransactionId,
        string InfoHash,
        string PeerId,
        long Downloaded,
        long Left,
        long Uploaded,
        int TrackingEvent,
        int IpAddress,
        uint Key,
        int NumberWanted,
        ushort Port);
}