using System.Diagnostics;
using Fluide.App.Mesure;
using Fluide.Core;
using Newtonsoft.Json;

namespace Fluide.App;

/// <summary>Vérification sans interface, pour les essais automatiques : attend un jeu, fait un vrai test de 60 s, écrit tout.</summary>
internal static class Autotest
{
    public static void Lancer(string sortie, Regles regles, Action<int> fin)
    {
        var moi = Process.GetCurrentProcess();
        var sonde = new Sonde(100, [], [], true);
        Etat? dernier = null;
        var chrono = Stopwatch.StartNew();
        double? detecte = null;
        var demande = false;
        var cpuDebut = TimeSpan.Zero;
        double debut = 0;
        var fini = 0;

        void Ecrire(object? test, string? erreur, int code)
        {
            if (Interlocked.Exchange(ref fini, 1) != 0) return;
            moi.Refresh();
            var cpu = demande ? 100 * (moi.TotalProcessorTime - cpuDebut).TotalMilliseconds / (chrono.ElapsedMilliseconds - debut) / Environment.ProcessorCount : 0;
            File.WriteAllText(sortie, JsonConvert.SerializeObject(new
            {
                erreur, detecteApresSecondes = detecte, dernier?.FpsActifs, dernier?.ErreurFps, dernier?.Affichage, dernier?.Dernier,
                fluideProcesseur = cpu, fluideRamMo = moi.WorkingSet64 / 1048576.0, test, cartes = Cartes.Lister(), pc = InfosPc.Lire(["C:\\"]),
                applis = new ApplisEnFond().Lister([]).Count,
            }, Formatting.Indented));
            // Pas depuis le fil de mesure : Dispose attend qu'il s'arrête.
            Task.Run(() => { sonde.Dispose(); fin(code); });
        }

        sonde.Nouveau += e =>
        {
            dernier = e;
            if (e.Jeu is not null) detecte ??= chrono.Elapsed.TotalSeconds;
            if (e.Jeu is not null && !demande && e.Mesures.Images.Count > 100)
            {
                demande = true;
                moi.Refresh();
                cpuDebut = moi.TotalProcessorTime;
                debut = chrono.ElapsedMilliseconds;
                sonde.LancerTest();
            }
            if (chrono.Elapsed.TotalSeconds > 120) Ecrire(null, demande ? "Le test ne s'est pas terminé." : "Aucun jeu mesuré.", 1);
        };
        sonde.TestTermine += t => Ecrire(new
        {
            t.Jeu, t.ImagesPerdues, stats = StatsImages.Calculer(t.Mesures.Images, regles), releves = t.Mesures.Releves.Count,
            moyennes = ResumeReleves.Depuis(t.Mesures.Releves), t.Mesures.SynchroVerticale, t.Mesures.FrequenceEcran, diagnostic = new Moteur(regles).Analyser(t.Mesures),
        }, null, 0);
        sonde.Demarrer();
    }
}
