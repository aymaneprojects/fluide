using Newtonsoft.Json;

namespace Fluide.Core;

/// <summary>Lit et écrit les fichiers de Fluide. Tout reste sur le PC.</summary>
public sealed class Magasin
{
    private static readonly JsonSerializerSettings Json = new() { ObjectCreationHandling = ObjectCreationHandling.Replace };
    private readonly string _tests;
    private readonly string _reglages;

    public string Dossier { get; }

    public Magasin(string dossier)
    {
        Dossier = dossier;
        _tests = Path.Combine(dossier, "tests");
        _reglages = Path.Combine(dossier, "reglages.json");
        Directory.CreateDirectory(_tests);
    }

    public void Enregistrer(TestEnregistre t) => Ecrire(Path.Combine(_tests, t.Id + ".json"), t);

    /// <summary>Du plus récent au plus ancien. Un fichier abîmé est ignoré, pas supprimé.</summary>
    public List<TestEnregistre> Tests() => Directory.EnumerateFiles(_tests, "*.json").Select(Lire<TestEnregistre>)
        .Where(t => t is { Stats: not null, Images: not null, Moyennes: not null }).Select(t => t!).OrderByDescending(t => t.DateUtc).ToList();

    public void Supprimer(TestEnregistre t)
    {
        // L'identifiant vient d'un fichier : on refuse tout ce qui n'est pas un Guid.
        if (Guid.TryParseExact(t.Id, "N", out _)) File.Delete(Path.Combine(_tests, t.Id + ".json"));
    }

    public Reglages Reglages() => Lire<Reglages>(_reglages) is { } r && r.Jeux is not null && r.PasDesJeux is not null && r.ObjectifFps is >= 20 and <= 1000 ? r : new();

    public void Enregistrer(Reglages r) => Ecrire(_reglages, r);

    private static T? Lire<T>(string f) where T : class
    {
        try { return JsonConvert.DeserializeObject<T>(File.ReadAllText(f), Json); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { return null; }
    }

    private static void Ecrire(string f, object o)
    {
        // Écriture à côté puis remplacement : une coupure ne laisse pas un fichier à moitié écrit.
        var tmp = f + ".tmp";
        File.WriteAllText(tmp, JsonConvert.SerializeObject(o, Json));
        if (File.Exists(f)) File.Replace(tmp, f, null); else File.Move(tmp, f);
    }
}

public sealed record Reglages
{
    public int ObjectifFps { get; init; } = 60;
    /// <summary>Demander les droits administrateur au démarrage pour mesurer les FPS.</summary>
    public bool MesurerFpsAuDemarrage { get; init; }
    public bool GuideVu { get; init; }
    /// <summary>Exécutables que le joueur a désignés comme des jeux.</summary>
    public IReadOnlyList<string> Jeux { get; init; } = Array.Empty<string>();
    /// <summary>Exécutables pris pour des jeux par erreur, signalés par le joueur.</summary>
    public IReadOnlyList<string> PasDesJeux { get; init; } = Array.Empty<string>();
}
