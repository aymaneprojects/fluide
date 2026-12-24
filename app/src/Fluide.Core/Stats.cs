namespace Fluide.Core;

public sealed record StatsImages
{
    /// <summary>Toujours une nouvelle instance : Newtonsoft remplit les objets par défaut qu'il trouve.</summary>
    public static StatsImages Vide => new();

    public int Nombre { get; init; }
    public double DureeSecondes { get; init; }
    public double FpsMoyen { get; init; }
    /// <summary>99 % des images s'affichent plus vite que cette valeur.</summary>
    public double UnPourcentBas { get; init; }
    /// <summary>Pesée par le temps : un menu à 600 FPS ne compte que pour les secondes qu'il a duré.</summary>
    public double MedianeMs { get; init; }
    public double PireMs { get; init; }
    public int Saccades { get; init; }
    /// <summary>Part des images dont la durée reste proche de la médiane.</summary>
    public double Regularite { get; init; }

    public double SaccadesParMinute => DureeSecondes > 0 ? Saccades * 60 / DureeSecondes : 0;

    public static StatsImages Calculer(IReadOnlyList<double> images, Regles? regles = null)
    {
        images = images.Where(x => x is >= 0 and < double.PositiveInfinity).ToList();
        if (images.Count == 0) return Vide;
        var r = regles ?? Regles.ParDefaut;
        var tri = images.OrderBy(x => x).ToArray();
        var total = tri.Sum();
        var mediane = MedianeTemps(tri, total);
        var tolerance = mediane * r.RegulariteTolerancePourcent / 100;
        return new()
        {
            Nombre = tri.Length,
            DureeSecondes = total / 1000,
            FpsMoyen = total > 0 ? 1000 * tri.Length / total : 0,
            UnPourcentBas = Centile(tri, 99) is > 0 and var c ? 1000 / c : 0,
            MedianeMs = mediane,
            PireMs = tri[tri.Length - 1],
            Saccades = tri.Count(x => EstSaccade(x, mediane, r)),
            Regularite = (double)tri.Count(x => Math.Abs(x - mediane) <= tolerance) / tri.Length,
        };
    }

    /// <summary>La durée d'image atteinte à la moitié du temps de jeu.</summary>
    private static double MedianeTemps(double[] tri, double total)
    {
        var cumul = 0.0;
        foreach (var x in tri)
            if ((cumul += x) >= total / 2) return x;
        return tri[tri.Length - 1];
    }

    public static bool EstSaccade(double ms, double medianeMs, Regles r) => ms > r.SaccadeMs && ms > r.SaccadeFoisMediane * medianeMs;

    /// <summary>Centile avec interpolation linéaire, sur un tableau déjà trié.</summary>
    public static double Centile(IReadOnlyList<double> tri, double p)
    {
        if (tri.Count == 0) return 0;
        var pos = p / 100 * (tri.Count - 1);
        var bas = (int)Math.Floor(pos);
        var haut = Math.Min(bas + 1, tri.Count - 1);
        return tri[bas] + (tri[haut] - tri[bas]) * (pos - bas);
    }
}

public sealed record StatsReseau(double MedianeMs, double VariationMs, double PertesPourcent, int Envois)
{
    /// <summary>Nul si rien n'a jamais répondu : un ping bloqué par la box n'est pas une panne.</summary>
    public static StatsReseau? Calculer(IEnumerable<Ping?> pings)
    {
        var l = pings.Where(p => p != null).Select(p => p!.Ms).ToList();
        var ok = l.Where(x => x.HasValue).Select(x => x!.Value).OrderBy(x => x).ToArray();
        if (ok.Length == 0) return null;
        return new(StatsImages.Centile(ok, 50), StatsImages.Centile(ok, 95) - StatsImages.Centile(ok, 5),
            100.0 * (l.Count - ok.Length) / l.Count, l.Count);
    }
}

/// <summary>Une période pendant laquelle le jeu était au premier plan, en ms.</summary>
public readonly record struct Periode(double Debut, double Fin);

public static class FiltreImages
{
    /// <summary>
    /// Transforme des instants d'affichage en durées. Une durée n'est gardée que si ses deux bouts
    /// sont dans la même période : un Alt+Tab ne devient jamais une fausse saccade.
    /// </summary>
    public static List<double> Durees(IReadOnlyList<double> instants, IReadOnlyList<Periode> periodes)
    {
        var res = new List<double>();
        foreach (var p in periodes)
        {
            var i = PremierApres(instants, p.Debut);
            for (i++; i < instants.Count && instants[i] <= p.Fin; i++)
            {
                var d = instants[i] - instants[i - 1];
                if (d > 0) res.Add(d);
            }
        }
        return res;
    }

    private static int PremierApres(IReadOnlyList<double> l, double t)
    {
        int a = 0, b = l.Count;
        while (a < b) { var m = (a + b) / 2; if (l[m] < t) a = m + 1; else b = m; }
        return a;
    }
}
