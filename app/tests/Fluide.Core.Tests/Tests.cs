using Fluide.Core;
using Xunit;

namespace Fluide.Core.Tests;

public class Tests
{
    /// <summary>60 s de jeu simulées. Les images varient de ±bruit ; une sur « toutes » est une saccade.</summary>
    private static Mesures Partie(double fps, Releve releve, int saccades = 0, double bruit = .25, int objectif = 100, double? ecran = 144, int secondes = 60, Func<int, Releve>? parSeconde = null)
    {
        var alea = new Random(1);
        var ms = 1000 / fps;
        var n = (int)(fps * secondes);
        var images = Enumerable.Range(0, n).Select(_ => ms * (1 + bruit * (2 * alea.NextDouble() - 1))).ToList();
        for (var i = 0; i < saccades; i++) images[(i + 1) * n / (saccades + 1)] = Math.Max(60, ms * 4);
        return new() { Images = images, Releves = Enumerable.Range(0, secondes).Select(parSeconde ?? (_ => releve)).ToList(), ObjectifFps = objectif, FrequenceEcran = ecran };
    }

    private static readonly Releve Calme = new()
    {
        Carte = 70, CoeurMax = 60, ProcesseurTotal = 40, RamUtiliseeGo = 8, RamTotaleGo = 16, VramUtiliseeGo = 4, VramTotaleGo = 10,
        Box = new(2), Internet = new(20),
    };

    private static Diagnostic Analyser(Mesures m) => new Moteur().Analyser(m);

    [Fact] public void ToutVaBien()
    {
        var d = Analyser(Partie(120, Calme));
        Assert.Equal(Cause.ToutVaBien, d.Principal.Cause);
        Assert.Empty(d.Principal.Actions);
        Assert.Empty(d.Autres);
    }

    [Fact] public void ProcesseurCommeDansLeDossier()
    {
        var m = Partie(84, Calme with { Carte = 61, CoeurMax = 97, ProcesseurTotal = 50 }, 38) with { Applis = [new("Overwolf", 6, 400), new("TikTok LIVE Studio", 9, 900)] };
        var v = Analyser(m).Principal;
        Assert.Equal(Cause.Processeur, v.Cause);
        Assert.Equal(Confiance.Elevee, v.Confiance);
        Assert.Contains("61 %", v.Preuves[0]);
        Assert.Contains("38 saccades", v.Preuves[2]);
        Assert.StartsWith("Ferme TikTok LIVE Studio et Overwolf", v.Actions[0]);
    }

    [Fact] public void CarteGraphique() => Assert.Equal(Cause.CarteGraphique, Analyser(Partie(55, Calme with { Carte = 99 })).Principal.Cause);

    [Fact] public void CarteAFondMaisObjectifAtteint() => Assert.Equal(Cause.ToutVaBien, Analyser(Partie(120, Calme with { Carte = 99 })).Principal.Cause);

    [Fact] public void MemoireVideo() => Assert.Equal(Cause.MemoireVideo, Analyser(Partie(120, Calme with { VramUtiliseeGo = 9.8 }, 30)).Principal.Cause);

    [Fact] public void RamPleineNommeAppliLaPlusLourde()
    {
        var m = Partie(120, Calme with { RamUtiliseeGo = 15.2 }, 30) with { Applis = [new("Petit", 1, 100), new("Gros", 0, 3000)] };
        var v = Analyser(m).Principal;
        Assert.Equal(Cause.Ram, v.Cause);
        Assert.Contains("Gros", v.Actions[0]);
    }

    [Fact] public void RamPleineSansSaccadeNestPasUnProbleme() => Assert.Equal(Cause.ToutVaBien, Analyser(Partie(120, Calme with { RamUtiliseeGo = 15.5 })).Principal.Cause);

    [Theory]
    [InlineData(60, 144)]
    [InlineData(30, 144)]
    [InlineData(75, 75)]
    public void FpsLimites(double fps, double ecran)
    {
        var v = Analyser(Partie(fps, Calme with { Carte = 40 }, bruit: .02, ecran: ecran)).Principal;
        Assert.Equal(Cause.FpsLimites, v.Cause);
        Assert.Contains($"{fps}", v.Titre);
    }

    [Fact] public void LimiteEgaleObjectifEstNormale() => Assert.Equal(Cause.ToutVaBien, Analyser(Partie(60, Calme, bruit: .02, objectif: 60)).Principal.Cause);

    [Fact] public void ReseauPertesDevantLaBox()
    {
        var v = Analyser(Partie(120, Calme, parSeconde: i => Calme with { Box = new(i % 10 == 0 ? null : 3), Internet = new(i % 10 == 0 ? null : 25) })).Principal;
        Assert.Equal(Cause.Reseau, v.Cause);
        Assert.Contains("Ethernet", v.Actions[0]);
        Assert.Contains(v.Preuves, p => p.Contains("pas vers le serveur du jeu"));
    }

    [Fact] public void ReseauApresLaBox()
    {
        var v = Analyser(Partie(120, Calme, parSeconde: i => Calme with { Internet = new(i % 3 == 0 ? 120 : 25) })).Principal;
        Assert.Equal(Cause.Reseau, v.Cause);
        Assert.Contains("après elle", v.Resume);
    }

    [Fact] public void UnSeulPaquetPerduNeSuffitPas() =>
        Assert.Equal(Cause.ToutVaBien, Analyser(Partie(120, Calme, parSeconde: i => Calme with { Internet = new(i == 5 ? null : 25) })).Principal.Cause);

    [Fact] public void PingBloqueNestPasUnePanne() =>
        Assert.Equal(Cause.ToutVaBien, Analyser(Partie(120, Calme with { Box = new((double?)null), Internet = new((double?)null) })).Principal.Cause);

    [Fact] public void SaccadesAvecMauvaisReseauNaccusentPasLeReseau()
    {
        var d = Analyser(Partie(120, Calme, 30, parSeconde: i => Calme with { Internet = new(i % 5 == 0 ? null : 25) }));
        Assert.Equal(Cause.SansCauseClaire, d.Principal.Cause);
        Assert.Equal(Cause.Reseau, Assert.Single(d.Autres).Cause);
    }

    [Fact] public void CarteAFondAvecSaccadesEtObjectifAtteint()
    {
        var v = Analyser(Partie(120, Calme with { Carte = 99 }, 30)).Principal;
        Assert.Equal(Cause.CarteGraphique, v.Cause);
        Assert.Equal(Confiance.Faible, v.Confiance);
        Assert.StartsWith("Limite les FPS à 100", v.Actions[0]);
    }

    [Fact] public void ProcesseurAFondAvecCarteChargee()
    {
        var v = Analyser(Partie(50, Calme with { Carte = 90, CoeurMax = 99, ProcesseurTotal = 95 })).Principal;
        Assert.Equal(Cause.Processeur, v.Cause);
        Assert.Equal(Confiance.Faible, v.Confiance);
        Assert.DoesNotContain("qu'à", v.Preuves[0]);
    }

    [Fact] public void NeDitJamaisRienDeSatureSiCestFaux()
    {
        var v = Analyser(Partie(50, Calme with { RamUtiliseeGo = 15.5, VramUtiliseeGo = 9.95 })).Principal;
        Assert.Equal(Cause.SansCauseClaire, v.Cause);
        Assert.DoesNotContain(v.Preuves, p => p.Contains("ne sont pas à fond"));
        Assert.Contains("RAM à 97 %", v.Preuves[1]);
    }

    [Fact] public void MauvaisReseauNeCachePasUnJeuTropLent()
    {
        Releve Net(int i, double carte) => Calme with { Carte = carte, Internet = new(i % 3 == 0 ? 120 : 25) };
        Assert.Equal(Cause.CarteGraphique, Analyser(Partie(30, Calme, parSeconde: i => Net(i, 99))).Principal.Cause);
        var d = Analyser(Partie(50, Calme, parSeconde: i => Net(i, 70)));
        Assert.Equal(Cause.SansCauseClaire, d.Principal.Cause);
        Assert.Equal(Cause.Reseau, Assert.Single(d.Autres).Cause);
    }

    [Fact] public void SansCauseClaire()
    {
        var v = Analyser(Partie(120, Calme, 30)).Principal;
        Assert.Equal(Cause.SansCauseClaire, v.Cause);
        Assert.Equal(Confiance.Faible, v.Confiance);
    }

    [Fact] public void MesuresAbsentesNeSontPasInventees()
    {
        var v = Analyser(Partie(50, new Releve())).Principal;
        Assert.Equal(Cause.SansCauseClaire, v.Cause);
        Assert.Contains("manquent", v.Resume);
    }

    [Fact] public void DeuxCausesBaissentLaConfiance()
    {
        var d = Analyser(Partie(55, Calme with { Carte = 99, VramUtiliseeGo = 9.9 }, 40));
        Assert.Equal(Cause.MemoireVideo, d.Principal.Cause);
        Assert.Equal(Cause.CarteGraphique, Assert.Single(d.Autres).Cause);
        Assert.Equal(Confiance.Moyenne, d.Principal.Confiance);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    public void TropCourt(int s) => Assert.Equal(Cause.DonneesInsuffisantes, Analyser(Partie(100, Calme, secondes: s)).Principal.Cause);

    [Fact] public void ToutVerdictRespecteLeFormat()
    {
        Mesures[] cas = [Partie(120, Calme, 30), Partie(55, Calme with { Carte = 99 }), Partie(84, Calme with { Carte = 50, CoeurMax = 95 }, 20),
            Partie(60, Calme, bruit: .02), Partie(120, Calme with { VramUtiliseeGo = 9.9 }, 30), Partie(120, Calme with { RamUtiliseeGo = 15.5 }, 30)];
        foreach (var v in cas.Select(c => Analyser(c).Principal))
        {
            Assert.InRange(v.Preuves.Count, 2, 4);
            Assert.InRange(v.Actions.Count, 1, 4);
            Assert.EndsWith(".", v.Titre);
        }
    }

    [Fact] public void UnPourcentBasEtSaccades()
    {
        var images = Enumerable.Repeat(10.0, 980).Concat(Enumerable.Repeat(50.0, 20)).ToList();
        var s = StatsImages.Calculer(images);
        Assert.Equal(20, s.Saccades);
        Assert.Equal(20, s.UnPourcentBas, 3);
        Assert.Equal(1000 * 1000 / 10800.0, s.FpsMoyen, 3);
        Assert.Equal(50, s.PireMs);
    }

    [Fact] public void JeuLentRegulierNaPasDeSaccades() => Assert.Equal(0, StatsImages.Calculer(Enumerable.Repeat(33.3, 500).ToList()).Saccades);

    [Fact] public void AltTabNeCreePasDeSaccade()
    {
        double[] t = [0, 10, 20, 30, 5000, 5010, 5020];
        Assert.Equal([10, 10, 10, 10, 10], FiltreImages.Durees(t, [new(0, 35), new(4990, 5030)]));
        Assert.Empty(FiltreImages.Durees(t, []));
    }

    [Fact] public void FichierReglesIdentiqueAuxValeursParDefaut() => Assert.Equal(Regles.ParDefaut, Regles.Lire("regles.json"));

    [Theory]
    [InlineData("{ cassé")]
    [InlineData("")]
    [InlineData("{\"SaccadeMs\":0}")]
    [InlineData("{\"SaccadeMs\":\"abc\"}")]
    public void ReglesAbimees(string contenu)
    {
        var f = Path.GetTempFileName();
        try { File.WriteAllText(f, contenu); Assert.Equal(Regles.ParDefaut, Regles.Lire(f)); } finally { File.Delete(f); }
        Assert.Equal(Regles.ParDefaut, Regles.Lire("absent.json"));
    }

    private static TestEnregistre Test(double fps, int saccades, string exe = "a.exe") =>
        new() { Executable = exe, Stats = StatsImages.Calculer(Partie(fps, Calme, saccades).Images) };

    [Fact] public void AvantApres()
    {
        Assert.Equal(Resultat.Mieux, Comparaison.Entre(Test(84, 60), Test(90, 5)).Resultat);
        Assert.Equal(Resultat.Pire, Comparaison.Entre(Test(90, 5), Test(84, 60)).Resultat);
        Assert.Equal(Resultat.Pareil, Comparaison.Entre(Test(90, 5), Test(91, 6)).Resultat);
        Assert.Equal(Resultat.Pareil, Comparaison.Entre(Test(90, 5), new() { Executable = "a.exe" }).Resultat);
        Assert.Throws<ArgumentException>(() => Comparaison.Entre(Test(90, 5), Test(90, 5, "b.exe")));
    }

    [Fact] public void RadeonToleresDesFormesDifferentes()
    {
        const string json = """
        {"games":[
          {"title":"League of Legends","exe_path":"C:\\Riot Games\\League of Legends.exe","profile":{"framegen_enabled":"TRUE","upscaling_enabled":0}},
          {"name":"ROB RUN","framegen_enabled":true,"upscaling_enabled":true},
          {"name":"Sans réglage"}]}
        """;
        var p = LecteurRadeon.Lire(json);
        Assert.Equal(2, p.Count);
        Assert.Equal(new("League of Legends", "League of Legends.exe", true, false), p[0]);
        Assert.Equal(new("ROB RUN", null, true, true), p[1]);
        Assert.Empty(LecteurRadeon.Lire("pas du json"));
        Assert.Empty(LecteurRadeon.Lire(""));
        Assert.Empty(LecteurRadeon.Lire("3"));
    }

    [Fact] public void RadeonExpliquePourquoiCaNeSactivePas()
    {
        var p = new ProfilRadeon("LoL", "lol.exe", true, true);
        var e = ControleRadeon.Verifier(p, new(false, true, false, "AMD Radeon RX 6700"));
        Assert.All(e, x => Assert.True(x.Bloquee));
        Assert.Contains("plein écran", e[0].Explication);
        Assert.Contains("synchro", e[0].Explication);
        Assert.Contains("résolution plus basse", e[1].Explication);
        Assert.All(ControleRadeon.Verifier(p, new(true, false, true, "AMD Radeon RX 6700")), x => Assert.False(x.Bloquee));
        Assert.False(ControleRadeon.Verifier(p, new(false, true, true, "AMD Radeon RX 7800 XT"))[0].Bloquee);
        Assert.All(ControleRadeon.Verifier(p, null), x => Assert.Contains("Lance ce jeu", x.Explication));
    }

    [Theory]
    [InlineData("vgc", @"C:\Program Files\Riot Vanguard\vgc.exe", true)]
    [InlineData("EasyAntiCheat_EOS", @"C:\x\EasyAntiCheat_EOS.exe", true)]
    [InlineData("GameMon.des", @"C:\x\GameMon.des", true)]
    [InlineData("PnkBstrA", @"C:\x\PnkBstrA.exe", true)]
    [InlineData("steamwebhelper", @"C:\Steam\steamwebhelper.exe", true)]
    [InlineData("EADesktop", @"C:\EA\EADesktop.exe", true)]
    [InlineData("msedgewebview2", @"C:\Edge\msedgewebview2.exe", true)]
    [InlineData("svchost", @"C:\Windows\System32\svchost.exe", true)]
    [InlineData("truc", @"C:\Windows\truc.exe", true)]
    [InlineData("inconnu", null, true)]
    [InlineData("jeu", @"D:\SteamLibrary\steamapps\common\Jeu\jeu.exe", true)]
    [InlineData("monjeu", @"D:\Perso\monjeu.exe", true)]
    [InlineData("Overwolf", @"C:\Program Files (x86)\Overwolf\Overwolf.exe", false)]
    [InlineData("chrome", @"C:\Program Files\Google\chrome.exe", false)]
    public void Protection(string nom, string? chemin, bool attendu) =>
        Assert.Equal(attendu, Processus.EstProtege(nom, chemin, @"C:\Windows", ["monjeu.exe"]));

    [Theory]
    [InlineData("rob run", @"D:\steamapps\common\ROB RUN\rob run.exe", false, null, false, true)]
    [InlineData("chrome", @"C:\chrome.exe", true, 60.0, false, false)]
    [InlineData("LeagueClientUx", @"C:\Riot Games\League of Legends\LeagueClientUx.exe", false, null, false, false)]
    [InlineData("League of Legends", @"C:\Riot Games\League of Legends\Game\League of Legends.exe", false, null, false, true)]
    [InlineData("perso", @"D:\perso.exe", true, 120.0, false, true)]
    [InlineData("perso", @"D:\perso.exe", true, 5.0, false, false)]
    [InlineData("perso", @"D:\perso.exe", false, null, false, false)]
    [InlineData("perso", @"D:\perso.exe", false, null, true, true)]
    [InlineData("javaw", @"C:\jdk\javaw.exe", false, 60.0, false, true)]
    public void DetectionDuJeu(string nom, string chemin, bool pleinEcran, double? fps, bool choisi, bool attendu) =>
        Assert.Equal(attendu, Processus.EstJeu(nom, chemin, pleinEcran, fps, choisi));

    [Fact] public void LesTestsEnregistresRestentDistincts()
    {
        var dossier = Directory.CreateTempSubdirectory("fluide").FullName;
        try
        {
            var m = new Magasin(dossier);
            var d = Analyser(Partie(84, Calme with { Carte = 61, CoeurMax = 97 }, 38));
            var a = new TestEnregistre { Jeu = "A", DateUtc = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), Stats = StatsImages.Calculer([10, 20]), Diagnostic = d, Images = [1.5f] };
            var b = new TestEnregistre { Jeu = "B", DateUtc = new(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc), Stats = StatsImages.Calculer([5, 5, 5]) };
            m.Enregistrer(a); m.Enregistrer(b); m.Enregistrer(b);
            File.WriteAllText(Path.Combine(dossier, "tests", "abime.json"), "{ oups");
            var lus = m.Tests();
            Assert.Equal(["B", "A"], lus.Select(t => t.Jeu));
            Assert.Equal(b.Stats, lus[0].Stats);
            Assert.Equal(a.Stats, lus[1].Stats);
            Assert.Equal(d.Principal.Titre, lus[1].Diagnostic!.Principal.Titre);
            Assert.Equal(d.Principal.Preuves, lus[1].Diagnostic!.Principal.Preuves);
            Assert.Equal(new StatsImages(), StatsImages.Vide);

            m.Supprimer(lus[0]);
            m.Supprimer(new() { Id = "../reglages" });
            Assert.Single(m.Tests());

            Assert.Equal(60, m.Reglages().ObjectifFps);
            m.Enregistrer(new Reglages { ObjectifFps = 144, Jeux = ["a.exe"] });
            Assert.Equal(144, m.Reglages().ObjectifFps);
            Assert.Equal(["a.exe"], m.Reglages().Jeux);
        }
        finally { Directory.Delete(dossier, true); }
    }

    // ---------------------------------------------------------------- Verdicts trompeurs trouvés par simulation

    private static Mesures Suite(params (double Fps, double Bruit, int Secondes, Releve R)[] l)
    {
        var p = l.Select(x => Partie(x.Fps, x.R, bruit: x.Bruit, secondes: x.Secondes)).ToList();
        return p[0] with { Images = p.SelectMany(x => x.Images).ToList(), Releves = p.SelectMany(x => x.Releves).ToList() };
    }

    [Fact] public void DesBlocagesRaresNeSontPasUnJeuFluide()
    {
        var m = Partie(177, Calme, saccades: 5, objectif: 144);
        m = m with { Images = m.Images.Select(x => x >= 60 ? 1240 : x).ToList() };
        var v = Analyser(m).Principal;
        Assert.DoesNotContain("fluide", v.Resume);
        Assert.Contains("1240", v.Resume);
        Assert.NotEqual(Confiance.Elevee, v.Confiance);
    }

    [Fact] public void UnMenuRapideNeCachePasUnJeuLent()
    {
        var v = Analyser(Suite((600, .1, 12, Calme), (50, .25, 48, Calme with { Carte = 98 }))).Principal;
        Assert.Equal(Cause.CarteGraphique, v.Cause);
        Assert.Contains(v.Preuves, p => p.Contains("la plupart du temps"));
    }

    [Fact] public void UnChargementNeCachePasLaCarteAFond() =>
        Assert.Equal(Cause.CarteGraphique, Analyser(Suite((55, .25, 12, Calme with { Carte = 15, CoeurMax = 98 }), (55, .25, 48, Calme with { Carte = 98.5 }))).Principal.Cause);

    [Theory] [InlineData(72)] [InlineData(90)] [InlineData(120)]
    public void UneLimiteInhabituelleEstReconnueSansCertitude(int fps)
    {
        var v = Analyser(Partie(fps, Calme with { Carte = 50 }, bruit: .02, objectif: 144)).Principal;
        Assert.Equal(Cause.FpsLimites, v.Cause);
        Assert.Contains($"sans doute limités à {fps}", v.Titre);
        Assert.Equal(Confiance.Moyenne, v.Confiance);
    }

    [Fact] public void SoixanteFpsReguliersAvecUnCoeurAFondAccusentLeProcesseur()
    {
        var m = Partie(60, Calme with { Carte = 60, CoeurMax = 98 }, bruit: .02);
        Assert.Equal(Cause.Processeur, Analyser(m).Principal.Cause);
        Assert.Equal(Cause.FpsLimites, Analyser(m with { SynchroVerticale = true }).Principal.Cause);
    }

    [Fact] public void UneCarteTresChargeeEstSignalee() =>
        Assert.Contains(Analyser(Partie(55, Calme with { Carte = 93.7 })).Principal.Preuves, p => p.Contains("carte graphique à 94 %"));

    [Theory] [InlineData(117, 110, 144, 24, 600)] [InlineData(60, 60, 60, 33.3, 300)]
    public void UnChargementNEstPasUneLimiteDeFps(int fps, int objectif, int ecran, double lente, int nombre)
    {
        var p = Partie(fps, Calme with { Carte = 60 }, bruit: .02, objectif: objectif, ecran: ecran, secondes: 52);
        var v = Analyser(p with { Images = p.Images.Concat(Enumerable.Repeat(lente, nombre)).ToList() }).Principal;
        Assert.Equal(Cause.SansCauseClaire, v.Cause);
        Assert.Contains("par moments", v.Titre);
    }

    [Fact] public void LePcRebrancheRepasseEnPerformances()
    {
        var a = new Automate();
        List<Ordre> Jouer(int de, int a2) => Enumerable.Range(de, a2 - de).SelectMany(i => a.Tour(7, true, false, false, false, i * 1000.0)).ToList();
        Assert.Contains(Ordre.Performances, Jouer(0, 30));
        Assert.DoesNotContain(Ordre.Performances, Jouer(30, 60));
        a.RedemanderPerformances();
        Assert.Equal([Ordre.Performances], Jouer(60, 90));
        Assert.Equal([Ordre.Remettre], a.Tour(0, false, false, false, false, 90000));
    }

    [Fact] public void LeHasardNEstPasUneAmelioration()
    {
        // Même jeu, mêmes réglages : seul le hasard décide du nombre de saccades.
        var alea = new Random(5);
        TestEnregistre T()
        {
            var ms = Enumerable.Range(0, 6000).Select(_ => alea.NextDouble() < 20 / 6000.0 ? 60 : 10 * (.85 + .3 * alea.NextDouble())).ToList();
            return new() { Executable = "a", Stats = StatsImages.Calculer(ms) };
        }
        var faux = Enumerable.Range(0, 300).Count(_ => Comparaison.Entre(T(), T()).Resultat != Resultat.Pareil);
        Assert.InRange(faux, 0, 24); // 8 % au plus, contre environ 30 % avant
    }

    // ---------------------------------------------------------------- Automatisations

    /// <summary>Joue une suite de secondes et note à quel moment chaque ordre tombe.</summary>
    private static List<(int S, Ordre O)> Jouer(int secondes, Func<int, (int Jeu, bool Devant)> scene, bool fps = true, bool auto = true, Func<int, bool>? test = null)
    {
        var a = new Automate();
        return Enumerable.Range(0, secondes).SelectMany(s => { var (j, d) = scene(s); return a.Tour(j, d, fps, test?.Invoke(s) == true, auto, s * 1000.0).Select(o => (s, o)); }).ToList();
    }

    private const Ordre P = Ordre.Performances, F = Ordre.FermerApplis, T = Ordre.Tester, R = Ordre.Remettre;

    [Fact] public void UnePartieDonneChaqueOrdreUneSeuleFois() =>
        Assert.Equal([(10, P), (10, F), (120, T), (300, R)], Jouer(400, s => (s < 300 ? 7 : 0, true)));

    [Fact] public void LeTempsHorsDuJeuNeComptePas() => Assert.Equal([(41, P), (41, F)], Jouer(60, s => (7, s is < 5 or > 35)));

    [Fact] public void UnPassageEclairNeDeclencheRien() => Assert.Empty(Jouer(60, s => (s < 8 ? 7 : 0, true)));

    [Fact] public void AlternerDeuxJeuxNeRefermePasLesApplis() =>
        Assert.Equal([(10, P), (10, F), (50, R), (60, P), (60, F), (100, R), (110, P)], Jouer(120, s => (s is < 50 or >= 100 ? 7 : 8, true), auto: false));

    [Fact] public void UnJeuOublieRendLeModeNormalPuisReprend() =>
        Assert.Equal([(10, P), (10, F), (319, R), (1009, P)], Jouer(1100, s => (7, s is < 20 or >= 1000), auto: false));

    [Fact] public void PasDeTestAutoSansAccordSansFpsOuApresUnTestManuel()
    {
        Assert.DoesNotContain(Jouer(300, _ => (7, true), auto: false), x => x.O == T);
        Assert.DoesNotContain(Jouer(300, _ => (7, true), fps: false), x => x.O == T);
        Assert.DoesNotContain(Jouer(300, _ => (7, true), test: s => s is > 30 and < 90), x => x.O == T);
    }

    [Fact] public void LaVeilleNEstPasDuTempsDeJeu()
    {
        var a = new Automate();
        a.Tour(7, true, true, false, true, 0);
        Assert.Empty(a.Tour(7, true, true, false, true, 3_600_000));
    }

    [Fact] public void ChangerSesApplisNeFaitPasOublierDeRemettreLeMode()
    {
        var a = new Automate();
        for (var s = 0; s < 20; s++) a.Tour(7, true, true, false, false, s * 1000);
        a.RefermerApplis();
        Assert.Equal([R], a.Tour(0, false, true, false, false, 20_000));
    }

    [Fact] public void ChangerSesApplisRelanceUnPassage()
    {
        var a = new Automate();
        for (var s = 0; s < 20; s++) a.Tour(7, true, true, false, false, s * 1000);
        Assert.Empty(a.Tour(7, true, true, false, false, 20_000));
        a.RefermerApplis();
        Assert.Equal([F], a.Tour(7, true, true, false, false, 21_000));
    }

    [Fact] public void LAlimentationRespecteLesChoixDuJoueur()
    {
        Assert.True(Alimentation.PeutPasser(Alimentation.Normal, false));
        Assert.True(Alimentation.PeutPasser(Alimentation.Economie, false));
        Assert.False(Alimentation.PeutPasser(Alimentation.Normal, true));
        Assert.False(Alimentation.PeutPasser(Alimentation.Performances, false));
        Assert.False(Alimentation.PeutPasser(Guid.NewGuid(), false));
        Assert.True(Alimentation.FautRemettre(Alimentation.Performances));
        Assert.False(Alimentation.FautRemettre(Alimentation.Normal));
    }

    private static string Publication(string tag = "v0.4.0", string nom = "Fluide-Installation-0.4.0.exe", string hote = "https://github.com/aymaneprojects/fluide/releases/download", string? digest = null, string plus = "") =>
        $$"""{"tag_name":"{{tag}}",{{plus}}"assets":[{"name":"notes.txt"},{"name":"{{nom}}","size":1700000,"browser_download_url":"{{hote}}/{{tag}}/{{nom}}","digest":"{{digest ?? "sha256:" + new string('A', 64)}}"}]}""";

    [Fact] public void UneMiseAJourValideEstReconnue()
    {
        var p = MiseAJour.Lire(Publication())!;
        Assert.Equal(new Version(0, 4, 0), p.Version);
        Assert.Equal(new string('a', 64), p.Sha256);
        Assert.True(MiseAJour.PlusRecente(p, new(0, 3, 0, 0)));
        Assert.False(MiseAJour.PlusRecente(p, new(0, 4, 0, 0)));
        Assert.False(MiseAJour.PlusRecente(p, new(0, 10, 0, 0)));
    }

    [Fact] public void UneMiseAJourDouteuseEstRefusee()
    {
        foreach (var j in new[] { "", "{}", "[]", """{"message":"Not Found"}""", """{"tag_name":"v0.4.0","assets":[3]}""", Publication(hote: "https://exemple.com"), Publication(hote: "https://github.com/autre/fluide/releases/download"),
            Publication(nom: "autre.exe"), Publication(tag: "derniere"), Publication(digest: ""), Publication(digest: "md5:1234"), Publication(digest: "sha256:" + new string('z', 64)),
            Publication(plus: "\"draft\":true,"), Publication(plus: "\"prerelease\":true,") })
            Assert.Null(MiseAJour.Lire(j));
    }

    [Fact] public void LesAutomatisationsSontEteintesAuDepart()
    {
        var r = new Reglages();
        Assert.False(r.ModePerformances || r.TestAuto || r.ChercherMaj || r.SurveillerSante || r.MesurerFpsAuDemarrage);
        Assert.Empty(r.AFermer);
    }
}
