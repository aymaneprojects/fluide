using System.Diagnostics;
using Fluide.Core;

namespace Fluide.App.Mesure;

internal sealed record Appli(string Nom, string Executable, double Processeur, double RamMo, bool Protegee, IReadOnlyList<int> Pids);

internal enum Fermeture { Fermee, EncoreOuverte, Refusee }

/// <summary>
/// Applis ouvertes, regroupées par nom. N'ouvre les processus qu'avec le droit minimal,
/// et refuse de fermer Windows, les jeux et les anti-triches.
/// </summary>
internal sealed class ApplisEnFond
{
    private static readonly string DossierWindows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
    private static readonly int Session = MaSession();
    private readonly Dictionary<int, (long Creation, long Travail)> _avant = new();
    private readonly Dictionary<string, string> _noms = new(StringComparer.OrdinalIgnoreCase);
    private double _instant;

    /// <summary>La consommation est calculée depuis l'appel précédent ; elle vaut 0 au premier.</summary>
    public List<Appli> Lister(IReadOnlyCollection<string> jeux)
    {
        var t = Horloge.Ms;
        var ecart = _avant.Count > 0 ? t - _instant : 0;
        _instant = t;
        var vus = new HashSet<int>();
        var lignes = new List<(string Exe, string? Chemin, double Cpu, double Ram, int Pid, bool Protege)>();
        foreach (var p in Process.GetProcesses())
            using (p)
            {
                if (p.Id <= 4 || p.SessionId != Session) continue;
                var chemin = Natif.Chemin(p.Id);
                double cpu = 0;
                if (Natif.Temps(p.Id) is { } n)
                {
                    if (ecart > 0 && _avant.TryGetValue(p.Id, out var a) && a.Creation == n.Creation)
                        cpu = Math.Max(0, 100 * (n.Travail - a.Travail) / 10_000.0 / ecart / Environment.ProcessorCount);
                    _avant[p.Id] = n;
                    vus.Add(p.Id);
                }
                lignes.Add((p.ProcessName, chemin, cpu, p.WorkingSet64 / 1048576.0, p.Id, Processus.EstProtege(p.ProcessName, chemin, DossierWindows, jeux)));
            }
        foreach (var mort in _avant.Keys.Where(k => !vus.Contains(k)).ToList()) _avant.Remove(mort);

        return lignes.GroupBy(l => l.Exe, StringComparer.OrdinalIgnoreCase)
            .Select(g => new Appli(Nom(g.Key, g.FirstOrDefault(x => x.Chemin != null).Chemin), g.Key, g.Sum(x => x.Cpu), g.Sum(x => x.Ram), g.Any(x => x.Protege), g.Select(x => x.Pid).ToList()))
            .OrderByDescending(a => Math.Round(a.Processeur)).ThenByDescending(a => a.RamMo).ToList();
    }

    private string Nom(string exe, string? chemin)
    {
        if (_noms.TryGetValue(exe, out var n)) return n;
        return _noms[exe] = Description(chemin) ?? exe;
    }

    /// <summary>Lit le fichier sur le disque, pas le processus.</summary>
    public static string? Description(string? chemin)
    {
        try
        {
            var d = chemin is null ? null : FileVersionInfo.GetVersionInfo(chemin).FileDescription?.Trim();
            return string.IsNullOrEmpty(d) || d!.Length > 48 ? null : d;
        }
        catch (Exception e) when (e is IOException or ArgumentException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>Demande poliment d'abord. « forcer » coupe l'appli, après une deuxième confirmation du joueur.</summary>
    public static async Task<Fermeture> Fermer(Appli a, IReadOnlyCollection<string> jeux, bool forcer)
    {
        if (a.Protegee) return Fermeture.Refusee;
        var refus = false;
        foreach (var pid in Vivants(a))
        {
            // On revérifie : le numéro a pu être repris par un autre programme entre-temps.
            if (Processus.EstProtege(a.Executable, Natif.Chemin(pid), DossierWindows, jeux)) { refus = true; continue; }
            // Même ouverture pour vérifier et couper : le numéro ne peut pas changer de main entre les deux.
            if (forcer) refus |= !Natif.AvecProcessus(pid, h => !Processus.EstProtege(a.Executable, Natif.CheminDe(h), DossierWindows, jeux) && Natif.TerminateProcess(h, 1), Natif.Terminer | Natif.InfoLimitee) && Natif.EstVivant(pid);
            else
                try { using var p = Process.GetProcessById(pid); p.CloseMainWindow(); }
                catch (Exception e) when (e is ArgumentException or InvalidOperationException) { }
        }
        for (var i = 0; i < 16 && Vivants(a).Count > 0; i++) await Task.Delay(250);
        return Vivants(a).Count == 0 ? Fermeture.Fermee : refus ? Fermeture.Refusee : Fermeture.EncoreOuverte;
    }

    /// <summary>Les applis d'un autre compte ouvert sur le PC ne nous regardent pas.</summary>
    private static int MaSession() { using var p = Process.GetCurrentProcess(); return p.SessionId; }

    private static List<int> Vivants(Appli a)
    {
        var l = Process.GetProcessesByName(a.Executable);
        var ids = l.Where(p => p.SessionId == Session).Select(p => p.Id).ToList();
        foreach (var p in l) p.Dispose();
        return ids;
    }
}
