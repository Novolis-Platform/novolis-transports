using System.Collections.Generic;
using DefensiveProgrammingFramework;

namespace Novolis.Transports.Torrent.PeerWireProtocol.Messages;

/// <summary>
///     The peer wire protocol message base class.
/// </summary>
public abstract class PeerMessage : Message
{
    /// <summary>
    ///     The default block length in bytes (16kB)
    /// </summary>
    public const int DefaultBlockLength = 16384;

    /// <summary>
    ///     Decodes the messages in the buffer.
    /// </summary>
    /// <param name="buffer">The data.</param>
    /// <param name="offsetStart">The offset.</param>
    /// <param name="offsetEnd">The offset end.</param>
    /// <returns>
    ///     The list of messages.
    /// </returns>
    public static IEnumerable<PeerMessage> Decode(byte[] buffer, ref int offsetStart, int offsetEnd)
    {
        buffer.CannotBeNull();
        offsetStart.MustBeGreaterThanOrEqualTo(0);
        offsetStart.MustBeLessThanOrEqualTo(buffer.Length);
        offsetEnd.MustBeGreaterThan(0);
        offsetEnd.MustBeLessThanOrEqualTo(buffer.Length);

        var messages = new List<PeerMessage>();
        PeerMessage message;
        bool isIncomplete;
        var offset = offsetStart;

        // walk through the array and try to decode messages
        while (offset <= offsetEnd)
            if (TryDecode(buffer, ref offset, offsetEnd, out message, out isIncomplete))
            {
                // successfully decoded message
                messages.Add(message);

                // remember where we left off
                offsetStart = offset;
            }
            else if (isIncomplete)
            {
                // message of variable length is present but incomplete -> stop advancing
                break;
            }
            else
            {
                // move to next byte
                offset++;
            }

        return messages;
    }

    /// <summary>
    ///     Decodes the message.
    /// </summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="offsetFrom">The offset from.</param>
    /// <param name="offsetTo">The offset to.</param>
    /// <param name="message">The message.</param>
    /// <param name="isIncomplete">if set to <c>true</c> the message is incomplete.</param>
    /// <returns>
    ///     True if decoding was successful; false otherwise.
    /// </returns>
    public static bool TryDecode(byte[] buffer, ref int offsetFrom, int offsetTo, out PeerMessage message,
        out bool isIncomplete)
    {
        message = null;
        isIncomplete = false;
        if (!buffer.IsNotNullOrEmpty() || buffer.Length < offsetFrom + IntLength + ByteLength)
            return false;

        var offset2 = offsetFrom;
        ReadInt(buffer, ref offset2);
        var messageId = ReadByte(buffer, ref offset2);
        offset2 = offsetFrom;

        if (!PeerMessageRouter.TryDecodePayload(messageId, buffer, ref offset2, offsetTo, out message, out isIncomplete)
            || message is null)
            return false;

        offsetFrom = offset2;
        return true;
    }
}
