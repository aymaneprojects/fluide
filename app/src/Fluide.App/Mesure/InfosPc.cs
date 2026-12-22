using System.Management;
using System.Runtime.InteropServices;
using Fluide.Core;

namespace Fluide.App.Mesure;

internal enum Niveau { Bon, ACorriger, Info }

internal sealed record Controle(string Nom, string Valeur, Niveau Niveau, string? Conseil = null);

internal sealed record BilanPc(IReadOnlyList<Controle> Controles, bool CarteAmd, IReadOnlyList<ProfilRadeon> Radeon);

/// <summary>Regarde la configuration du PC. Ne change rien.</summary>
internal static class InfosPc
{
    public static BilanPc Lire(IReadOnlyCollection<string> disquesDesJeux)
    {
        var l = new List<Controle>();
        Essayer(l, "Processeur", () => Wmi("Win32_Processor", "Name").Select(p => new Controle("Processeur", Texte(p["Name"]), Niveau.Info)));
        var cartes = Cartes.Lister();
        Essayer(l, "Carte graphique", () => CartesEtPilotes(cartes));
        Essayer(l, "RAM", Ram);
        Essayer(l, "Écran", Ecrans);
        Essayer(l, "Alimentation", () => [Alimentation()]);
        Essayer(l, "Espace disque", () => Disques(disquesDesJeux));
        // Un Ryzen a souvent une puce AMD intégrée à côté d'une carte NVIDIA : seule la carte principale compte.
        var amd = cartes.OrderByDescending(c => c.VramGo).FirstOrDefault()?.EstAmd == true;
        return new(l, amd, amd ? Radeon() : Array.Empty<ProfilRadeon>());
    }

    /// <summary>Une mesure impossible s'affiche comme telle et n'empêche pas les autres.</summary>
    private static void Essayer(List<Controle> l, string nom, Func<IEnumerable<Controle>> f)
    {
        try
        {
            var r = f().ToList();
            l.AddRange(r.Count > 0 ? r : [new Controle(nom, "Non lu", Niveau.Info)]);
        }
        catch (Exception e) when (e is ManagementException or COMException or IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException or FormatException or InvalidCastException)
        {
            Journal.Ecrire(e);
            l.Add(new(nom, "Non lu", Niveau.Info));
        }
    }

    private static List<Dictionary<string, object?>> Wmi(string classe, params string[] champs)
    {
        using var r = new ManagementObjectSearcher($"SELECT {string.Join(",", champs)} FROM {classe}");
        using var c = r.Get();
        var res = new List<Dictionary<string, object?>>();
        foreach (var o in c)
            using (o) res.Add(champs.ToDictionary(x => x, x => (object?)o[x]));
        return res;
    }

    private static string Texte(object? o) => o?.ToString()?.Trim() is { Length: > 0 } s ? s : "Inconnu";
    private static double Nombre(object? o) => o is null ? 0 : Convert.ToDouble(o);

    private static IEnumerable<Controle> CartesEtPilotes(IReadOnlyList<Carte> cartes)
    {
        foreach (var c in cartes) yield return new("Carte graphique", c.VramGo >= 1 ? $"{c.Nom}, {Math.Round(c.VramGo)} Go" : c.Nom, Niveau.Info);
        foreach (var v in Wmi("Win32_VideoController", "Name", "DriverVersion", "DriverDate"))
        {
            if (cartes.All(c => c.Nom != Texte(v["Name"])) || v["DriverDate"] is not string d) continue;
            var date = ManagementDateTimeConverter.ToDateTime(d);
            var vieux = (DateTime.Now - date).TotalDays > 365;
            yield return new("Pilote graphique", $"{Texte(v["DriverVersion"])}, du {date:dd/MM/yyyy}", vieux ? Niveau.ACorriger : Niveau.Bon,
                vieux ? "Ce pilote a plus d'un an. Cherche une version récente sur le site du fabricant de ta carte." : null);
        }
    }

    private static IEnumerable<Controle> Ram()
    {
        var b = Wmi("Win32_PhysicalMemory", "Capacity", "Speed", "ConfiguredClockSpeed");
        if (b.Count == 0) yield break;
        var go = b.Sum(x => Nombre(x["Capacity"])) / (1024.0 * 1024 * 1024);
        yield return new("Barrettes de RAM", $"{b.Count} barrette{(b.Count > 1 ? "s" : "")}, {go:0} Go au total", b.Count > 1 ? Niveau.Bon : Niveau.ACorriger,
            b.Count > 1 ? null : "Avec une seule barrette, la RAM va souvent deux fois moins vite. Ne change rien avant d'avoir un verdict qui accuse le processeur ou la RAM.");
        var reelle = b.Min(x => Nombre(x["ConfiguredClockSpeed"]));
        var prevue = b.Min(x => Nombre(x["Speed"]));
        if (reelle <= 0) yield break;
        var lente = prevue > 0 && reelle < prevue * .95;
        // 2133, 2400 et 2666 sont les vitesses par défaut de la DDR4 : souvent un profil XMP/EXPO éteint, mais pas toujours.
        var defaut = !lente && reelle is 2133 or 2400 or 2666;
        yield return new("Vitesse de la RAM", $"{reelle:0} MT/s" + (lente ? $" (prévue pour {prevue:0})" : ""), lente ? Niveau.ACorriger : defaut ? Niveau.Info : Niveau.Bon,
            lente ? "Ta RAM tourne moins vite que prévu. Cherche le réglage XMP, DOCP ou EXPO dans le BIOS."
            : defaut ? "C'est une vitesse par défaut. Si tes barrettes sont vendues pour plus, active XMP, DOCP ou EXPO dans le BIOS." : null);
    }

    private static IEnumerable<Controle> Ecrans()
    {
        foreach (var e in System.Windows.Forms.Screen.AllScreens)
        {
            if (Natif.Mode(e.DeviceName) is not { } m) continue;
            var max = Natif.Modes(e.DeviceName).Where(x => x.Largeur == m.Largeur && x.Hauteur == m.Hauteur).Select(x => x.Frequence).DefaultIfEmpty(m.Frequence).Max();
            var bas = max > m.Frequence + 2;
            yield return new(e.Primary ? "Écran principal" : "Autre écran", $"{m.Largeur} × {m.Hauteur}, {m.Frequence} Hz", bas ? Niveau.ACorriger : Niveau.Bon,
                bas ? $"Ton écran peut monter à {max} Hz. Règle-le dans Paramètres > Système > Affichage > Affichage avancé." : null);
        }
    }

    private static Controle Alimentation()
    {
        if (System.Windows.Forms.SystemInformation.PowerStatus.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Offline)
            return new("Alimentation", "Sur batterie", Niveau.ACorriger, "Branche ton PC : sur batterie, il ralentit pour tenir plus longtemps.");
        if (Natif.PowerGetActiveScheme(IntPtr.Zero, out var p) != 0) return new("Alimentation", "Non lu", Niveau.Info);
        var g = Marshal.PtrToStructure<Guid>(p);
        Natif.LocalFree(p);
        // Le curseur « Mode d'alimentation » de Windows 11 se pose par-dessus le plan classique.
        try
        {
            if (Natif.PowerGetEffectiveOverlayScheme(out var mode) == 0 && mode == new Guid("961cc777-2547-4f9d-8174-7d86181b8a7a"))
                return new("Alimentation", "Meilleure efficacité énergétique", Niveau.ACorriger, "Dans Paramètres > Système > Alimentation, choisis « Équilibré » ou « Meilleures performances ».");
        }
        catch (EntryPointNotFoundException) { } // Windows 10 ancien
        return g.ToString() switch
        {
            "a1841308-3541-4fab-bc81-f71556f20b4a" => new("Alimentation", "Économie d'énergie", Niveau.ACorriger, "Passe en mode « Utilisation normale » dans les options d'alimentation."),
            "381b4222-f694-41f0-9685-ff5bb260df2e" => new("Alimentation", "Utilisation normale", Niveau.Bon),
            "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c" or "e9a42b02-d5df-448d-aa00-03f14749eb61" => new("Alimentation", "Performances élevées", Niveau.Bon),
            _ => new("Alimentation", "Mode personnalisé", Niveau.Info),
        };
    }

    private static IEnumerable<Controle> Disques(IReadOnlyCollection<string> jeux)
    {
        var systeme = Path.GetPathRoot(Environment.SystemDirectory);
        foreach (var r in jeux.Prepend(systeme).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var d = new DriveInfo(r);
            if (!d.IsReady) continue;
            double go = d.AvailableFreeSpace / 1073741824.0, part = 100.0 * d.AvailableFreeSpace / d.TotalSize;
            var plein = go < 15 || part < 5;
            yield return new($"Disque {d.Name.TrimEnd('\\')}", $"{go:0} Go libres", plein ? Niveau.ACorriger : Niveau.Bon,
                plein ? "Le disque est presque plein. Désinstalle un jeu que tu n'utilises plus." : null);
        }
    }

    /// <summary>Fichier d'AMD, lu sans jamais y écrire. Absent ou illisible : la liste est vide.</summary>
    private static IReadOnlyList<ProfilRadeon> Radeon()
    {
        var f = Path.Combine(Path.GetDirectoryName(Journal.Dossier)!, "AMD", "CN", "gmdb.blb");
        try
        {
            if (!File.Exists(f)) return Array.Empty<ProfilRadeon>();
            using var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var r = new StreamReader(s);
            return LecteurRadeon.Lire(r.ReadToEnd());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return Array.Empty<ProfilRadeon>(); }
    }
}
