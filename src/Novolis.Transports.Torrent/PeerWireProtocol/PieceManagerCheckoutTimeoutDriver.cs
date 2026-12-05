namespace Novolis.Transports.Torrent.PeerWireProtocol;

internal static class PieceManagerCheckoutTimeoutDriver
{
    public static void Run(PieceManager.PieceCheckoutTimeoutBindings host)
    {
        Thread.CurrentThread.Name = "piece manager checker";
        host.PauseTimer();

        var expired = host.FindExpiredCheckouts();
        host.RemoveExpiredCheckouts(expired);

        host.ResumeTimer();
    }
}