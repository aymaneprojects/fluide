using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Envoi = Fluide.Core.Ping;

namespace Fluide.App.Mesure;

/// <summary>Un ping par seconde vers la box et vers internet (1.1.1.1). Aucune donnée du joueur n'est envoyée.</summary>
internal sealed class Reseau
{
    private static readonly IPAddress Internet = IPAddress.Parse("1.1.1.1");
    private IPAddress? _box;
    private double _boxLue = double.NegativeInfinity;
    private Task<Envoi?>? _versBox, _versInternet;

    /// <summary>Rend les réponses du tour précédent et lance le tour suivant. Ne bloque pas.</summary>
    public (Envoi? Box, Envoi? Internet) Tour()
    {
        var r = (Reponse(_versBox), Reponse(_versInternet));
        if (Horloge.Ms - _boxLue > 30_000) { _boxLue = Horloge.Ms; _box = ChercherBox(); }
        if (_versBox is null or { IsCompleted: true }) _versBox = _box is null ? null : Envoyer(_box);
        if (_versInternet is null or { IsCompleted: true }) _versInternet = Envoyer(Internet);
        return r;
    }

    private static Envoi? Reponse(Task<Envoi?>? t) => t is { Status: TaskStatus.RanToCompletion } ? t.Result : null;

    private static async Task<Envoi?> Envoyer(IPAddress a)
    {
        try
        {
            using var p = new Ping();
            var r = await p.SendPingAsync(a, 900).ConfigureAwait(false);
            return new(r.Status == IPStatus.Success ? r.RoundtripTime : null);
        }
        catch (Exception e) when (e is PingException or InvalidOperationException or SocketException) { return new((double?)null); }
    }

    private static IPAddress? ChercherBox()
    {
        try
        {
            // L'interface que Windows prend pour aller sur internet, pas celle d'un VPN ou d'une machine virtuelle.
            if (Natif.GetBestInterface(BitConverter.ToUInt32(Internet.GetAddressBytes(), 0), out var index) != 0) return null;
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(i => i.OperationalStatus == OperationalStatus.Up && i.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
                    && i.Supports(NetworkInterfaceComponent.IPv4) && i.GetIPProperties().GetIPv4Properties()?.Index == index)
                .SelectMany(i => i.GetIPProperties().GatewayAddresses).Select(g => g.Address)
                .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && !a.Equals(IPAddress.Any));
        }
        catch (NetworkInformationException) { return null; }
    }
}
