using Novolis.Transports.Torrent.Extensions;
using DefensiveProgrammingFramework;

namespace Novolis.Transports.Torrent.PeerWireProtocol.Messages;

internal static class HandshakeMessagePayloadDecoder
{
    private const int NameLengthLength = 1;
    private const int ReservedLength = 8;
    private const int InfoHashLength = 20;
    private const int PeerIdLength = 20;

    public static bool TryDecode(
        byte[] buffer,
        ref int offsetFrom,
        int offsetTo,
        out string protocolString,
        out bool supportsExtendedMessaging,
        out bool supportsFastPeer,
        out string infoHash,
        out string peerId,
        out bool isIncomplete)
    {
        protocolString = null!;
        infoHash = null!;
        peerId = null!;
        supportsExtendedMessaging = false;
        supportsFastPeer = false;
        isIncomplete = false;

        if (!HasMinimumBytes(buffer, offsetFrom, offsetTo))
            return false;

        if (!TryReadProtocolSection(
                buffer,
                ref offsetFrom,
                out var protocolStringLength,
                out protocolString,
                out supportsExtendedMessaging,
                out supportsFastPeer))
            return false;

        infoHash = Message.ReadBytes(buffer, ref offsetFrom, InfoHashLength).ToHexaDecimalString();
        peerId = Message.ToPeerId(Message.ReadBytes(buffer, ref offsetFrom, PeerIdLength));

        if (!IsValidHandshake(protocolStringLength, protocolString, infoHash, peerId))
            return false;

        if (offsetFrom > offsetTo)
        {
            isIncomplete = true;
            return false;
        }

        return true;
    }

    private static bool HasMinimumBytes(byte[]? buffer, int offsetFrom, int offsetTo) =>
        buffer is not null
        && buffer.Length > offsetFrom + NameLengthLength + ReservedLength + InfoHashLength + PeerIdLength
        && offsetFrom >= 0
        && offsetTo >= offsetFrom
        && offsetTo <= buffer.Length;

    private static bool TryReadProtocolSection(
        byte[] buffer,
        ref int offsetFrom,
        out int protocolStringLength,
        out string protocolString,
        out bool supportsExtendedMessaging,
        out bool supportsFastPeer)
    {
        protocolStringLength = 0;
        protocolString = null!;
        supportsExtendedMessaging = false;
        supportsFastPeer = false;

        protocolStringLength = Message.ReadByte(buffer, ref offsetFrom);
        if (!HasPayloadAfterName(buffer, offsetFrom, protocolStringLength))
            return false;

        protocolString = Message.ReadString(buffer, ref offsetFrom, protocolStringLength);
        offsetFrom += ReservedLength;
        const byte extendedMessagingFlag = 0x10;
        const byte fastPeersFlag = 0x04;
        supportsExtendedMessaging = (extendedMessagingFlag & buffer[offsetFrom - 3]) == extendedMessagingFlag;
        supportsFastPeer = (fastPeersFlag & buffer[offsetFrom - 1]) == fastPeersFlag;
        return true;
    }

    private static bool HasPayloadAfterName(byte[] buffer, int offsetFrom, int protocolStringLength) =>
        buffer.Length >= offsetFrom + protocolStringLength + ReservedLength + InfoHashLength + PeerIdLength;

    private static bool IsValidHandshake(int protocolStringLength, string protocolString, string infoHash, string? peerId) =>
        protocolStringLength == 19
        && protocolString == HandshakeMessage.ProtocolName
        && infoHash.Length == 40
        && peerId is not null
        && peerId.Length >= 20
        && peerId.IsNotNullOrEmpty();
}