using DefensiveProgrammingFramework;
using Novolis.Transports.Torrent.PeerWireProtocol.Messages;
using Novolis.Transports.Torrent.TrackerProtocol.Udp;

namespace Novolis.Transports.Torrent.TrackerProtocol.Udp.Messages;

/// <summary>
///     The tracker message base.
/// </summary>
public abstract class TrackerMessage : Message
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="TrackerMessage" /> class.
    /// </summary>
    /// <param name="action">The action.</param>
    /// <param name="transactionId">The transaction unique identifier.</param>
    public TrackerMessage(TrackingAction action, int transactionId)
    {
        transactionId.MustBeGreaterThanOrEqualTo(0);

        this.Action = action;
        this.TransactionId = transactionId;
    }

    /// <summary>
    ///     Gets or sets the action.
    /// </summary>
    /// <value>
    ///     The action.
    /// </value>
    public TrackingAction Action { get; protected set; }

    /// <summary>
    ///     Gets or sets the transaction unique identifier.
    /// </summary>
    /// <value>
    ///     The transaction unique identifier.
    /// </value>
    public int TransactionId { get; protected set; }

    /// <summary>
    ///     Tries to decode the message.
    /// </summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="messageType">Type of the message.</param>
    /// <param name="message">The decoded message.</param>
    /// <returns>
    ///     True if message was successfully decoded; false otherwise.
    /// </returns>
    public static bool TryDecode(byte[] buffer, int offset, MessageType messageType, out TrackerMessage message) =>
        UdpTrackerMessageDispatcher.TryDecode(buffer, offset, messageType, out message);
}
