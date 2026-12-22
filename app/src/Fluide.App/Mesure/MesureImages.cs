using System.Runtime.InteropServices;
using System.Security.Principal;
using Fluide.Core;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Session;

namespace Fluide.App.Mesure;

/// <summary>
/// Note l'instant de chaque image affichée, à partir des événements que Windows publie (ETW).
/// Rien n'est injecté dans le jeu. Windows demande les droits administrateur pour cette lecture,
/// ou l'appartenance au groupe « Utilisateurs du journal de performances ».
/// </summary>
internal sealed class MesureImages : IDisposable
{
    private static readonly Guid Dxgi = new("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9");
    private static readonly Guid D3d9 = new("783ACA0A-790E-4D7F-8451-AA850511C6B9");
    private static readonly Guid DxgKrnl = new("802EC45A-1E99-4B83-9920-87C98277BA9D");
    private const int GardeSuiviMs = 8 * 60_000, GardeAutresMs = 5_000;

    private enum Api { Dxgi, D3d9, Noyau }
    private sealed class Flux { public readonly List<double> Instants = new(); public int? Synchro; }

    private readonly Dictionary<(int Pid, Api Api, ulong Chaine), Flux> _flux = new();
    private readonly object _verrou = new();
    private TraceEventSession? _session;
    private Thread? _fil;
    private double _menage;

    public static bool Autorise
    {
        get
        {
            using var id = WindowsIdentity.GetCurrent();
            var p = new WindowsPrincipal(id);
            return p.IsInRole(WindowsBuiltInRole.Administrator) || p.IsInRole(new SecurityIdentifier("S-1-5-32-559"));
        }
    }

    public bool Active { get; private set; }
    public string? Erreur { get; private set; }
    public int Suivi { get; set; }
    public int Perdus { get { try { return Active ? _session?.EventsLost ?? 0 : 0; } catch (Exception) { return 0; } } }

    public bool Demarrer()
    {
        if (Active) return true;
        if (!Autorise) { Erreur = "Windows demande ton accord pour mesurer les FPS."; return false; }
        try
        {
            _session = new TraceEventSession("Fluide-Images") { StopOnDispose = true, BufferSizeMB = 32 };
            Ecouter(Dxgi, ulong.MaxValue, 42, 55);
            Ecouter(D3d9, ulong.MaxValue, 1);
            Ecouter(DxgKrnl, 0x8000001, 184);
            _session.Source.AllEvents += Recevoir;
            _fil = new Thread(() =>
            {
                try { _session.Source.Process(); }
                catch (Exception e) { Erreur = "La mesure des FPS s'est arrêtée : " + e.Message; }
                Active = false;
            }) { IsBackground = true, Name = "Images", Priority = ThreadPriority.BelowNormal };
            Active = true;
            Erreur = null;
            _fil.Start();
            return true;
        }
        catch (Exception e) when (e is UnauthorizedAccessException or COMException or System.ComponentModel.Win32Exception or IOException)
        {
            Erreur = "Windows a refusé la mesure des FPS : " + e.Message;
            _session?.Dispose();
            _session = null;
            return Active = false;
        }
    }

    private void Ecouter(Guid g, ulong mots, params int[] ids) =>
        _session!.EnableProvider(g, TraceEventLevel.Verbose, mots, new TraceEventProviderOptions { EventIDsToEnable = ids });

    private void Recevoir(TraceEvent e)
    {
        var id = (int)e.ID;
        Api api;
        if (e.ProviderGuid == Dxgi && id is 42 or 55) api = Api.Dxgi;
        else if (e.ProviderGuid == D3d9 && id == 1) api = Api.D3d9;
        else if (e.ProviderGuid == DxgKrnl && id == 184) api = Api.Noyau;
        else return;

        ulong chaine = 0;
        int? synchro = null;
        if (api != Api.Noyau && e.EventDataLength >= e.PointerSize + 4)
        {
            chaine = e.PointerSize == 8 ? (ulong)Marshal.ReadInt64(e.DataStart) : (uint)Marshal.ReadInt32(e.DataStart);
            var drapeaux = Marshal.ReadInt32(e.DataStart, e.PointerSize);
            if (api == Api.Dxgi)
            {
                if ((drapeaux & 1) != 0) return; // DXGI_PRESENT_TEST : rien n'est affiché
                if (id == 42 && e.EventDataLength >= e.PointerSize + 8) synchro = Marshal.ReadInt32(e.DataStart, e.PointerSize + 4);
            }
        }

#pragma warning disable CS0618 // Seule façon de partager l'horloge du premier plan.
        var t = Horloge.EnMs(e.TimeStampQPC);
#pragma warning restore CS0618
        lock (_verrou)
        {
            var cle = (e.ProcessID, api, chaine);
            if (!_flux.TryGetValue(cle, out var f)) _flux[cle] = f = new();
            f.Instants.Add(t);
            f.Synchro = synchro ?? f.Synchro;
            if (t - _menage > 2000) { _menage = t; Menage(t); }
        }
    }

    private void Menage(double t)
    {
        foreach (var k in _flux.Keys.ToList())
        {
            var l = _flux[k].Instants;
            var limite = t - (k.Pid == Suivi ? GardeSuiviMs : GardeAutresMs);
            var n = l.BinarySearch(limite);
            if (n < 0) n = ~n;
            if (n > 0) l.RemoveRange(0, n);
            if (l.Count == 0) _flux.Remove(k);
        }
    }

    /// <summary>Le flux le plus actif du jeu. Le noyau sert seulement si le jeu n'utilise ni DXGI ni D3D9 (Vulkan, OpenGL).</summary>
    private Flux? Principal(int pid, double depuis)
    {
        Flux? meilleur = null;
        var max = 0;
        foreach (var noyau in new[] { false, true })
        {
            foreach (var kv in _flux)
            {
                if (kv.Key.Pid != pid || (kv.Key.Api == Api.Noyau) != noyau) continue;
                var n = Depuis(kv.Value.Instants, depuis);
                if (n > max) { max = n; meilleur = kv.Value; }
            }
            if (meilleur != null) break;
        }
        return meilleur;
    }

    private static int Depuis(List<double> l, double t)
    {
        var i = l.BinarySearch(t);
        return l.Count - (i < 0 ? ~i : i);
    }

    public (List<double> Durees, bool? Synchro) Images(int pid, IReadOnlyList<Periode> periodes)
    {
        if (periodes.Count == 0) return (new(), null);
        lock (_verrou)
        {
            var f = Principal(pid, periodes[0].Debut);
            if (f is null) return (new(), null);
            // Un jeu qui change de mode d'affichage recrée sa chaîne : on garde aussi celles qui la précèdent ou la suivent.
            var principal = _flux.First(x => x.Value == f).Key;
            var morceaux = new List<List<double>> { f.Instants };
            foreach (var kv in _flux.Where(x => x.Key.Pid == pid && x.Key.Api == principal.Api && x.Value != f && x.Value.Instants.Count > 0).OrderByDescending(x => x.Value.Instants.Count))
            {
                var l = kv.Value.Instants;
                if (morceaux.All(m => l[l.Count - 1] < m[0] || l[0] > m[m.Count - 1])) morceaux.Add(l);
            }
            // Les durées sont calculées morceau par morceau : le changement de mode n'est pas compté comme une saccade.
            return (morceaux.OrderBy(m => m[0]).SelectMany(m => FiltreImages.Durees(m, periodes)).ToList(), f.Synchro is { } s ? s > 0 : null);
        }
    }

    /// <summary>FPS approximatifs sur les deux dernières secondes, pour reconnaître un jeu.</summary>
    public double? FpsRecents(int pid)
    {
        if (!Active) return null;
        // Les événements arrivent par paquets, avec environ une seconde de retard.
        var t = Horloge.Ms;
        lock (_verrou) return Principal(pid, t - 4000) is { } f ? (Depuis(f.Instants, t - 4000) - Depuis(f.Instants, t - 2000)) / 2.0 : 0;
    }

    public void Dispose()
    {
        Active = false;
        _session?.Dispose();
        _fil?.Join(2000);
        _session = null;
    }
}
