using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Fluide.Core;

/// <summary>Une version publiée sur GitHub, avec l'empreinte attendue de son installateur.</summary>
public sealed record VersionPubliee(Version Version, string Lien, string Sha256, long Taille);

public static class MiseAJour
{
    public const string Depot = "aymaneprojects/fluide";
    public const string Adresse = "https://api.github.com/repos/" + Depot + "/releases/latest";
    private const string Telechargements = "https://github.com/" + Depot + "/releases/download/";
    public const long TailleMax = 100L * 1024 * 1024;

    /// <summary>
    /// Lit la réponse de GitHub. Nul si la réponse n'est pas exactement ce qu'on attend :
    /// un installateur Fluide, venu de notre dépôt, avec son empreinte SHA-256.
    /// </summary>
    public static VersionPubliee? Lire(string json)
    {
        try
        {
            var r = JObject.Parse(json);
            if (r.Value<bool?>("draft") == true || r.Value<bool?>("prerelease") == true) return null;
            if (!Regex.IsMatch(r.Value<string>("tag_name") ?? "", @"\Av[0-9]{1,5}\.[0-9]{1,5}\.[0-9]{1,5}\z")) return null;
            var v = Version.Parse(r.Value<string>("tag_name")!.Substring(1));
            var nom = $"Fluide-Installation-{v}.exe";
            if (r["assets"] is not JArray fichiers || fichiers.OfType<JObject>().FirstOrDefault(a => a.Value<string>("name") == nom) is not { } f) return null;
            var lien = f.Value<string>("browser_download_url") ?? "";
            var empreinte = f.Value<string>("digest") ?? "";
            var taille = f.Value<long?>("size") ?? 0;
            if (lien != $"{Telechargements}{r.Value<string>("tag_name")}/{nom}" || taille is <= 0 or > TailleMax) return null;
            if (!empreinte.StartsWith("sha256:", StringComparison.Ordinal) || empreinte.Length != 71 || !empreinte.Skip(7).All(Uri.IsHexDigit)) return null;
            return new(v, lien, empreinte.Substring(7).ToLowerInvariant(), taille);
        }
        catch (Exception e) when (e is JsonException or FormatException or InvalidCastException or OverflowException) { return null; }
    }

    public static bool PlusRecente(VersionPubliee p, Version actuelle) => p.Version > new Version(actuelle.Major, actuelle.Minor, Math.Max(0, actuelle.Build));
}
