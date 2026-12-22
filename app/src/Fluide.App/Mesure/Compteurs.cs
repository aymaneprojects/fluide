using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Fluide.App.Mesure;

/// <summary>
/// Compteurs de performance Windows, lus par leur nom anglais : en français, les noms sont traduits.
/// </summary>
internal sealed class Compteurs : IDisposable
{
    [StructLayout(LayoutKind.Sequential)] private struct Valeur { public uint Etat; private readonly uint _p; public double Double; }
    [StructLayout(LayoutKind.Sequential)] private struct Element { public IntPtr Nom; public Valeur V; }

    [DllImport("pdh.dll", CharSet = CharSet.Unicode)] private static extern uint PdhOpenQuery(string? s, IntPtr d, out IntPtr q);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)] private static extern uint PdhAddEnglishCounter(IntPtr q, string c, IntPtr d, out IntPtr h);
    [DllImport("pdh.dll")] private static extern uint PdhCollectQueryData(IntPtr q);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)] private static extern uint PdhGetFormattedCounterArray(IntPtr h, uint f, ref uint taille, out uint n, IntPtr b);
    [DllImport("pdh.dll")] private static extern uint PdhCloseQuery(IntPtr q);

    private const uint Double = 0x200, PasDePlafond = 0x8000, PlusDeDonnees = 0x800007D2;
    private static readonly Regex Moteur = new(@"^pid_(\d+)_luid_(0x[0-9a-f]+)_(0x[0-9a-f]+)_phys_(\d+)_eng_(\d+)_engtype_(.*)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex Luid = new(@"^luid_(0x[0-9a-f]+)_(0x[0-9a-f]+)_", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private IntPtr _requete;
    private readonly IntPtr _processeur, _carte, _vram;

    public Compteurs()
    {
        if (PdhOpenQuery(null, IntPtr.Zero, out _requete) != 0) { _requete = IntPtr.Zero; return; }
        _processeur = Ajouter(@"\Processor Information(*)\% Processor Time");
        _carte = Ajouter(@"\GPU Engine(*)\Utilization Percentage");
        _vram = Ajouter(@"\GPU Adapter Memory(*)\Dedicated Usage");
        PdhCollectQueryData(_requete);
    }

    private IntPtr Ajouter(string c) => PdhAddEnglishCounter(_requete, c, IntPtr.Zero, out var h) == 0 ? h : IntPtr.Zero;

    public sealed record Lecture(double? Total, double? CoeurMax, double? Carte, long? Adaptateur, double? VramGo);

    /// <param name="pid">Le jeu : on regarde la carte qu'il utilise, sur un PC qui en a deux.</param>
    public Lecture Lire(int pid)
    {
        if (_requete == IntPtr.Zero || PdhCollectQueryData(_requete) != 0) return new(null, null, null, null, null);

        double? total = null, max = null;
        foreach (var (nom, v) in Tableau(_processeur))
        {
            if (nom == "_Total") total = v;
            else if (!nom.EndsWith("_Total", StringComparison.OrdinalIgnoreCase)) max = Math.Max(max ?? 0, v);
        }

        // Comme le Gestionnaire des tâches : somme des processus par moteur, puis le moteur le plus chargé.
        var moteurs = new Dictionary<(long Luid, string Moteur), double>();
        var jeu = new Dictionary<long, double>();
        foreach (var (nom, v) in Tableau(_carte))
        {
            var m = Moteur.Match(nom);
            if (!m.Success) continue;
            var type = m.Groups[6].Value;
            if (type.StartsWith("Video", StringComparison.OrdinalIgnoreCase) || type.StartsWith("Copy", StringComparison.OrdinalIgnoreCase)) continue;
            var luid = EnLuid(m.Groups[2].Value, m.Groups[3].Value);
            var cle = (luid, m.Groups[4].Value + "/" + m.Groups[5].Value);
            moteurs.TryGetValue(cle, out var a);
            moteurs[cle] = a + v;
            if (m.Groups[1].Value != pid.ToString(CultureInfo.InvariantCulture)) continue;
            jeu.TryGetValue(luid, out var b);
            jeu[luid] = b + v;
        }

        double? carte = null, vram = null;
        long? luidJeu = null;
        if (moteurs.Count > 0)
        {
            luidJeu = jeu.Count > 0 && jeu.Values.Max() > 0 ? jeu.OrderByDescending(x => x.Value).First().Key : moteurs.OrderByDescending(x => x.Value).First().Key.Luid;
            carte = Math.Min(100, moteurs.Where(x => x.Key.Luid == luidJeu).Max(x => x.Value));
            foreach (var (nom, v) in Tableau(_vram))
                if (Luid.Match(nom) is { Success: true } m && EnLuid(m.Groups[1].Value, m.Groups[2].Value) == luidJeu) vram = (vram ?? 0) + v / (1024.0 * 1024 * 1024);
        }
        return new(total, max, carte, luidJeu, vram);
    }

    private static long EnLuid(string haut, string bas) => ((long)Convert.ToInt32(haut, 16) << 32) | Convert.ToUInt32(bas, 16);

    private static List<(string, double)> Tableau(IntPtr compteur)
    {
        var res = new List<(string, double)>();
        if (compteur == IntPtr.Zero) return res;
        uint taille = 0;
        if (PdhGetFormattedCounterArray(compteur, Double | PasDePlafond, ref taille, out _, IntPtr.Zero) != PlusDeDonnees) return res;
        var tampon = Marshal.AllocHGlobal((int)taille);
        try
        {
            if (PdhGetFormattedCounterArray(compteur, Double | PasDePlafond, ref taille, out var n, tampon) != 0) return res;
            var pas = Marshal.SizeOf<Element>();
            for (var i = 0; i < n; i++)
            {
                var e = Marshal.PtrToStructure<Element>(tampon + i * pas);
                if (e.V.Etat is 0 or 1) res.Add((Marshal.PtrToStringUni(e.Nom) ?? "", Math.Max(0, e.V.Double)));
            }
        }
        finally { Marshal.FreeHGlobal(tampon); }
        return res;
    }

    public void Dispose()
    {
        if (_requete != IntPtr.Zero) PdhCloseQuery(_requete);
        _requete = IntPtr.Zero;
    }
}
