namespace Fluide.Core;

/// <summary>Relevé d'une seconde. Une valeur nulle veut dire « non mesuré », jamais « zéro ».</summary>
public sealed record Releve
{
    public double? Carte { get; init; }
    public double? VramUtiliseeGo { get; init; }
    public double? VramTotaleGo { get; init; }
    public double? ProcesseurTotal { get; init; }
    public double? CoeurMax { get; init; }
    public double? RamUtiliseeGo { get; init; }
    public double? RamTotaleGo { get; init; }
    public Ping? Box { get; init; }
    public Ping? Internet { get; init; }

    public double? VramPourcent => Pourcent(VramUtiliseeGo, VramTotaleGo);
    public double? RamPourcent => Pourcent(RamUtiliseeGo, RamTotaleGo);

    private static double? Pourcent(double? a, double? b) => a is { } x && b is > 0 and { } y ? 100 * x / y : null;
}

/// <summary>Un envoi. <c>Ms</c> est nul quand la réponse n'est pas arrivée.</summary>
public sealed record Ping(double? Ms);

public sealed record AppliFond(string Nom, double Processeur, double RamMo);

/// <summary>Tout ce que le diagnostic a le droit de savoir.</summary>
public sealed record Mesures
{
    /// <summary>Durée de chaque image en ms, jeu au premier plan uniquement.</summary>
    public IReadOnlyList<double> Images { get; init; } = Array.Empty<double>();
    public IReadOnlyList<Releve> Releves { get; init; } = Array.Empty<Releve>();
    public int ObjectifFps { get; init; } = 60;
    public double? FrequenceEcran { get; init; }
    public bool? SynchroVerticale { get; init; }
    public IReadOnlyList<AppliFond> Applis { get; init; } = Array.Empty<AppliFond>();
}

public enum Cause { DonneesInsuffisantes, Reseau, MemoireVideo, Ram, CarteGraphique, Processeur, FpsLimites, SansCauseClaire, ToutVaBien }

public enum Confiance { Faible, Moyenne, Elevee }

public sealed record Verdict
{
    public Cause Cause { get; init; }
    public string Titre { get; init; } = "";
    public string Resume { get; init; } = "";
    public Confiance Confiance { get; init; }
    public IReadOnlyList<string> Preuves { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Actions { get; init; } = Array.Empty<string>();
}

public sealed record Diagnostic(Verdict Principal, IReadOnlyList<Verdict> Autres);

/// <summary>Un test enregistré. Aucun chemin ni nom d'utilisateur n'est conservé.</summary>
public sealed record TestEnregistre
{
    public int Format { get; init; } = 1;
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public DateTime DateUtc { get; init; } = DateTime.UtcNow;
    public string Jeu { get; init; } = "";
    public string Executable { get; init; } = "";
    public int ObjectifFps { get; init; }
    public StatsImages Stats { get; init; } = StatsImages.Vide;
    public ResumeReleves Moyennes { get; init; } = new();
    public Diagnostic? Diagnostic { get; init; }
    /// <summary>Durée des images en ms, arrondies, pour redessiner la bande.</summary>
    public IReadOnlyList<float> Images { get; init; } = Array.Empty<float>();
}

public sealed record ResumeReleves
{
    public double? Carte { get; init; }
    public double? CoeurMax { get; init; }
    public double? ProcesseurTotal { get; init; }
    public double? VramPourcent { get; init; }
    public double? RamPourcent { get; init; }
    public double? PingMs { get; init; }
    public double? PertesPourcent { get; init; }

    public static ResumeReleves Depuis(IReadOnlyList<Releve> r)
    {
        var net = StatsReseau.Calculer(r.Select(x => x.Internet));
        return new()
        {
            Carte = Moy(r.Select(x => x.Carte)), CoeurMax = Moy(r.Select(x => x.CoeurMax)),
            ProcesseurTotal = Moy(r.Select(x => x.ProcesseurTotal)), VramPourcent = Moy(r.Select(x => x.VramPourcent)),
            RamPourcent = Moy(r.Select(x => x.RamPourcent)), PingMs = net?.MedianeMs, PertesPourcent = net?.PertesPourcent,
        };
    }

    internal static double? Moy(IEnumerable<double?> v)
    {
        var l = v.Where(x => x.HasValue).Select(x => x!.Value).ToList();
        return l.Count == 0 ? null : l.Average();
    }
}
