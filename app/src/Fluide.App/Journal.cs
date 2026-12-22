namespace Fluide.App;

/// <summary>Journal d'erreurs local. Il n'est jamais envoyé.</summary>
internal static class Journal
{
    /// <summary>Peut être celui d'un autre compte : voir la relance en administrateur.</summary>
    public static string Dossier { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Fluide");
    private static readonly object Verrou = new();
    private static string? _derniere;

    public static void Ecrire(Exception e)
    {
        lock (Verrou)
        {
            var texte = e.ToString();
            if (texte == _derniere) return; // une erreur qui se répète chaque seconde ne doit pas remplir le disque
            _derniere = texte;
            try
            {
                Directory.CreateDirectory(Dossier);
                var f = Path.Combine(Dossier, "erreurs.log");
                if (File.Exists(f) && new FileInfo(f).Length > 500_000) File.Delete(f);
                File.AppendAllText(f, $"{DateTime.Now:s} {texte}\r\n\r\n");
            }
            catch (Exception x) when (x is IOException or UnauthorizedAccessException) { }
        }
    }
}
