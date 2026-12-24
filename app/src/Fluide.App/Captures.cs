using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Fluide.App.Mesure;
using Fluide.App.Ui;
using Fluide.Core;

namespace Fluide.App;

/// <summary>Dessine chaque écran avec des données d'exemple, pour relire l'interface sans jeu.</summary>
internal static class Captures
{
    public static void Faire(string dossier, Regles regles)
    {
        Directory.CreateDirectory(dossier);
        var donnees = Path.Combine(Path.GetTempPath(), "fluide-captures-" + Guid.NewGuid().ToString("N"));
        try
        {
            var magasin = new Magasin(donnees);
            magasin.Enregistrer(new Reglages { ObjectifFps = 100 });
            var f = new Fenetre(magasin, regles, null) { ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0 };
            f.Exemple.Visibility = Visibility.Visible;
            f.Show();
            var moteur = new Moteur(regles);
            f.MontrerGuide();
            Prendre(f, dossier, "0-guide");
            f.OngletDirect.IsChecked = true;
            Prendre(f, dossier, "1-accueil-sans-fps");

            var jeu = new Jeu(1, "jeu.exe", "Jeu d'exemple");
            f.Afficher(new() { FpsActifs = true, Dernier = Releve(61, 97) });
            Prendre(f, dossier, "2-accueil-sans-jeu");
            var m = Partie(84, 38, Releve(61, 97), 1);
            f.Afficher(new() { FpsActifs = true, Jeu = jeu, AuPremierPlan = true, Dernier = Releve(61, 97), Mesures = m });
            Prendre(f, dossier, "3-en-direct");
            f.Afficher(new() { FpsActifs = true, Jeu = jeu, AuPremierPlan = true, Dernier = Releve(61, 97), Mesures = m, Test = PhaseTest.EnCours, SecondesTest = 23 });
            Prendre(f, dossier, "4-test-en-cours");

            TestEnregistre Test(Mesures x, int jour) => new()
            {
                Jeu = jeu.Nom, Executable = jeu.Executable, ObjectifFps = 100, DateUtc = new DateTime(2026, 12, jour, 19, 30, 0, DateTimeKind.Utc), Stats = StatsImages.Calculer(x.Images, regles),
                Moyennes = ResumeReleves.Depuis(x.Releves), Diagnostic = moteur.Analyser(x), Images = x.Images.Select(v => (float)v).ToList(),
            };
            var avant = Test(m, 20);
            var apres = Test(Partie(112, 4, Releve(78, 71), 2), 21);
            magasin.Enregistrer(avant);
            f.MontrerResultat(avant);
            Prendre(f, dossier, "5-resultat");
            magasin.Enregistrer(apres);
            f.MontrerResultat(apres);
            Prendre(f, dossier, "6-resultat-apres");
            f.OngletTests.IsChecked = true;
            Prendre(f, dossier, "7-mes-tests");
            f.Cocher(avant);
            f.Cocher(apres);
            Prendre(f, dossier, "8-comparaison");

            f.OngletApplis.IsChecked = true;
            f.MontrerApplis([new("Appli de diffusion", "a", 9.2, 912, false, []), new("Navigateur", "b", 3.1, 2310, false, []), new("Messagerie", "c", .2, 340, false, [])]);
            Prendre(f, dossier, "9-applis");
            f.OngletAuto.IsChecked = true;
            f.AutoTest.IsChecked = f.AutoSante.IsChecked = true;
            Prendre(f, dossier, "11-auto");
            f.OngletPc.IsChecked = true;
            f.MontrerPc(new([new("Processeur", "Processeur d'exemple, 6 cœurs", Niveau.Info), new("Barrettes de RAM", "2 barrettes, 16 Go au total", Niveau.Bon),
                new("Vitesse de la RAM", "2133 MT/s (prévue pour 3200)", Niveau.ACorriger, "Ta RAM tourne moins vite que prévu. Cherche le réglage XMP, DOCP ou EXPO dans le BIOS."),
                new("Écran principal", "1920 × 1080, 144 Hz", Niveau.Bon), new("Disque C:", "212 Go libres", Niveau.Bon)], true, [new("Jeu d'exemple", "jeu.exe", true, false)]));
            Prendre(f, dossier, "10-mon-pc");
            // La plus petite fenêtre permise : rien ne doit être coupé.
            (f.Width, f.Height) = (f.MinWidth, f.MinHeight);
            f.OngletAuto.IsChecked = true;
            Prendre(f, dossier, "12-petite-auto");
            f.OngletDirect.IsChecked = true;
            f.Afficher(new() { FpsActifs = true, Jeu = jeu, AuPremierPlan = true, Dernier = Releve(61, 97), Mesures = m });
            Prendre(f, dossier, "13-petite-direct");
            f.Close();
        }
        finally { Directory.Delete(donnees, true); }
    }

    private static Releve Releve(double carte, double coeur) => new()
    {
        Carte = carte, CoeurMax = coeur, ProcesseurTotal = 48, RamUtiliseeGo = 11, RamTotaleGo = 16, VramUtiliseeGo = 6, VramTotaleGo = 10, Box = new(2), Internet = new(24),
    };

    private static Mesures Partie(double fps, int saccades, Releve r, int graine)
    {
        var alea = new Random(graine);
        var n = (int)(fps * 60);
        var images = Enumerable.Range(0, n).Select(_ => 1000 / fps * (.85 + .3 * alea.NextDouble())).ToList();
        for (var i = 0; i < saccades; i++) images[alea.Next(n)] = 45 + 40 * alea.NextDouble();
        return new() { Images = images, Releves = Enumerable.Repeat(r, 60).ToList(), ObjectifFps = 100, FrequenceEcran = 144, Applis = [new("Appli de diffusion", 9, 900)] };
    }

    private static void Prendre(Fenetre f, string dossier, string nom)
    {
        // Laisse WPF finir la mise en page avant la photo.
        f.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        f.UpdateLayout();
        var c = (FrameworkElement)f.Content;
        const double zoom = 1.5;
        var img = new RenderTargetBitmap((int)(c.ActualWidth * zoom), (int)(c.ActualHeight * zoom), 96 * zoom, 96 * zoom, PixelFormats.Pbgra32);
        var fond = new DrawingVisual();
        using (var d = fond.RenderOpen()) d.DrawRectangle(f.Background, null, new Rect(0, 0, c.ActualWidth, c.ActualHeight));
        img.Render(fond);
        img.Render(c);
        var e = new PngBitmapEncoder();
        e.Frames.Add(BitmapFrame.Create(img));
        using var s = File.Create(Path.Combine(dossier, nom + ".png"));
        e.Save(s);
    }
}
