using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using DefensiveProgrammingFramework;
using Novolis.Transports.Torrent.BEncoding;
using Novolis.Transports.Torrent.Exceptions;
using Novolis.Transports.Torrent.Extensions;
using Novolis.Transports.Torrent.PeerWireProtocol.Messages;

namespace Novolis.Transports.Torrent;

/// <summary>
///     The torrent file.
/// </summary>
public sealed class TorrentInfo
{
    /// <summary>
    ///     The dictionary.
    /// </summary>
    private readonly BEncodedDictionary dictionary;

    /// <summary>
    ///     Prevents a default instance of the <see cref="TorrentInfo" /> class from being created.
    /// </summary>
    private TorrentInfo()
    {
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="TorrentInfo" /> class.
    /// </summary>
    /// <param name="dictionary">The dictionary.</param>
    /// <param name="infoHash">The hash.</param>
    /// <param name="pieceLength">Length of the piece.</param>
    /// <param name="piecesHashValues">The pieces.</param>
    /// <param name="isPrivate">if set to <c>true</c> this torrent is private.</param>
    /// <param name="announceList">The announce list.</param>
    /// <param name="creationDate">The creation date.</param>
    /// <param name="comment">The comment.</param>
    /// <param name="createdBy">The created by.</param>
    /// <param name="encoding">The encoding.</param>
    /// <param name="files">The files.</param>
    private TorrentInfo(BEncodedDictionary dictionary, string infoHash, long pieceLength,
        IEnumerable<string> piecesHashValues, bool isPrivate, IEnumerable<Uri> announceList, DateTime? creationDate,
        string comment, string createdBy, Encoding encoding, IEnumerable<TorrentFileInfo> files)
    {
        dictionary.CannotBeNull();
        infoHash.CannotBeNullOrEmpty();
        infoHash.Length.MustBeEqualTo(40);
        pieceLength.MustBeGreaterThan(0);
        piecesHashValues.CannotBeNullOrEmpty();
        announceList.CannotBeNullOrEmpty();
        encoding.CannotBeNull();
        files.CannotBeNullOrEmpty();

        this.dictionary = dictionary;
        this.InfoHash = infoHash;
        this.PieceLength = pieceLength;
        this.PieceHashes = piecesHashValues;
        this.IsPrivate = isPrivate;
        this.AnnounceList = announceList;
        this.CreationDate = creationDate;
        this.Comment = comment;
        this.CreatedBy = createdBy;
        this.Encoding = encoding;
        this.Files = files;
        this.Length = files.Sum(x => x.Length);
        this.PiecesCount = piecesHashValues.Count();
        this.BlockLength = PeerMessage.DefaultBlockLength;
        this.BlocksCount = (int)(pieceLength / PeerMessage.DefaultBlockLength);
    }

    /// <summary>
    ///     Gets the announce URI list.
    /// </summary>
    /// <value>
    ///     The announce URI list.
    /// </value>
    public IEnumerable<Uri> AnnounceList { get; private set; }

    /// <summary>
    ///     Gets the length of the block.
    /// </summary>
    /// <value>
    ///     The length of the block.
    /// </value>
    public int BlockLength { get; }

    /// <summary>
    ///     Gets the blocks count.
    /// </summary>
    /// <value>
    ///     The blocks count.
    /// </value>
    public int BlocksCount { get; private set; }

    /// <summary>
    ///     Gets the comment.
    /// </summary>
    /// <value>
    ///     The comment.
    /// </value>
    public string Comment { get; private set; }

    /// <summary>
    ///     Gets the created by.
    /// </summary>
    /// <value>
    ///     The created by.
    /// </value>
    public string CreatedBy { get; private set; }

    /// <summary>
    ///     Gets the creation date.
    /// </summary>
    /// <value>
    ///     The creation date.
    /// </value>
    public DateTime? CreationDate { get; private set; }

    /// <summary>
    ///     Gets the encoding.
    /// </summary>
    /// <value>
    ///     The encoding.
    /// </value>
    public Encoding Encoding { get; private set; }

    /// <summary>
    ///     Gets the files.
    /// </summary>
    /// <value>
    ///     The files.
    /// </value>
    public IEnumerable<TorrentFileInfo> Files { get; }

    /// <summary>
    ///     Gets the information hash.
    /// </summary>
    /// <value>
    ///     The information hash.
    /// </value>
    public string InfoHash { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the torrent is private.
    /// </summary>
    /// <value>
    ///     <c>true</c> if the torrent is private; otherwise, <c>false</c>.
    /// </value>
    public bool IsPrivate { get; private set; }

    /// <summary>
    ///     Gets the total torrent length in bytes.
    /// </summary>
    /// <value>
    ///     The length in bytes.
    /// </value>
    public long Length { get; }

    /// <summary>
    ///     Gets the piece hashes.
    /// </summary>
    /// <value>
    ///     The piece hashes.
    /// </value>
    public IEnumerable<string> PieceHashes { get; private set; }

    /// <summary>
    ///     Gets the length of the piece in bytes.
    /// </summary>
    /// <value>
    ///     The length of the piece in bytes.
    /// </value>
    public long PieceLength { get; }

    /// <summary>
    ///     Gets the pieces count.
    /// </summary>
    /// <value>
    ///     The pieces count.
    /// </value>
    public int PiecesCount { get; }

    /// <summary>
    ///     Tries to load the torrent info from the specified binary data.
    /// </summary>
    /// <param name="data">The data.</param>
    /// <param name="torrentInfo">The torrent information.</param>
    /// <returns>True if torrent was loaded successfully, false otherwise.</returns>
    public static bool TryLoad(byte[] data, out TorrentInfo torrentInfo)
    {
        data.CannotBeNullOrEmpty();
        return TorrentInfoLoader.TryLoad(data, out torrentInfo);
    }

    internal static TorrentInfo CreateFromDecoded(
        BEncodedDictionary dictionary,
        string infoHash,
        long pieceLength,
        IList<string> piecesHashValues,
        bool isPrivate,
        IList<Uri> announceList,
        DateTime? creationDate,
        string? comment,
        string? createdBy,
        Encoding encoding,
        IList<TorrentFileInfo> files) =>
        new(
            dictionary,
            infoHash,
            pieceLength,
            piecesHashValues,
            isPrivate,
            announceList,
            creationDate,
            comment,
            createdBy,
            encoding,
            files);

    /// <summary>
    ///     Tries to load the torrent info from the specified file path.
    /// </summary>
    /// <param name="torrentInfoFilePath">The torrent information file path.</param>
    /// <param name="torrentInfo">The torrent information.</param>
    /// <returns>
    ///     True if torrent was loaded successfully, false otherwise.
    /// </returns>
    public static bool TryLoad(string torrentInfoFilePath, out TorrentInfo torrentInfo)
    {
        torrentInfoFilePath.MustBeValidFilePath();
        torrentInfoFilePath.MustFileExist();

        return TryLoad(File.ReadAllBytes(torrentInfoFilePath), out torrentInfo);
    }

    /// <summary>
    ///     Encodes the torrent information to binary data.
    /// </summary>
    /// <returns>The torrent information binary data.</returns>
    public byte[] Encode()
    {
        return this.dictionary.Encode();
    }

    /// <summary>
    ///     Gets the block count.
    /// </summary>
    /// <param name="pieceIndex">Index of the piece.</param>
    /// <returns>The block count.</returns>
    public int GetBlockCount(int pieceIndex)
    {
        pieceIndex.MustBeGreaterThanOrEqualTo(0);
        pieceIndex.MustBeLessThan(this.PiecesCount);

        return (int)Math.Ceiling(this.GetPieceLength(pieceIndex) / (decimal)this.BlockLength);
    }

    /// <summary>
    ///     Gets the length of the block in bytes.
    /// </summary>
    /// <param name="pieceIndex">Index of the piece.</param>
    /// <param name="blockIndex">The block offset.</param>
    /// <returns>
    ///     The length of the block in bytes.
    /// </returns>
    public int GetBlockLength(int pieceIndex, int blockIndex)
    {
        pieceIndex.MustBeGreaterThanOrEqualTo(0);
        pieceIndex.MustBeLessThan(this.PiecesCount);
        blockIndex.MustBeGreaterThanOrEqualTo(0);
        blockIndex.MustBeLessThan(this.GetBlockCount(pieceIndex));

        long pieceLength;
        long blockCount;

        blockCount = this.GetBlockCount(pieceIndex);

        if (blockIndex == blockCount - 1)
        {
            pieceLength = this.GetPieceLength(pieceIndex);

            if (pieceLength % this.BlockLength != 0)
                // last block can be shorter
                return (int)(pieceLength % this.BlockLength);
        }

        return this.BlockLength;
    }

    /// <summary>
    ///     Gets the specified file end piece index.
    /// </summary>
    /// <param name="filePath">The file path.</param>
    /// <returns>The file end piece index.</returns>
    public int GetEndPieceIndex(string filePath)
    {
        filePath.CannotBeNullOrEmpty();

        TorrentFileInfo info;
        var pieceStart = 0;
        int pieceEnd;

        for (var i = 0; i < this.Files.Count(); i++)
        {
            info = this.Files.ElementAt(i);

            pieceEnd = pieceStart + (int)Math.Ceiling(info.Length / (decimal)this.PieceLength) - 1;

            if (info.FilePath == filePath) return pieceEnd;

            pieceStart = pieceEnd + 1;
        }

        throw new TorrentInfoException("File path is not present.");
    }

    /// <summary>
    ///     Gets the file information for the specified piece.
    /// </summary>
    /// <param name="pieceIndex">Index of the piece.</param>
    /// <returns>The file information.</returns>
    public TorrentFileInfo GetFile(int pieceIndex)
    {
        pieceIndex.MustBeGreaterThanOrEqualTo(0);
        pieceIndex.MustBeLessThanOrEqualTo(this.PiecesCount);

        TorrentFileInfo info;
        var pieceStart = 0;
        int pieceEnd;

        for (var i = 0; i < this.Files.Count(); i++)
        {
            info = this.Files.ElementAt(i);

            pieceEnd = pieceStart + (int)Math.Ceiling(info.Length / (decimal)this.PieceLength) - 1;

            if (pieceIndex >= pieceStart &&
                pieceIndex <= pieceEnd)
                return info;
            pieceStart = pieceEnd + 1;
        }

        throw new TorrentInfoException($"Piece {pieceIndex} not found.");
    }

    /// <summary>
    ///     Gets the length of the piece in bytes.
    /// </summary>
    /// <param name="pieceIndex">Index of the piece.</param>
    /// <returns>
    ///     The length of the piece in bytes.
    /// </returns>
    public long GetPieceLength(int pieceIndex)
    {
        pieceIndex.MustBeGreaterThanOrEqualTo(0);
        pieceIndex.MustBeLessThan(this.PiecesCount);

        if (pieceIndex == this.PiecesCount - 1)
            if (this.Length % this.PieceLength != 0)
                // last piece can be shorter
                return this.Length % this.PieceLength;

        return this.PieceLength;
    }

    /// <summary>
    ///     Gets the specified file start piece index.
    /// </summary>
    /// <param name="filePath">The file path.</param>
    /// <returns>The file start piece index.</returns>
    public int GetStartPieceIndex(string filePath)
    {
        filePath.CannotBeNullOrEmpty();

        TorrentFileInfo info;
        var pieceStart = 0;
        int pieceEnd;

        for (var i = 0; i < this.Files.Count(); i++)
        {
            info = this.Files.ElementAt(i);

            pieceEnd = pieceStart + (int)Math.Ceiling(info.Length / (decimal)this.PieceLength) - 1;

            if (info.FilePath == filePath) return pieceStart;

            pieceStart = pieceEnd + 1;
        }

        throw new TorrentInfoException($"File {filePath} does not exist.");
    }

    /// <summary>
    ///     Saves the torrent information to the specified file path.
    /// </summary>
    /// <param name="torrentInfoFilePath">The torrent information file path.</param>
    public void Save(string torrentInfoFilePath)
    {
        torrentInfoFilePath.MustBeValidFilePath();

        if (File.Exists(torrentInfoFilePath)) File.Delete(torrentInfoFilePath);

        File.WriteAllBytes(torrentInfoFilePath, this.dictionary.Encode());
    }
}
