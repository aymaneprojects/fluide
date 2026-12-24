using Newtonsoft.Json;

namespace Fluide.Core;

/// <summary>Seuils du diagnostic. Valeurs de départ du dossier, à calibrer. Modifiables dans regles.json.</summary>
public sealed record Regles
{
    public static readonly Regles ParDefaut = new();

    public double SaccadeMs { get; init; } = 25;
    public double SaccadeFoisMediane { get; init; } = 2.5;
    /// <summary>À partir de ce nombre par minute, on parle de « beaucoup de saccades ».</summary>
    public double SaccadesParMinuteBeaucoup { get; init; } = 10;

    public double ReseauPertesPourcent { get; init; } = 2;
    public double ReseauVariationMs { get; init; } = 40;
    /// <summary>Évite de crier au réseau pour un seul paquet perdu.</summary>
    public int ReseauPertesMinimum { get; init; } = 2;

    public double VramPourcent { get; init; } = 95;
    public double RamPourcent { get; init; } = 90;
    public double CartePourcent { get; init; } = 95;
    public double CarteLibrePourcent { get; init; } = 85;
    public double CoeurPourcent { get; init; } = 90;
    public double ProcesseurTotalPourcent { get; init; } = 85;

    public double ObjectifTolerancePourcent { get; init; } = 5;
    public double RegulariteTolerancePourcent { get; init; } = 10;
    public double RegulariteMinimum { get; init; } = 0.9;
    public double LimiteFpsTolerancePourcent { get; init; } = 3;

    public double DureeMinimumSecondes { get; init; } = 20;
    public int ImagesMinimum { get; init; } = 200;

    /// <summary>Un fichier absent, abîmé ou absurde ne doit jamais empêcher l'appli de marcher.</summary>
    public static Regles Lire(string chemin)
    {
        try
        {
            var r = JsonConvert.DeserializeObject<Regles>(File.ReadAllText(chemin));
            return r is { SaccadeMs: > 0, SaccadeFoisMediane: >= 1, ImagesMinimum: > 0, DureeMinimumSecondes: > 0 } ? r : ParDefaut;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { return ParDefaut; }
    }
}
