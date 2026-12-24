using System.Windows.Forms;
using Fluide.App.Mesure;
using Fluide.Core;
using Microsoft.Win32;

namespace Fluide.App;

/// <summary>
/// Exécute les automatisations allumées par le joueur, et garde la liste de ce qui a été fait.
/// Le plan d'alimentation d'origine est noté dans le registre avant d'être changé :
/// si Fluide ou le PC plante, il est remis à la prochaine ouverture de session, ou au prochain lancement.
/// </summary>
internal sealed class Automatismes
{
    private readonly object _verrou = new();
    private readonly List<(DateTime Heure, string Texte)> _faits = new();

    public event Action? Change;

    public IReadOnlyList<(DateTime Heure, string Texte)> Faits { get { lock (_verrou) return _faits.ToList(); } }
    public bool PerformancesActives { get; private set; }

    private void Noter(string texte)
    {
        lock (_verrou) { _faits.Insert(0, (DateTime.Now, texte)); if (_faits.Count > 30) _faits.RemoveAt(30); }
        Change?.Invoke();
    }

    public async Task FermerApplis(IReadOnlyCollection<string> aFermer, IReadOnlyCollection<string> jeux)
    {
        if (aFermer.Count == 0) return;
        var ouvertes = await Task.Run(() => new ApplisEnFond().Lister(jeux));
        foreach (var a in ouvertes.Where(a => !a.Protegee && aFermer.Contains(a.Executable, StringComparer.OrdinalIgnoreCase)))
            // Jamais de force : une appli qui a du travail à enregistrer doit pouvoir le demander.
            Noter(await ApplisEnFond.Fermer(a, jeux, false) switch
            {
                Fermeture.Fermee => $"{a.Nom} fermée",
                Fermeture.Refusee => $"{a.Nom} est restée ouverte : elle a plus de droits que Fluide",
                _ => $"{a.Nom} est restée ouverte. Elle te pose peut-être une question, ou elle s'est mise près de l'horloge",
            });
    }

    public static bool SurBatterie => SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline;

    private const string CleFluide = @"Software\Fluide", PlanAvant = "PlanAvantLeJeu";
    private const string UneFois = @"Software\Microsoft\Windows\CurrentVersion\RunOnce", Retour = "FluideRemettre";
    public const string RemettreSeul = "--remettre";

    public void PasserEnPerformances()
    {
        string texte;
        lock (_verrou)
        {
            if (PerformancesActives || Natif.PlanActif() is not { } avant || !Alimentation.PeutPasser(avant, SurBatterie)) return;
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(CleFluide)) { k.SetValue(PlanAvant, avant.ToString()); k.Flush(); }
                // Si le PC se coupe en pleine partie, Windows remet le plan à la prochaine ouverture de session.
                using var r = Registry.CurrentUser.CreateSubKey(UneFois);
                r.SetValue(Retour, $"\"{MonChemin}\" {RemettreSeul}");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException) { Journal.Ecrire(e); return; } // sans trace, on ne change rien
            var plan = Alimentation.Performances;
            Natif.PowerSetActiveScheme(IntPtr.Zero, ref plan);
            PerformancesActives = Natif.PlanActif() == plan;
            if (!PerformancesActives) Oublier();
            texte = PerformancesActives ? "Mode performances allumé" : "Ce PC n'a pas de mode performances. Rien n'a changé";
        }
        Noter(texte);
    }

    /// <summary>Sans effet si rien n'a été changé. Appelé en fin de partie, sur batterie, à la fermeture et au lancement.</summary>
    public void Remettre()
    {
        string? texte = null;
        lock (_verrou)
        {
            try
            {
                using var k = Registry.CurrentUser.OpenSubKey(CleFluide);
                if (k?.GetValue(PlanAvant) is not { } note) return;
                if (Natif.PlanActif() is { } actuel && Alimentation.FautRemettre(actuel))
                {
                    // Note illisible : le plan « Utilisation normale » est celui de Windows par défaut.
                    var avant = Guid.TryParse(note as string, out var g) ? g : Alimentation.Normal;
                    if (Natif.PowerSetActiveScheme(IntPtr.Zero, ref avant) != 0) { Journal.Ecrire(new InvalidOperationException("Plan d'alimentation non remis")); return; }
                    texte = "Mode d'alimentation remis comme avant";
                }
                Oublier();
                PerformancesActives = false;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException) { Journal.Ecrire(e); }
        }
        if (texte is not null) Noter(texte);
    }

    private static void Oublier()
    {
        using var k = Registry.CurrentUser.OpenSubKey(CleFluide, true);
        k?.DeleteValue(PlanAvant, false);
        using var r = Registry.CurrentUser.OpenSubKey(UneFois, true);
        r?.DeleteValue(Retour, false);
    }

    private static string MonChemin => System.Reflection.Assembly.GetExecutingAssembly().Location;

    // ---------------------------------------------------------------- Ouverture avec Windows

    private const string Cle = @"Software\Microsoft\Windows\CurrentVersion\Run", Accord = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run", Valeur = "Fluide";
    public const string Discret = "--discret";

    /// <summary>L'état vit dans Windows, pas dans nos réglages : le joueur peut aussi l'éteindre dans le Gestionnaire des tâches.</summary>
    public static bool AvecWindows
    {
        get
        {
            using var k = Registry.CurrentUser.OpenSubKey(Cle);
            using var accord = Registry.CurrentUser.OpenSubKey(Accord);
            // Éteint dans le Gestionnaire des tâches : Windows garde la commande et le note ici, par un premier octet impair.
            return k?.GetValue(Valeur) is not null && !(accord?.GetValue(Valeur) is byte[] { Length: > 0 } b && b[0] % 2 == 1);
        }
        set
        {
            using var k = Registry.CurrentUser.CreateSubKey(Cle);
            using (var accord = Registry.CurrentUser.OpenSubKey(Accord, true)) accord?.DeleteValue(Valeur, false);
            if (value) k.SetValue(Valeur, $"\"{MonChemin}\" {Discret}");
            else k.DeleteValue(Valeur, false);
        }
    }

    // ---------------------------------------------------------------- Essai automatique

    /// <summary>Pour les essais sur Windows : « preparer » s'arrête sans rien remettre, comme après un plantage.</summary>
    public static async Task<int> Essai(string etape, string dossier, string appli)
    {
        Directory.CreateDirectory(dossier);
        var a = new Automatismes();
        if (etape == "preparer") { a.PasserEnPerformances(); await a.FermerApplis([appli, "explorer", "svchost"], []); }
        else a.Remettre();
        File.AppendAllLines(Path.Combine(dossier, "faits.txt"), a.Faits.Select(f => f.Texte));
        return 0;
    }
}
