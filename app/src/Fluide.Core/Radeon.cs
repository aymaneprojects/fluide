using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Fluide.Core;

public sealed record ProfilRadeon(string Jeu, string? Executable, bool? GenerationImages, bool? SuperResolution);

/// <summary>
/// Lecture seule de gmdb.blb (AMD Adrenalin). Format non documenté : on cherche les clés connues
/// où qu'elles soient, et on rend une liste vide au moindre doute.
/// </summary>
public static class LecteurRadeon
{
    private static readonly string[] ClesNom = ["title", "name", "game_name", "display_name", "app_name"];
    private static readonly string[] ClesExe = ["exe", "exe_name", "exe_path", "executable", "path", "process", "app_path", "image_path"];

    public static IReadOnlyList<ProfilRadeon> Lire(string json)
    {
        JToken racine;
        try { racine = JToken.Parse(json.TrimStart('\uFEFF').TrimEnd('\0', ' ', '\r', '\n')); }
        catch (JsonException) { return Array.Empty<ProfilRadeon>(); }

        var res = new Dictionary<string, ProfilRadeon>(StringComparer.OrdinalIgnoreCase);
        foreach (var o in (racine as JContainer)?.DescendantsAndSelf().OfType<JObject>() ?? Enumerable.Empty<JObject>())
        {
            var fg = Booleen(Champ(o, "framegen_enabled"));
            var sr = Booleen(Champ(o, "upscaling_enabled"));
            if (fg is null && sr is null) continue;
            string? nom = null, exe = null;
            foreach (var a in o.AncestorsAndSelf().OfType<JObject>().Take(3))
            {
                nom ??= Texte(a, ClesNom);
                exe ??= Texte(a, ClesExe, t => t.EndsWith(".exe", StringComparison.OrdinalIgnoreCase));
            }
            var cle = exe ?? nom;
            exe = exe?.Split('\\', '/').Last();
            if (cle is null) continue;
            res.TryGetValue(cle, out var deja);
            res[cle] = new(nom ?? exe!, exe, fg ?? deja?.GenerationImages, sr ?? deja?.SuperResolution);
        }
        return res.Values.OrderBy(p => p.Jeu, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    private static JToken? Champ(JObject o, string cle) => o.TryGetValue(cle, StringComparison.OrdinalIgnoreCase, out var v) ? v : null;

    private static string? Texte(JObject o, string[] cles, Func<string, bool>? valide = null)
    {
        foreach (var c in cles)
            if (Champ(o, c) is JValue { Type: JTokenType.String } v && (string?)v is { Length: > 0 } t && (valide?.Invoke(t) ?? true)) return t;
        return null;
    }

    private static bool? Booleen(JToken? t) => t?.ToString().Trim().ToLowerInvariant() switch
    {
        "true" or "1" or "on" or "enabled" => true,
        "false" or "0" or "off" or "disabled" => false,
        _ => null,
    };
}

public sealed record ContexteAffichage(bool? PleinEcranExclusif, bool? SynchroVerticale, bool? SousResolutionEcran, string Carte);

public sealed record EtatOption(string Option, bool? Activee, string Explication, bool Bloquee);

public static class ControleRadeon
{
    public static IReadOnlyList<EtatOption> Verifier(ProfilRadeon p, ContexteAffichage? c) =>
        [GenerationImages(p.GenerationImages, c), SuperResolution(p.SuperResolution, c)];

    private static EtatOption GenerationImages(bool? on, ContexteAffichage? c)
    {
        const string nom = "Génération d'images (AFMF)";
        if (on != true) return Eteinte(nom, on);
        if (c is null) return new(nom, true, "Lance ce jeu pour qu'on vérifie si l'option peut agir.", false);
        // La condition du plein écran exclusif n'est vérifiée chez AMD que pour les RX 6000.
        var rx6000 = System.Text.RegularExpressions.Regex.IsMatch(c.Carte, @"RX\s*6\d{3}", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        var manque = new List<string>();
        if (rx6000 && c.PleinEcranExclusif == false) manque.Add("passe le jeu en plein écran (pas « sans bordures »)");
        if (rx6000 && c.SynchroVerticale == true) manque.Add("désactive la synchro verticale");
        if (manque.Count > 0) return new(nom, true, $"Activée, mais elle ne peut pas agir : {string.Join(" et ", manque)}.", true);
        return rx6000 && c.PleinEcranExclusif == true && c.SynchroVerticale == false
            ? new(nom, true, "Activée, et les conditions qu'on sait vérifier sont remplies.", false)
            : new(nom, true, "Activée. On ne peut pas vérifier toutes les conditions sur ce PC.", false);
    }

    private static EtatOption SuperResolution(bool? on, ContexteAffichage? c)
    {
        const string nom = "Radeon Super Resolution";
        if (on != true) return Eteinte(nom, on);
        if (c is null) return new(nom, true, "Lance ce jeu pour qu'on vérifie si l'option peut agir.", false);
        var manque = new List<string>();
        if (c.PleinEcranExclusif == false) manque.Add("passe le jeu en plein écran");
        if (c.SousResolutionEcran == false) manque.Add("choisis dans le jeu une résolution plus basse que celle de l'écran");
        if (manque.Count > 0) return new(nom, true, $"Activée, mais elle ne peut pas agir : {string.Join(" et ", manque)}.", true);
        return new(nom, true, c.PleinEcranExclusif is null || c.SousResolutionEcran is null
            ? "Activée. On ne peut pas vérifier toutes les conditions." : "Activée, et les conditions sont remplies.", false);
    }

    private static EtatOption Eteinte(string nom, bool? on) => new(nom, on, on is null ? "On n'a pas pu lire ce réglage." : "Désactivée pour ce jeu.", false);
}
