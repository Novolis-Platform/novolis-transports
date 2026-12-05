using System;
using DefensiveProgrammingFramework;
using Novolis.Transports.Torrent.Extensions;

namespace Novolis.Transports.Torrent.PeerWireProtocol.Messages;

/// <summary>
///     The piece message.
/// </summary>
public class PieceMessage : PeerMessage
{
    /// <summary>
    ///     The message unique identifier.
    /// </summary>
    public const byte MessageId = 7;

    /// <summary>
    ///     The block offset length.
    /// </summary>
    private const int BlockOffsetLength = 4;

    /// <summary>
    ///     The message unique identifier length in bytes.
    /// </summary>
    private const int MessageIdLength = 1;

    /// <summary>
    ///     The message length in bytes.
    /// </summary>
    private const int MessageLengthLength = 4;

    /// <summary>
    ///     The piece index length.
    /// </summary>
    private const int PieiceIndexLength = 4;

    /// <summary>
    ///     Initializes a new instance of the <see cref="PieceMessage" /> class.
    /// </summary>
    /// <param name="pieceIndex">Index of the piece.</param>
    /// <param name="blockOffset">The block offset.</param>
    /// <param name="blockDataLength">Length of the block data.</param>
    /// <param name="data">The block data.</param>
    public PieceMessage(int pieceIndex, int blockOffset, int blockDataLength, byte[] data)
    {
        pieceIndex.MustBeGreaterThanOrEqualTo(0);
        blockOffset.MustBeGreaterThanOrEqualTo(0);
        blockDataLength.MustBeGreaterThan(0);
        data.CannotBeNullOrEmpty();

        this.PieceIndex = pieceIndex;
        this.BlockOffset = blockOffset;
        this.BlockDataLength = blockDataLength;
        this.Data = data;
    }

    /// <summary>
    ///     Prevents a default instance of the <see cref="PieceMessage" /> class from being created.
    /// </summary>
    private PieceMessage()
    {
    }

    /// <summary>
    ///     Gets the length of the block data.
    /// </summary>
    /// <value>
    ///     The length of the block data.
    /// </value>
    public int BlockDataLength { get; }

    /// <summary>
    ///     Gets the block offset.
    /// </summary>
    /// <value>
    ///     The block offset.
    /// </value>
    public int BlockOffset { get; }

    /// <summary>
    ///     Gets the data.
    /// </summary>
    /// <value>
    ///     The data.
    /// </value>
    public byte[] Data { get; }

    /// <summary>
    ///     Gets the length in bytes.
    /// </summary>
    /// <value>
    ///     The length in bytes.
    /// </value>
    public override int Length
    {
        get
        {
            return MessageLengthLength + MessageIdLength + PieiceIndexLength + BlockOffsetLength + this.BlockDataLength;
        }
    }

    /// <summary>
    ///     Gets the index of the piece.
    /// </summary>
    /// <value>
    ///     The index of the piece.
    /// </value>
    public int PieceIndex { get; }

    /// <summary>
    ///     Decodes the message.
    /// </summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="offsetFrom">The offset from.</param>
    /// <param name="offsetTo">The offset to.</param>
    /// <param name="message">The message.</param>
    /// <param name="isIncomplete">if set to <c>true</c> the message is incomplete.</param>
    /// <param name="destination">The destination data array.</param>
    /// <returns>
    ///     True if decoding was successful; false otherwise.
    /// </returns>
    public static bool TryDecode(byte[] buffer, ref int offsetFrom, int offsetTo, out PieceMessage message,
        out bool isIncomplete, byte[] destination = null)
    {
        message = null;
        isIncomplete = false;
        if (!PieceMessagePayloadDecoder.TryDecode(buffer, ref offsetFrom, offsetTo, MessageId, out var pieceIndex, out var blockOffset, out var blockDataLength, out isIncomplete))
            return false;

        destination = ResolveDestination(destination, blockDataLength, blockOffset, out var destinationOffset);
        Copy(buffer, offsetFrom, destination, ref destinationOffset, blockDataLength);
        message = new PieceMessage(pieceIndex, blockOffset, blockDataLength, destination);
        offsetFrom += blockDataLength;
        return true;
    }

    private static byte[] ResolveDestination(byte[]? destination, int blockDataLength, int blockOffset, out int destinationOffset)
    {
        if (destination is null)
        {
            destinationOffset = 0;
            return new byte[blockDataLength];
        }

        destinationOffset = blockOffset;
        return destination;
    }

    /// <summary>
    ///     Encodes the message.
    /// </summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>
    ///     The encoded peer message.
    /// </returns>
    public override int Encode(byte[] buffer, int offset)
    {
        buffer.CannotBeNullOrEmpty();
        offset.MustBeGreaterThanOrEqualTo(0);
        offset.MustBeLessThan(buffer.Length);

        var written = offset;

        Write(buffer, ref written, MessageIdLength + PieiceIndexLength + BlockOffsetLength + this.Data.Length);
        Write(buffer, ref written, MessageId);
        Write(buffer, ref written, this.PieceIndex);
        Write(buffer, ref written, this.BlockOffset);
        Write(buffer, ref written, this.Data);

        return this.CheckWritten(written - offset);
    }

    /// <summary>
    ///     Determines whether the specified <see cref="object" />, is equal to this instance.
    /// </summary>
    /// <param name="obj">The <see cref="object" /> to compare with this instance.</param>
    /// <returns>
    ///     <c>true</c> if the specified <see cref="object" /> is equal to this instance; otherwise, <c>false</c>.
    /// </returns>
    public override bool Equals(object obj)
    {
        var msg = obj as PieceMessage;

        if (msg == null)
            return false;
        if (this.PieceIndex == msg.PieceIndex &&
            this.BlockOffset == msg.BlockOffset &&
            this.Data.ToHexaDecimalString() == msg.Data.ToHexaDecimalString())
            return true;
        return false;
    }

    /// <summary>
    ///     Returns a hash code for this instance.
    /// </summary>
    /// <returns>
    ///     A hash code for this instance, suitable for use in hashing algorithms and data structures like a hash table.
    /// </returns>
    public override int GetHashCode()
    {
        int hash;

        hash = this.PieceIndex.GetHashCode() ^
               this.BlockOffset.GetHashCode() ^
               this.Data.ToHexaDecimalString().GetHashCode(StringComparison.InvariantCulture);

        return hash;
    }

    /// <summary>
    ///     Returns a <see cref="string" /> that represents this instance.
    /// </summary>
    /// <returns>
    ///     A <see cref="string" /> that represents this instance.
    /// </returns>
    public override string ToString()
    {
        return
            $"PieceMessage: PieceIndex = {this.PieceIndex}, BlockOffset = {this.BlockOffset}, BlockData = byte[{this.Data.Length}]";
    }
}
