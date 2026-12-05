using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using DefensiveProgrammingFramework;
using Novolis.Transports.Torrent.BEncoding;
using Novolis.Transports.Torrent.Extensions;
using Novolis.Transports.Torrent.PeerWireProtocol.Messages;

namespace Novolis.Transports.Torrent.TrackerProtocol.Http.Messages;

/// <summary>
///     The announce message.
/// </summary>
public class AnnounceResponseMessage
{
    /// <summary>
    ///     Prevents a default instance of the <see cref="AnnounceResponseMessage" /> class from being created.
    /// </summary>
    private AnnounceResponseMessage()
    {
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="AnnounceResponseMessage" /> class.
    /// </summary>
    /// <param name="failureReason">The failure reason.</param>
    /// <param name="updateInterval">The update interval.</param>
    /// <param name="seedersCount">The seeders count.</param>
    /// <param name="leecherCount">The leecher count.</param>
    /// <param name="peers">The peers.</param>
    private AnnounceResponseMessage(string failureReason, TimeSpan updateInterval, int seedersCount, int leecherCount,
        IEnumerable<IPEndPoint> peers)
    {
        updateInterval.CannotBeEqualTo(TimeSpan.Zero);
        seedersCount.MustBeGreaterThanOrEqualTo(0);
        leecherCount.MustBeGreaterThanOrEqualTo(0);
        peers.CannotBeNull();

        this.FailureReason = failureReason;
        this.UpdateInterval = updateInterval;
        this.SeederCount = seedersCount;
        this.LeecherCount = leecherCount;
        this.Peers = peers;
    }

    /// <summary>
    ///     Gets the failure reason.
    /// </summary>
    /// <value>
    ///     The failure reason.
    /// </value>
    public string FailureReason { get; private set; }

    /// <summary>
    ///     Gets the leecher count.
    /// </summary>
    /// <value>
    ///     The leecher count.
    /// </value>
    public int LeecherCount { get; private set; }

    /// <summary>
    ///     Gets the peer id / peer endpoint dictionary.
    /// </summary>
    /// <value>
    ///     The peers.
    /// </value>
    public IEnumerable<IPEndPoint> Peers { get; private set; }

    /// <summary>
    ///     Gets the seeder count.
    /// </summary>
    /// <value>
    ///     The seeder count.
    /// </value>
    public int SeederCount { get; private set; }

    /// <summary>
    ///     Gets the update interval.
    /// </summary>
    /// <value>
    ///     The update interval.
    /// </value>
    public TimeSpan UpdateInterval { get; private set; }

    /// <summary>
    ///     Gets the warning message.
    /// </summary>
    /// <value>
    ///     The warning message.
    /// </value>
    public string WarningMessage { get; }

    /// <summary>
    ///     Tries to decode the message from the specified data.
    /// </summary>
    /// <param name="data">The data.</param>
    /// <param name="message">The message.</param>
    /// <returns>True if decoding was successful; false otherwise.</returns>
    public static bool TryDecode(byte[] data, out AnnounceResponseMessage message) =>
        HttpTrackerAnnounceResponseParser.TryParse(data, out message);

    internal static AnnounceResponseMessage CreateFromParse(
        string? failureReason,
        TimeSpan updateInterval,
        int seedersCount,
        int leecherCount,
        IEnumerable<IPEndPoint> peers) =>
        new(failureReason ?? string.Empty, updateInterval, seedersCount, leecherCount, peers);

    /// <summary>
    ///     Returns a <see cref="string" /> that represents this instance.
    /// </summary>
    /// <returns>
    ///     A <see cref="string" /> that represents this instance.
    /// </returns>
    public override string ToString()
    {
        return "HttpTrackerAnnounceResponseMessage";
    }
}
