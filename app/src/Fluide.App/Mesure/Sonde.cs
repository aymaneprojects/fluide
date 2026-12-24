using Fluide.Core;

namespace Fluide.App.Mesure;

internal sealed record Jeu(int Pid, string Executable, string Nom, bool AntiTriche = false)
{
    /// <summary>Dans un dossier de jeux connu, ou désigné par le joueur. Sinon ce peut être une vidéo : on mesure, sans rien automatiser.</summary>
    public bool Sur { get; init; }
}

internal enum PhaseTest { Aucun, AttendLeJeu, EnCours }

/// <summary>Photo de la situation, produite une fois par seconde et jamais modifiée ensuite.</summary>
internal sealed record Etat
{
    public Jeu? Jeu { get; init; }
    public bool AuPremierPlan { get; init; }
    public bool FpsActifs { get; init; }
    public string? ErreurFps { get; init; }
    public Mesures Mesures { get; init; } = new();
    public Releve? Dernier { get; init; }
    public PhaseTest Test { get; init; }
    public double SecondesTest { get; init; }
    public ContexteAffichage? Affichage { get; init; }
}

internal sealed record TestFini(Jeu Jeu, Mesures Mesures, bool ImagesPerdues, bool JeuQuitte);

/// <summary>
/// Le cœur de la mesure : suit le jeu au premier plan, relève tout une fois par seconde
/// et mène le test de 60 secondes. Seul le temps passé dans le jeu compte.
/// </summary>
internal sealed class Sonde : IDisposable
{
    public const double DureeTest = 60;
    private const double DureeDirect = 30_000, AttenteMax = 6 * 60_000, Reprise = 500;

    private readonly MesureImages _images = new();
    private readonly Reseau _reseau = new();
    private readonly ApplisEnFond _applis = new();
    private readonly ManualResetEventSlim _stop = new();
    private readonly object _verrou = new();
    private readonly Thread _fil;

    // Partagés avec l'interface, sous verrou.
    private readonly HashSet<string> _choisis, _exclus;
    private int _objectif;
    private bool _demandeTest, _demandeArret, _demandeFps;
    private int _forcer;

    // Propres au fil de mesure.
    private Compteurs? _compteurs;
    private IReadOnlyList<Carte> _cartes = Array.Empty<Carte>();
    private Jeu? _jeu;
    private readonly List<Periode> _periodes = new();
    private double? _debutPeriode, _vuPremierPlan;
    private readonly List<(double T, Releve R)> _releves = new();
    private double? _frequence;
    private ContexteAffichage? _affichage;
    private double? _debutTest;
    private int _perdusAvant;
    private bool _sonne;

    public event Action<Etat>? Nouveau;
    public event Action? TestCommence;
    public event Action<TestFini>? TestTermine;

    public Sonde(int objectif, IEnumerable<string> choisis, IEnumerable<string> exclus, bool mesurerFps)
    {
        _objectif = objectif;
        _choisis = new(choisis, StringComparer.OrdinalIgnoreCase);
        _exclus = new(exclus, StringComparer.OrdinalIgnoreCase);
        _demandeFps = mesurerFps;
        _fil = new Thread(Boucle) { IsBackground = true, Name = "Sonde", Priority = ThreadPriority.BelowNormal };
    }

    public void Demarrer() => _fil.Start();
    public int Objectif { set { lock (_verrou) _objectif = value; } }
    public void LancerTest() { lock (_verrou) _demandeTest = true; }
    public void AnnulerTest() { lock (_verrou) _demandeArret = true; }

    /// <summary>Le joueur corrige la détection : ce programme est son jeu.</summary>
    public void Choisir(int pid, string executable) { lock (_verrou) { _choisis.Add(executable); _exclus.Remove(executable); _forcer = pid; } }

    /// <summary>Le joueur corrige la détection : ce programme n'est pas un jeu.</summary>
    public void Exclure(string executable) { lock (_verrou) { _choisis.Remove(executable); _exclus.Add(executable); _demandeArret = true; } }

    private void Boucle()
    {
        _compteurs = new Compteurs();
        _cartes = Cartes.Lister();
        bool fps;
        lock (_verrou) fps = _demandeFps;
        if (fps) _images.Demarrer();
        var tour = 0;
        var prochain = Horloge.Ms;
        while (!_stop.IsSet)
        {
            try
            {
                SuivrePremierPlan();
                if (++tour % 4 == 0) ChaqueSeconde();
            }
            catch (Exception e) when (e is not OutOfMemoryException) { Journal.Ecrire(e); }
            prochain += 250;
            var attente = prochain - Horloge.Ms;
            if (attente < -1000) prochain = Horloge.Ms; // sortie de veille : on ne rattrape pas le retard
            if (attente > 0) _stop.Wait((int)attente);
        }
        FinirPeriode();
        _images.Dispose();
        _compteurs.Dispose();
    }

    private void SuivrePremierPlan()
    {
        var t = Horloge.Ms;
        var f = Natif.GetForegroundWindow();
        var pid = 0;
        if (f != IntPtr.Zero) Natif.GetWindowThreadProcessId(f, out pid);

        int force;
        lock (_verrou)
        {
            force = _forcer; _forcer = 0;
            if (_jeu is not null && _exclus.Contains(_jeu.Executable)) Oublier();
        }
        if (force != 0) Changer(force);
        else if (pid != 0 && pid != _jeu?.Pid && _debutTest is null && EstUnJeu(pid, f)) Changer(pid);

        if (_jeu is not null && pid == _jeu.Pid)
        {
            _debutPeriode ??= t + Reprise;
            _vuPremierPlan = t;
        }
        else FinirPeriode();
    }

    private bool EstUnJeu(int pid, IntPtr fenetre)
    {
        var chemin = Natif.Chemin(pid);
        if (chemin is null) return false;
        var nom = Path.GetFileName(chemin);
        bool choisi;
        lock (_verrou)
        {
            if (_exclus.Contains(nom)) return false;
            choisi = _choisis.Contains(nom);
        }
        return Processus.EstJeu(nom, chemin, Natif.EstPleinEcran(fenetre), _images.FpsRecents(pid), choisi);
    }

    private void Changer(int pid)
    {
        if (Natif.Chemin(pid) is not { } chemin) return;
        Oublier();
        bool choisi;
        lock (_verrou) choisi = _choisis.Contains(Path.GetFileName(chemin));
        _jeu = new(pid, Path.GetFileName(chemin), NomDuJeu(chemin), AntiTricheActif(chemin)) { Sur = choisi || Processus.EstCheminDeJeu(chemin) };
        _images.Suivi = pid;
    }

    private void Oublier()
    {
        _jeu = null;
        _images.Suivi = 0;
        _periodes.Clear();
        _releves.Clear();
        _debutPeriode = _vuPremierPlan = _debutTest = null;
        _affichage = null;
    }

    /// <summary>Vanguard tourne en permanence : on ne le compte que pour un jeu Riot.</summary>
    private static bool AntiTricheActif(string chemin)
    {
        if (chemin.IndexOf(@"\riot games\", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        var trouve = false;
        foreach (var p in System.Diagnostics.Process.GetProcesses())
            using (p) trouve |= Processus.EstAntiTriche(p.ProcessName) && !p.ProcessName.StartsWith("vg", StringComparison.OrdinalIgnoreCase);
        return trouve;
    }

    public static string NomDuJeu(string chemin)
    {
        var exe = Path.GetFileNameWithoutExtension(chemin);
        if (exe.Equals("javaw", StringComparison.OrdinalIgnoreCase)) return "Minecraft Java";
        const string steam = @"\steamapps\common\";
        var i = chemin.IndexOf(steam, StringComparison.OrdinalIgnoreCase);
        if (i >= 0) return chemin.Substring(i + steam.Length).Split('\\')[0];
        return ApplisEnFond.Description(chemin) ?? exe;
    }

    /// <summary>La fin est le dernier instant où on a vu le jeu devant, jamais une supposition.</summary>
    private void FinirPeriode()
    {
        if (_debutPeriode is { } d && _vuPremierPlan is { } v && v > d) _periodes.Add(new(d, v));
        _debutPeriode = null;
    }

    private List<Periode> Periodes(double depuis)
    {
        var l = _periodes.ToList();
        if (_debutPeriode is { } d && _vuPremierPlan is { } v && v > d) l.Add(new(d, v));
        return l.Where(p => p.Fin > depuis).Select(p => p.Debut < depuis ? new Periode(depuis, p.Fin) : p).ToList();
    }

    private void ChaqueSeconde()
    {
        var t = Horloge.Ms;
        bool test, arret;
        int objectif;
        HashSet<string> choisis;
        lock (_verrou)
        {
            test = _demandeTest; arret = _demandeArret; objectif = _objectif; choisis = new(_choisis);
            _demandeTest = _demandeArret = false;
        }

        var quitte = _jeu is not null && !Natif.EstVivant(_jeu.Pid);
        var devant = !quitte && _debutPeriode is not null;
        var lecture = _compteurs!.Lire(_jeu?.Pid ?? 0);
        var (box, internet) = _jeu is null ? (null, null) : _reseau.Tour();
        var carte = _cartes.FirstOrDefault(c => c.Luid == lecture.Adaptateur) ?? _cartes.FirstOrDefault();
        var ram = Natif.Ram();
        var releve = new Releve
        {
            ProcesseurTotal = lecture.Total, CoeurMax = lecture.CoeurMax, Carte = lecture.Carte,
            // Une puce intégrée emprunte la RAM : son petit réservoir dédié est toujours plein, ce n'est pas un problème.
            VramUtiliseeGo = carte is { VramGo: >= 1 } ? lecture.VramGo : null, VramTotaleGo = carte is { VramGo: >= 1 } ? carte.VramGo : null,
            RamUtiliseeGo = ram?.Utilisee, RamTotaleGo = ram?.Totale, Box = box, Internet = internet,
        };
        if (devant && t >= _debutPeriode)
        {
            _releves.Add((t, releve));
            _releves.RemoveAll(r => r.T < t - AttenteMax - 90_000);
            LireAffichage(carte);
        }

        if (arret) _debutTest = null;
        if (test && _jeu is not null && !quitte && _images.Active)
        {
            _debutTest = t;
            _perdusAvant = _images.Perdus;
            _sonne = false;
            _applis.Lister(choisis);
        }

        var secondes = 0.0;
        if (_debutTest is { } debut)
        {
            if (devant && !_sonne) { _sonne = true; TestCommence?.Invoke(); } // le joueur est vraiment dans son jeu
            secondes = Periodes(debut).Sum(p => p.Fin - p.Debut) / 1000;
            if (secondes >= DureeTest || quitte || t - debut > AttenteMax) { FinirTest(debut, objectif, choisis, quitte); secondes = 0; }
        }

        if (quitte) Oublier();

        Nouveau?.Invoke(new()
        {
            Jeu = _jeu, AuPremierPlan = devant, FpsActifs = _images.Active, ErreurFps = _images.Erreur, Dernier = releve,
            Mesures = _jeu is null ? new() { ObjectifFps = objectif } : Rassembler(DebutDirect(), objectif),
            Test = _debutTest is null ? PhaseTest.Aucun : devant ? PhaseTest.EnCours : PhaseTest.AttendLeJeu,
            SecondesTest = secondes, Affichage = _affichage,
        });
    }

    /// <summary>Les 30 dernières secondes de jeu, même si le joueur regarde Fluide en ce moment.</summary>
    private double DebutDirect() => (_vuPremierPlan ?? Horloge.Ms) - DureeDirect;

    private Mesures Rassembler(double depuis, int objectif)
    {
        var (images, synchro) = _images.Images(_jeu!.Pid, Periodes(depuis));
        return new() { Images = images, Releves = _releves.Where(r => r.T >= depuis).Select(r => r.R).ToList(), ObjectifFps = objectif, FrequenceEcran = _frequence, SynchroVerticale = synchro };
    }

    private void FinirTest(double debut, int objectif, HashSet<string> choisis, bool quitte)
    {
        FinirPeriode();
        // Les dernières images arrivent avec environ une seconde de retard.
        _stop.Wait(1500);
        var applis = _applis.Lister(choisis).Where(a => !a.Protegee && !a.Executable.Equals(Processus.SansExe(_jeu!.Executable), StringComparison.OrdinalIgnoreCase))
            .Select(a => new AppliFond(a.Nom, a.Processeur, a.RamMo)).ToList();
        var fini = new TestFini(_jeu!, Rassembler(debut, objectif) with { Applis = applis }, _images.Perdus > _perdusAvant, quitte);
        _debutTest = null;
        TestTermine?.Invoke(fini);
    }

    private void LireAffichage(Carte? carte)
    {
        var f = Natif.GetForegroundWindow();
        if (Natif.Moniteur(f) is not { } m || Natif.Mode(m.Nom) is not { } mode) return;
        _frequence = mode.Frequence > 1 ? mode.Frequence : null;
        if (_affichage is not null && _releves.Count % 10 != 0) return;
        // -2 : la résolution du bureau, que Windows garde même quand un jeu en plein écran en change.
        var native = Natif.Mode(m.Nom, -2) is { } bureau ? (long)bureau.Largeur * bureau.Hauteur : 0;
        bool? sous = Natif.GetWindowRect(f, out var r) && native > 0 ? (long)(r.D - r.G) * (r.B - r.H) < native : null;
        _affichage = new(Natif.PleinEcranExclusif(), _images.Images(_jeu!.Pid, Periodes(Horloge.Ms - 5000)).Synchro, sous, carte?.Nom ?? "");
    }

    public void Dispose()
    {
        _stop.Set();
        if (_fil.IsAlive) _fil.Join(4000);
    }
}
