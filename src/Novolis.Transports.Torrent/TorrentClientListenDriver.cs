using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using Novolis.Transports.Torrent.PeerWireProtocol.Messages;

namespace Novolis.Transports.Torrent;

internal static class TorrentClientListenDriver
{
    public static void Run(TorrentClient.TorrentListenBindings host)
    {
        var timeout = (int)TimeSpan.FromSeconds(5).TotalMilliseconds;
        const int bufferSize = 1024 * 1024;
        var buffer = new byte[bufferSize];

        while (!host.IsDisposed && host.IsRunning)
        {
            var tcp = host.AcceptClient();
            ConfigureClient(tcp, timeout, bufferSize);
            ProcessIncoming(host, tcp, buffer);
        }
    }

    private static void ConfigureClient(TcpClient tcp, int timeout, int bufferSize)
    {
        tcp.Client.SendTimeout = timeout;
        tcp.SendBufferSize = bufferSize;
        tcp.Client.ReceiveTimeout = timeout;
        tcp.ReceiveBufferSize = bufferSize;
    }

    private static void ProcessIncoming(TorrentClient.TorrentListenBindings host, TcpClient tcp, byte[] buffer)
    {
        var offset = 0;
        try
        {
            var bytesRead = tcp.GetStream().Read(buffer, 0, buffer.Length);
            if (bytesRead <= 0)
            {
                tcp.Close();
                return;
            }

            if (!TryRegisterHandshake(host, tcp, buffer, ref offset, bytesRead))
                tcp.Close();
        }
        catch (IOException ex)
        {
            Debug.WriteLine($"could not read stream from {tcp.Client.RemoteEndPoint}: {ex.Message}");
            tcp.Close();
        }
    }

    private static bool TryRegisterHandshake(
        TorrentClient.TorrentListenBindings host,
        TcpClient tcp,
        byte[] buffer,
        ref int offset,
        int bytesRead)
    {
        foreach (var message in PeerMessage.Decode(buffer, ref offset, bytesRead))
        {
            if (message is not HandshakeMessage hs)
                continue;

            host.RegisterLeecher(tcp, hs);
            return true;
        }

        return false;
    }
}