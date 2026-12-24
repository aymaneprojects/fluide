using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Fluide.App.Mesure;
using Fluide.Core;

namespace Fluide.App.Ui;

public partial class Fenetre : Window
{
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");
    private static readonly int[] Objectifs = [30, 60, 75, 100, 120, 144, 165, 240];

    private readonly Sonde? _sonde;
    private readonly Automatismes? _auto;
    private readonly Automate _automate = new();
    private readonly DispatcherTimer _tourSante = new() { Interval = TimeSpan.FromHours(6) }, _tourMaj = new() { Interval = TimeSpan.FromHours(1) };
    private bool _surBatterie;
    private volatile bool _testAuto;
    private readonly Magasin _magasin;
    private readonly Regles _regles;
    private readonly Moteur _moteur;
    private readonly ApplisEnFond _applis = new();
    private readonly DispatcherTimer _tourApplis = new() { Interval = TimeSpan.FromSeconds(2) };
    private Reglages _reglages;
    private Etat _etat = new();
    private bool _pret, _occupe, _majJeu;
    private string? _raccourci;
    private BilanPc? _bilan;
    private TaskCompletionSource<bool>? _reponse;
    private readonly HashSet<string> _coches = new();

    internal Fenetre(Magasin magasin, Regles regles, Sonde? sonde, Automatismes? auto = null)
    {
        _magasin = magasin;
        _regles = regles;
        _moteur = new(regles);
        _reglages = magasin.Reglages();
        _sonde = sonde;
        _auto = auto;
        InitializeComponent();

        foreach (var o in Objectifs.Union([_reglages.ObjectifFps]).OrderBy(x => x)) ChoixObjectif.Items.Add($"{o} FPS");
        ChoixObjectif.SelectedItem = $"{_reglages.ObjectifFps} FPS";
        CaseFps.IsChecked = _reglages.MesurerFpsAuDemarrage;
        APropos.Text = $"Fluide {typeof(Fenetre).Assembly.GetName().Version!.ToString(3)}. Tes tests restent sur ce PC. Pendant que tu joues, un ping part vers 1.1.1.1 et ta box. Si tu cherches une mise à jour, Fluide interroge GitHub. Rien sur toi n'est envoyé. "
            + "Fluide n'est ni affilié à AMD, NVIDIA, Intel ou aux éditeurs de jeux, ni approuvé par eux.";
        _tourApplis.Tick += async (_, _) => await ChargerApplis();
        _tourSante.Tick += async (_, _) => await VerifierSante();
        // Internet n'est pas toujours prêt à l'ouverture, et un PC mis en veille ne rouvre jamais Fluide.
        _tourMaj.Tick += async (_, _) => await ChercherSiBesoin();
        _pret = true;
        Afficher(_etat);
        MontrerAuto();

        if (_sonde is not null)
        {
            _sonde.Nouveau += e => Poster(() => { Afficher(e); Automatiser(e); });
            _sonde.TestCommence += () => { if (!_testAuto) Son.Debut(); };
            _sonde.TestTermine += t => { var seul = _testAuto; if (!seul) Son.Fin(); Poster(() => FinDuTest(t, seul)); };
            if (_auto is not null) _auto.Change += () => Poster(MontrerAuto);
            Loaded += async (_, _) => await AuDemarrage();
        }
        SourceInitialized += (_, _) => PreparerFenetre();
        Closed += (_, _) => { Natif.UnregisterHotKey(new WindowInteropHelper(this).Handle, 1); _tourApplis.Stop(); _tourSante.Stop(); _tourMaj.Stop(); };
    }

    private void Poster(Action a) => Dispatcher.BeginInvoke(DispatcherPriority.Normal, a);

    private void PreparerFenetre()
    {
        var h = new WindowInteropHelper(this).Handle;
        var sombre = 1;
        Natif.DwmSetWindowAttribute(h, 20, ref sombre, 4);
        // Raccourci enregistré auprès de Windows, sans écouter le clavier. 0x4000 : ne pas répéter.
        foreach (var (mod, touche, nom) in new[] { (3u, 0x54u, "Ctrl + Alt + T"), (3u, 0x78u, "Ctrl + Alt + F9") })
            if (Natif.RegisterHotKey(h, 1, mod | 0x4000, touche)) { _raccourci = nom; break; }
        HwndSource.FromHwnd(h)!.AddHook((IntPtr _, int msg, IntPtr w, IntPtr _, ref bool traite) =>
        {
            if (msg == 0x0312 && w == (IntPtr)1) { traite = true; Raccourci(); }
            return IntPtr.Zero;
        });
        Afficher(_etat);
        if (_sonde is not null && !_reglages.GuideVu) MontrerGuide();
    }

    private void Raccourci()
    {
        if (_etat.Test == PhaseTest.Aucun && _etat.Jeu is not null && _etat.FpsActifs) TestManuel();
        else if (_etat.Test == PhaseTest.Aucun) Son.Refus();
    }

    // ---------------------------------------------------------------- En direct

    internal void Afficher(Etat e)
    {
        _etat = e;
        MajJeu(e.Jeu);
        var s = StatsImages.Calculer(e.Mesures.Images, _regles);
        var r = e.Mesures.Releves.Count > 0 ? ResumeReleves.Depuis(e.Mesures.Releves.Skip(Math.Max(0, e.Mesures.Releves.Count - 5)).ToList()) : null;
        var d = e.Dernier;
        var enTest = e.Test != PhaseTest.Aucun;

        var net = StatsReseau.Calculer(e.Mesures.Releves.Select(x => x.Internet));
        var verdict = e.Jeu is null || !e.FpsActifs || s.Nombre == 0 ? null : _moteur.Analyser(e.Mesures, 10).Principal;
        bool Ici(params Cause[] c) => verdict is { } v && c.Contains(v.Cause);

        VFps.Montrer(s.Nombre > 0 ? N(s.FpsMoyen) : "–", s.Nombre > 0 ? 100 * s.FpsMoyen / e.Mesures.ObjectifFps : null, Ici(Cause.FpsLimites));
        VBas.Montrer(s.Nombre >= 100 ? N(s.UnPourcentBas) : "–", s.Nombre >= 100 ? 100 * s.UnPourcentBas / e.Mesures.ObjectifFps : null);
        double? carte = r?.Carte ?? d?.Carte, coeur = r?.CoeurMax ?? d?.CoeurMax, vram = r?.VramPourcent ?? d?.VramPourcent;
        VCarte.Montrer(Pc(carte), carte, Ici(Cause.CarteGraphique));
        VVram.Montrer(Pc(vram), vram, Ici(Cause.MemoireVideo));
        VCpu.Montrer(Pc(coeur), coeur, Ici(Cause.Processeur));
        VCpu.ToolTip = (r?.ProcesseurTotal ?? d?.ProcesseurTotal) is { } t ? $"Le cœur le plus chargé. Processeur au total : {N(t)} %." : null;
        VRam.Montrer(d?.RamUtiliseeGo is { } u ? u.ToString("0.0", Fr) : "–", d?.RamPourcent, Ici(Cause.Ram));
        VRam.Libelle = d?.RamTotaleGo is { } tot ? $"/ {N(tot)} Go RAM" : "RAM";
        VPing.Montrer(net is null ? "–" : $"{N(net.MedianeMs)} ms", null, Ici(Cause.Reseau));
        VPing.Libelle = net is null || net.PertesPourcent <= 0 ? "ping" : $"{net.PertesPourcent.ToString(net.PertesPourcent < 10 ? "0.#" : "0", Fr)} % perdus";

        BandeDirect.Montrer(e.Mesures.Images, _regles);
        LegendeDirect.Text = s.Nombre == 0 ? "Chaque barre est une image du jeu. Une barre qui dépasse, c'est une saccade."
            : $"{Saccades(s)} sur les {N(s.DureeSecondes)} dernières secondes de jeu.";

        var (titre, resume) = Phrase(e, s, verdict);
        (TitreDirect.Text, ResumeDirect.Text) = (Titre(titre), resume);
        if (PageDirect.Visibility == Visibility.Visible) Eclairer(enTest ? null : verdict?.Cause);
        BoutonAnnuler.Visibility = enTest ? Visibility.Visible : Visibility.Collapsed;
        BoutonTest.Content = !e.FpsActifs ? "ACTIVER LES FPS" : enTest ? $"ENCORE {Math.Max(0, Math.Ceiling(Sonde.DureeTest - e.SecondesTest)):0} S" : "TESTER 60 SECONDES";
        BoutonTest.IsEnabled = !enTest && (!e.FpsActifs || e.Jeu is not null);
        AideTest.Text = !e.FpsActifs ? "Windows va te demander ton accord. Fluide lit les images que Windows compte déjà, sans toucher au jeu."
            : enTest ? _testAuto ? "Test automatique, sans son. Tu peux l'annuler." : "Un son te prévient à la fin."
            : e.Jeu is { AntiTriche: true } ? "Ce jeu a un anti-triche. Fluide ne touche pas au jeu, mais aucun éditeur ne l'a encore validé : essaie d'abord avec un compte secondaire."
            : e.Jeu is null ? "" : _raccourci is null ? "" : $"En jeu, tu peux aussi appuyer sur {_raccourci}.";
    }

    private (string, string) Phrase(Etat e, StatsImages s, Verdict? v)
    {
        if (e.Test == PhaseTest.AttendLeJeu) return ("Retourne dans ton jeu.", "Le test avance seulement quand le jeu est devant.");
        if (e.Test == PhaseTest.EnCours) return ("Joue normalement.", $"On mesure depuis {N(e.SecondesTest)} secondes.");
        if (e.Jeu is null) return ("Lance ton jeu, on s'occupe du reste.", "Si Fluide ne le reconnaît pas, choisis-le dans la liste au-dessus.");
        if (!e.FpsActifs) return ("Il manque la mesure des FPS.", e.ErreurFps ?? "Active-la pour savoir ce qui coince.");
        if (s.Nombre == 0) return ("On attend les premières images.", e.AuPremierPlan ? "Si rien n'arrive, ce jeu utilise peut-être un mode qu'on ne sait pas mesurer." : "Retourne dans ton jeu quelques secondes.");
        if (v is null || v.Cause == Cause.DonneesInsuffisantes) return ("On regarde…", "Joue encore quelques secondes.");
        return (v.Titre, v.Resume + (v.Cause == Cause.ToutVaBien ? "" : " Fais un test pour en être plus sûr."));
    }

    private void ActionPrincipale(object o, RoutedEventArgs a)
    {
        if (_etat.FpsActifs) { TestManuel(); return; }
        if (!((App)Application.Current).RelancerEnAdministrateur())
            Informer("La mesure des FPS reste éteinte", "Windows n'a pas eu ton accord. Tu peux quand même voir la carte, le processeur, la RAM et le ping.");
    }

    private void AnnulerTest(object o, RoutedEventArgs a) => _sonde?.AnnulerTest();
    private void RefaireTest(object o, RoutedEventArgs a) { OngletDirect.IsChecked = true; Montrer(PageDirect); if (_etat is { FpsActifs: true, Jeu: not null }) TestManuel(); }
    private void TestManuel() { _testAuto = false; _sonde?.LancerTest(); }

    private sealed record LigneJeu(int Pid, string Executable, string Nom) { public override string ToString() => Nom; }

    private void MajJeu(Jeu? j)
    {
        if (ChoixJeu.IsDropDownOpen) return;
        var ligne = j is null ? new LigneJeu(0, "", "Aucun jeu détecté") : new(j.Pid, j.Executable, j.Nom);
        if (ligne.Equals(ChoixJeu.SelectedItem)) return;
        _majJeu = true;
        ChoixJeu.Items.Clear();
        ChoixJeu.Items.Add(ligne);
        ChoixJeu.SelectedIndex = 0;
        _majJeu = false;
    }

    private void OuvrirChoixJeu(object? o, EventArgs a)
    {
        _majJeu = true;
        var actuel = ChoixJeu.SelectedItem as LigneJeu;
        ChoixJeu.Items.Clear();
        if (actuel is not null) ChoixJeu.Items.Add(actuel);
        if (actuel is { Pid: > 0 }) ChoixJeu.Items.Add(new LigneJeu(-1, actuel.Executable, $"{actuel.Nom} n'est pas un jeu"));
        if (actuel is { Pid: > 0 } && _etat.Jeu is { Sur: false }) ChoixJeu.Items.Add(new LigneJeu(-2, actuel.Executable, $"{actuel.Nom} est bien un jeu"));
        foreach (var p in Process.GetProcesses())
            using (p)
            {
                if (p.Id == actuel?.Pid || p.MainWindowHandle == IntPtr.Zero || Processus.NestPasUnJeu(p.ProcessName) || Natif.Chemin(p.Id) is not { } c) continue;
                ChoixJeu.Items.Add(new LigneJeu(p.Id, Path.GetFileName(c), Sonde.NomDuJeu(c)));
            }
        ChoixJeu.SelectedItem = actuel;
        _majJeu = false;
    }

    /// <summary>Liste fermée : il ne reste que le jeu choisi, sinon un coup de molette pourrait l'exclure.</summary>
    private void FermerChoixJeu(object? o, EventArgs a)
    {
        _majJeu = true;
        for (var i = ChoixJeu.Items.Count - 1; i >= 0; i--)
            if (!Equals(ChoixJeu.Items[i], ChoixJeu.SelectedItem)) ChoixJeu.Items.RemoveAt(i);
        _majJeu = false;
    }

    private void JeuChoisi(object o, SelectionChangedEventArgs a)
    {
        if (_majJeu || !_pret || ChoixJeu.SelectedItem is not LigneJeu { Pid: not 0 } l) return;
        var sans = StringComparer.OrdinalIgnoreCase;
        List<string> avec(IReadOnlyList<string> x) => x.Union([l.Executable], sans).ToList();
        List<string> moins(IReadOnlyList<string> x) => x.Except([l.Executable], sans).ToList();
        if (l.Pid == -1)
        {
            _sonde?.Exclure(l.Executable);
            Regler(_reglages with { Jeux = moins(_reglages.Jeux), PasDesJeux = avec(_reglages.PasDesJeux) });
            return;
        }
        _sonde?.Choisir(l.Pid > 0 ? l.Pid : _etat.Jeu?.Pid ?? 0, l.Executable);
        Regler(_reglages with { Jeux = avec(_reglages.Jeux), PasDesJeux = moins(_reglages.PasDesJeux) });
    }

    private void ObjectifChoisi(object o, SelectionChangedEventArgs a)
    {
        if (!_pret || ChoixObjectif.SelectedItem is not string s) return;
        var v = int.Parse(s.Split(' ')[0], CultureInfo.InvariantCulture);
        Regler(_reglages with { ObjectifFps = v });
        if (_sonde is not null) _sonde.Objectif = v;
    }

    private void Regler(Reglages r)
    {
        _reglages = r;
        try { _magasin.Enregistrer(r); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Journal.Ecrire(e); }
    }

    /// <summary>Le halo suit le verdict : ambre seulement si quelque chose coince.</summary>
    private void Eclairer(Cause? c) => Halo.Allumer((Brush)FindResource(c is null or Cause.ToutVaBien or Cause.DonneesInsuffisantes ? "Lagon" : "Ambre"));

    internal void MontrerGuide()
    {
        if (_raccourci is not null) GuideTest.Text = $"Clique sur le bouton, ou appuie sur {_raccourci} en jeu. Un son au début, un son à la fin.";
        OngletDirect.IsChecked = OngletTests.IsChecked = OngletApplis.IsChecked = OngletAuto.IsChecked = OngletPc.IsChecked = false;
        Montrer(PageGuide);
    }

    private void RevoirGuide(object o, RoutedEventArgs a) => MontrerGuide();

    private void FermerGuide(object o, RoutedEventArgs a)
    {
        Regler(_reglages with { GuideVu = true });
        OngletDirect.IsChecked = true;
    }

    // ---------------------------------------------------------------- Résultat

    private void FinDuTest(TestFini t, bool automatique)
    {
        var d = _moteur.Analyser(t.Mesures);
        // Un test que le joueur n'a pas demandé ne le dérange pas pour ne rien dire.
        if (automatique && d.Principal.Cause == Cause.DonneesInsuffisantes) return;
        var test = new TestEnregistre
        {
            Jeu = t.Jeu.Nom, Executable = t.Jeu.Executable, ObjectifFps = t.Mesures.ObjectifFps, Stats = StatsImages.Calculer(t.Mesures.Images, _regles),
            Moyennes = ResumeReleves.Depuis(t.Mesures.Releves), Diagnostic = d, Images = t.Mesures.Images.Select(x => (float)Math.Round(x, 2)).ToList(),
        };
        var alerte = t.JeuQuitte ? "Le jeu s'est fermé pendant le test." : t.ImagesPerdues ? "Windows a sauté des images pendant la mesure. Refais le test avant de t'y fier." : null;
        if (d.Principal.Cause != Cause.DonneesInsuffisantes)
            try { _magasin.Enregistrer(test); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Journal.Ecrire(e); alerte = "Ce test n'a pas pu être enregistré sur ton disque."; }
        MontrerResultat(test, alerte);
    }

    internal void MontrerResultat(TestEnregistre t, string? alerte = null)
    {
        var d = t.Diagnostic ?? new(new() { Titre = "Ce test n'a pas de verdict." }, []);
        var v = d.Principal;
        EnteteResultat.Text = $"{t.Jeu}, {Date(t)}, objectif {t.ObjectifFps} FPS";
        TitreResultat.Text = Titre(v.Titre);
        ResumeResultat.Text = v.Resume;
        ConfianceResultat.Text = "Confiance : " + v.Confiance switch { Confiance.Elevee => "élevée", Confiance.Moyenne => "moyenne", _ => "faible" };
        AlerteResultat.Text = alerte ?? "";
        AlerteResultat.Visibility = Voir(alerte is not null);
        BandeResultat.Montrer(t.Images.Select(x => (double)x).ToList(), _regles);
        LegendeResultat.Text = t.Stats.Nombre == 0 ? "Aucune image mesurée." : $"{Chiffres(t)}. Pire image : {N(t.Stats.PireMs)} ms. Si le jeu fabrique des images en plus (DLSS, FSR), elles sont comptées.";
        Preuves.ItemsSource = v.Preuves;
        Actions.ItemsSource = v.Actions;
        BlocActions.Visibility = Voir(v.Actions.Count > 0);
        Autres.ItemsSource = d.Autres;
        BlocAutres.Visibility = Voir(d.Autres.Count > 0);
        var avant = v.Cause == Cause.DonneesInsuffisantes ? null : _magasin.Tests().FirstOrDefault(x => x.Id != t.Id && x.DateUtc < t.DateUtc && x.Executable.Equals(t.Executable, StringComparison.OrdinalIgnoreCase));
        BlocAvant.Visibility = Voir(avant is not null);
        if (avant is not null)
        {
            var c = Comparaison.Entre(avant, t);
            TitreAvant.Text = Titre(c.Titre);
            DetailAvant.Text = $"Comparé à ton test du {Date(avant)}. {c.Detail}";
        }
        PageResultat.ScrollToTop();
        OngletDirect.IsChecked = OngletTests.IsChecked = OngletApplis.IsChecked = OngletAuto.IsChecked = OngletPc.IsChecked = false;
        Montrer(PageResultat);
        Eclairer(v.Cause);
    }

    // ---------------------------------------------------------------- Mes tests

    private sealed record LigneTest(TestEnregistre Test, bool Choisi)
    {
        public string Date => "  " + Fenetre.Date(Test);
        public string Verdict => Test.Diagnostic?.Principal.Titre ?? "";
        public string Chiffres => Fenetre.Chiffres(Test);
    }

    private void ChargerTests()
    {
        var l = _magasin.Tests();
        _coches.IntersectWith(l.Select(t => t.Id));
        ListeTests.ItemsSource = l.Select(t => new LigneTest(t, _coches.Contains(t.Id))).ToList();
        AideTests.Text = l.Count == 0 ? "Aucun test pour l'instant. Lance un jeu, puis clique sur « Tester 60 secondes »." : "Coche deux tests du même jeu pour les comparer. Joue la même scène à chaque fois, sinon la différence peut venir de là.";
        var paire = l.Where(t => _coches.Contains(t.Id)).OrderBy(t => t.DateUtc).ToList();
        BlocComparaison.Visibility = Voir(paire.Count == 2);
        if (paire.Count != 2) return;
        var (a, b) = (paire[0], paire[1]);
        var c = Comparaison.Entre(a, b);
        TitreComparaison.Text = Titre(c.Titre);
        DetailComparaison.Text = c.Detail;
        (LibelleAvant.Text, LibelleApres.Text) = ($"Avant, {Date(a)}", $"Après, {Date(b)}");
        (ChiffresAvant.Text, ChiffresApres.Text) = (Chiffres(a), Chiffres(b));
        BandeAvant.Montrer(a.Images.Select(x => (double)x).ToList(), _regles);
        BandeApres.Montrer(b.Images.Select(x => (double)x).ToList(), _regles);
    }

    private void CocherTest(object o, RoutedEventArgs a)
    {
        var t = ((LigneTest)((FrameworkElement)o).Tag).Test;
        Cocher(t);
    }

    internal void Cocher(TestEnregistre t)
    {
        if (!_coches.Remove(t.Id))
        {
            // On ne compare que deux tests du même jeu : les autres coches sautent.
            var meme = _magasin.Tests().Where(x => _coches.Contains(x.Id) && x.Executable.Equals(t.Executable, StringComparison.OrdinalIgnoreCase)).Select(x => x.Id).Take(1).ToList();
            _coches.Clear();
            _coches.UnionWith(meme);
            _coches.Add(t.Id);
        }
        ChargerTests();
    }

    private void VoirTest(object o, RoutedEventArgs a) => MontrerResultat(((LigneTest)((FrameworkElement)o).Tag).Test);
    private void VoirTests(object o, RoutedEventArgs a) => OngletTests.IsChecked = true;

    private async void SupprimerTest(object o, RoutedEventArgs a)
    {
        var t = ((LigneTest)((FrameworkElement)o).Tag).Test;
        if (!await Demander("Supprimer ce test ?", $"{t.Jeu}, {Date(t)}. Tu ne pourras pas le récupérer.", "Supprimer")) return;
        try { _magasin.Supprimer(t); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Journal.Ecrire(e); Informer("Le test est toujours là", "Windows a refusé de supprimer le fichier."); }
        ChargerTests();
    }

    // ---------------------------------------------------------------- Applis en fond

    private sealed record LigneAppli(Appli Appli, bool Auto)
    {
        public string NomAuto => $"Fermer {Appli.Nom} à chaque partie";
        public string Nom => Appli.Nom;
        public string CpuTexte => Appli.Processeur < .5 ? "moins de 1 %" : $"{N(Appli.Processeur)} %";
        public string RamTexte => Appli.RamMo >= 1024 ? $"{(Appli.RamMo / 1024).ToString("0.0", Fr)} Go" : $"{N(Appli.RamMo)} Mo";
        public string Bouton => "Fermer " + Appli.Nom;
    }

    private HashSet<string> JeuxProteges() => new(_reglages.Jeux.Concat(_etat.Jeu is { } j ? [j.Executable] : []), StringComparer.OrdinalIgnoreCase);

    private async Task ChargerApplis()
    {
        if (_occupe) return;
        _occupe = true;
        try
        {
            var jeux = JeuxProteges();
            MontrerApplis(await Task.Run(() => _applis.Lister(jeux)));
        }
        finally { _occupe = false; }
    }

    internal void MontrerApplis(IEnumerable<Appli> l) => ListeApplis.ItemsSource = l.Where(a => !a.Protegee && (a.RamMo >= 20 || a.Processeur >= .5)).Select(a => new LigneAppli(a, _reglages.AFermer.Contains(a.Executable, StringComparer.OrdinalIgnoreCase))).ToList();

    private async void FermerAppli(object o, RoutedEventArgs e)
    {
        var a = (Appli)((FrameworkElement)o).Tag;
        if (!await Demander($"Fermer {a.Nom} ?", "Enregistre ton travail dans cette appli avant.", "Fermer")) return;
        var r = await ApplisEnFond.Fermer(a, JeuxProteges(), false);
        if (r == Fermeture.EncoreOuverte && await Demander($"{a.Nom} tourne encore", "Elle est peut-être restée près de l'horloge, ou elle te pose une question. On peut la couper de force, mais ce qui n'est pas enregistré sera perdu.", "Couper de force"))
            r = await ApplisEnFond.Fermer(a, JeuxProteges(), true);
        if (r == Fermeture.Refusee) Informer($"Windows refuse de fermer {a.Nom}", "Elle a plus de droits que Fluide. Ferme-la toi-même, depuis sa fenêtre ou près de l'horloge.");
        await ChargerApplis();
    }

    private void AppliAuto(object o, RoutedEventArgs e)
    {
        var a = (Appli)((FrameworkElement)o).Tag;
        var sans = _reglages.AFermer.Where(x => !x.Equals(a.Executable, StringComparison.OrdinalIgnoreCase)).ToList();
        Regler(_reglages with { AFermer = ((CheckBox)o).IsChecked == true ? [.. sans, a.Executable] : sans });
        _automate.RefermerApplis();
    }

    // ---------------------------------------------------------------- Automatisations

    private sealed record LigneFait(string Heure, string Texte);

    internal void MontrerAuto()
    {
        AutoPerf.IsChecked = _reglages.ModePerformances;
        AutoTest.IsChecked = _reglages.TestAuto;
        AutoSante.IsChecked = _reglages.SurveillerSante;
        AutoMaj.IsChecked = _reglages.ChercherMaj;
        AutoWindows.IsChecked = _auto is not null && Automatismes.AvecWindows;
        // Droits donnés par un autre compte : on réglerait l'ouverture de ce compte-là, pas celle du joueur.
        // Pareil pour le mode performances : après un plantage, il serait remis chez l'autre compte.
        AutoWindows.IsEnabled = AutoPerf.IsEnabled = Journal.CompteDuJoueur;
        AideAutreCompte.Visibility = Voir(!Journal.CompteDuJoueur);
        var l = _reglages.AFermer;
        ListeAFermer.Text = l.Count == 0 ? "Aucune appli choisie." : string.Join(", ", l);
        BoutonVider.Visibility = Voir(l.Count > 0);
        EtatAuto.Text = _auto?.PerformancesActives == true ? "Mode performances allumé" : "";
        var faits = _auto?.Faits.Select(f => new LigneFait(f.Heure.ToString("HH:mm", Fr), f.Texte)).ToList() ?? [];
        ListeFaits.ItemsSource = faits.Count > 0 ? faits : [new("", "Rien depuis l'ouverture de Fluide.")];
    }

    private void ReglerAuto(object o, RoutedEventArgs a)
    {
        if (o == AutoWindows)
            try { Automatismes.AvecWindows = AutoWindows.IsChecked == true; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException) { Journal.Ecrire(e); Informer("Rien n'a changé", "Windows a refusé ce réglage."); }
        else
        {
            Regler(_reglages with { ModePerformances = AutoPerf.IsChecked == true, TestAuto = AutoTest.IsChecked == true, SurveillerSante = AutoSante.IsChecked == true, ChercherMaj = AutoMaj.IsChecked == true });
            if (o == AutoPerf) { if (_reglages.ModePerformances) _automate.RedemanderPerformances(); else _auto?.Remettre(); }
            if (o == AutoSante) _ = VerifierSante();
        }
        MontrerAuto();
    }

    private void ChoisirApplis(object o, RoutedEventArgs a) => OngletApplis.IsChecked = true;
    private void ViderApplis(object o, RoutedEventArgs a) { Regler(_reglages with { AFermer = [] }); MontrerAuto(); }

    private async void Automatiser(Etat e)
    {
        if (_auto is null) return;
        var batterie = Automatismes.SurBatterie;
        if (_auto.PerformancesActives && batterie) _auto.Remettre();
        if (_surBatterie && !batterie) _automate.RedemanderPerformances(); // rebranché en pleine partie
        _surBatterie = batterie;
        foreach (var ordre in _automate.Tour(e.Jeu is { Sur: true } j ? j.Pid : 0, e.AuPremierPlan, e.FpsActifs, e.Test != PhaseTest.Aucun, _reglages.TestAuto, Horloge.Ms))
            if (ordre == Ordre.Remettre) _auto.Remettre();
            else if (ordre == Ordre.Tester) { _testAuto = true; _sonde?.LancerTest(); }
            else if (ordre == Ordre.FermerApplis) await _auto.FermerApplis(_reglages.AFermer, JeuxProteges());
            else if (_reglages.ModePerformances && Journal.CompteDuJoueur) _auto.PasserEnPerformances();
    }

    private async Task AuDemarrage()
    {
        if (_reglages.SurveillerSante) _ = VerifierSante();
        _tourMaj.Start();
        await ChercherSiBesoin();
    }

    private async Task ChercherSiBesoin()
    {
        if (!_reglages.ChercherMaj || _etat.Jeu is not null || !BoutonMaj.IsEnabled || Voile.Visibility == Visibility.Visible) return;
        if (Math.Abs((DateTime.UtcNow - _reglages.DerniereRechercheUtc).TotalHours) >= 24) await Chercher(false);
    }

    private async Task VerifierSante()
    {
        _tourSante.Stop();
        if (!_reglages.SurveillerSante) return;
        _tourSante.Start();
        if (_etat.Jeu is null) await ChargerPc();
    }

    private async void ChercherMaj(object o, RoutedEventArgs a) => await Chercher(true);

    private async Task Chercher(bool demande)
    {
        BoutonMaj.IsEnabled = false;
        try
        {
            EtatMaj.Text = "On demande à GitHub…";
            var v = await Telechargement.Chercher();
            Regler(_reglages with { DerniereRechercheUtc = DateTime.UtcNow });
            var moi = typeof(Fenetre).Assembly.GetName().Version!;
            if (v is null) { EtatMaj.Text = "Aucune version publiée pour l'instant."; return; }
            if (!MiseAJour.PlusRecente(v, moi)) { EtatMaj.Text = $"Tu as la dernière version, {moi.ToString(3)}."; return; }
            EtatMaj.Text = $"La version {v.Version} est disponible.";
            if (!demande && (_etat.Jeu is not null || Voile.Visibility == Visibility.Visible)) return; // pas de question en pleine partie, ni par-dessus une autre
            if (!await Demander($"Fluide {v.Version} est disponible", $"Tu as la version {moi.ToString(3)}. On télécharge {(v.Taille / 1048576.0).ToString("0.0", Fr)} Mo depuis GitHub, on vérifie le fichier, puis l'installateur s'ouvre et Fluide se ferme.", "Mettre à jour", "Plus tard")) return;
            await Telechargement.Installer(v, _magasin.Dossier, p => Poster(() => EtatMaj.Text = $"Téléchargement : {p} %"));
            Application.Current.Shutdown();
        }
        catch (Exception e) when (e is System.Net.Http.HttpRequestException or TaskCanceledException or IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or InvalidDataException)
        {
            Journal.Ecrire(e);
            EtatMaj.Text = e switch
            {
                InvalidDataException => "Le fichier reçu n'est pas celui attendu. On ne l'a pas ouvert.",
                System.ComponentModel.Win32Exception => "Windows n'a pas ouvert l'installateur. Rien n'a changé.",
                IOException or UnauthorizedAccessException => "On n'a pas pu écrire le fichier sur ton disque.",
                _ => "GitHub ne répond pas. Réessaie plus tard.",
            };
        }
        finally { BoutonMaj.IsEnabled = true; }
    }

    // ---------------------------------------------------------------- Mon PC

    private sealed record LigneControle(string Nom, string Valeur, string? Conseil, string Etat, Brush Couleur) { public Visibility VoirConseil => Voir(Conseil is not null); }
    private sealed record LigneRadeon(string Jeu, IReadOnlyList<EtatOption> Options);

    private async Task ChargerPc()
    {
        // Les disques du joueur, sans chercher ses dossiers.
        MontrerPc(await Task.Run(() => InfosPc.Lire(DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed).Select(d => d.Name).ToList())));
    }

    internal void MontrerPc(BilanPc b)
    {
        _bilan = b;
        ListeControles.ItemsSource = b.Controles.Select(c => new LigneControle(c.Nom, c.Valeur, c.Conseil,
            c.Niveau switch { Niveau.Bon => "✓ Bon", Niveau.ACorriger => "! À corriger", _ => "" }, (Brush)FindResource(c.Niveau == Niveau.ACorriger ? "Ambre" : "Lagon"))).ToList();
        var n = b.Controles.Count(c => c.Niveau == Niveau.ACorriger);
        TexteOngletPc.Text = n == 0 ? "MON PC" : $"MON PC ▲{n}";
        AidePc.Text = n == 0 ? "Rien à corriger dans ce qu'on sait vérifier." : $"{n} point{(n > 1 ? "s" : "")} à corriger. Fluide ne change rien à ta place.";
        BlocRadeon.Visibility = Voir(b.CarteAmd);
        AideRadeon.Text = b.Radeon.Count == 0 ? "On n'a pas trouvé tes profils de jeu AMD. Tout le reste fonctionne quand même." : "Lu dans les fichiers d'AMD Adrenalin, sans rien y changer. AMD ne documente pas ce format : vérifie dans Adrenalin en cas de doute.";
        ListeRadeon.ItemsSource = b.Radeon.Select(p => new LigneRadeon(p.Jeu, ControleRadeon.Verifier(p,
            _etat.Jeu is { } j && _etat.Affichage is { } c && (string.Equals(p.Executable, j.Executable, StringComparison.OrdinalIgnoreCase) || p.Jeu.Equals(j.Nom, StringComparison.OrdinalIgnoreCase)) ? c : null))).ToList();
    }

    private void ReglerFps(object o, RoutedEventArgs a) => Regler(_reglages with { MesurerFpsAuDemarrage = CaseFps.IsChecked == true });

    private void OuvrirDossier(object o, RoutedEventArgs a)
    {
        try { Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), $"\"{_magasin.Dossier}\"") { UseShellExecute = false })?.Dispose(); }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or IOException) { Journal.Ecrire(e); }
    }

    // ---------------------------------------------------------------- Navigation et dialogue

    private async void ChangerPage(object o, RoutedEventArgs a)
    {
        if (!_pret) return;
        if (o == OngletDirect) Montrer(PageDirect);
        else if (o == OngletTests) { ChargerTests(); Montrer(PageTests); }
        else if (o == OngletApplis) { Montrer(PageApplis); if (_sonde is not null) { _tourApplis.Start(); await ChargerApplis(); } }
        else if (o == OngletAuto) { MontrerAuto(); Montrer(PageAuto); }
        else if (o == OngletPc) { Montrer(PagePc); if (_sonde is not null) { if (_bilan is not null) MontrerPc(_bilan); await ChargerPc(); } }
    }

    private void Montrer(UIElement page)
    {
        foreach (var p in new UIElement[] { PageGuide, PageDirect, PageResultat, PageTests, PageApplis, PageAuto, PagePc }) p.Visibility = Voir(p == page);
        // Un fondu court, une seule fois : rien ne bouge pendant le jeu.
        if (_sonde is not null && SystemParameters.ClientAreaAnimation) page.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140)));
        if (page != PageApplis) _tourApplis.Stop();
        Eclairer(null);
    }

    private Task<bool> Demander(string titre, string texte, string? oui, string non = "Annuler")
    {
        _reponse?.TrySetResult(false);
        _reponse = new();
        TitreDialogue.Text = titre;
        TexteDialogue.Text = texte;
        OuiDialogue.Content = oui;
        OuiDialogue.Visibility = Voir(oui is not null);
        NonDialogue.Content = non;
        Voile.Visibility = Visibility.Visible;
        NonDialogue.Focus();
        return _reponse.Task;
    }

    private void Informer(string titre, string texte) => _ = Demander(titre, texte, null, "OK");
    private void RepondreOui(object o, RoutedEventArgs a) => Repondre(true);
    private void RepondreNon(object o, RoutedEventArgs a) => Repondre(false);
    private void ToucheDialogue(object o, KeyEventArgs a) { if (a.Key == Key.Escape) Repondre(false); }
    private void Repondre(bool oui) { Voile.Visibility = Visibility.Collapsed; _reponse?.TrySetResult(oui); }

    // ---------------------------------------------------------------- Textes

    private static string N(double v) => Math.Round(v).ToString("0", Fr);
    private static string Titre(string s) => s.ToUpper(Fr);
    private static string Pc(double? v) => v is { } x ? $"{N(x)} %" : "–";
    private static Visibility Voir(bool b) => b ? Visibility.Visible : Visibility.Collapsed;
    private static string Date(TestEnregistre t) => t.DateUtc.ToLocalTime().ToString("d MMMM 'à' HH:mm", Fr);
    private static string Saccades(StatsImages s) => s.Saccades == 0 ? "Aucune saccade" : $"{s.Saccades} saccade{(s.Saccades > 1 ? "s" : "")}";
    private static string Chiffres(TestEnregistre t) => $"{N(t.Stats.FpsMoyen)} FPS moyens, {N(t.Stats.UnPourcentBas)} en 1 % bas, {Saccades(t.Stats).ToLower(Fr)}";
}
