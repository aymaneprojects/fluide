using System.Globalization;
using Fluide.Core;
using Xunit;

namespace Fluide.Core.Tests;

/// <summary>Cas limites : ce que personne n'a prévu. Un test marqué « défaut » attend une correction dans le cœur.</summary>
public class Robustesse
{
    private static readonly Releve Calme = new() { Carte = 70, CoeurMax = 60, ProcesseurTotal = 40, RamUtiliseeGo = 8, RamTotaleGo = 16, VramUtiliseeGo = 4, VramTotaleGo = 10 };

    private static Mesures Partie(double ms, Releve r, int secondes = 60) =>
        new() { Images = Enumerable.Repeat(ms, (int)(secondes * 1000 / ms)).ToList(), Releves = Enumerable.Repeat(r, secondes).ToList(), ObjectifFps = 100 };

    /// <summary>Prête un dossier neuf, puis l'efface.</summary>
    private static void AvecDossier(Action<string, Magasin> essai)
    {
        var d = Directory.CreateTempSubdirectory("fluide").FullName;
        try { essai(d, new Magasin(d)); } finally { Directory.Delete(d, true); }
    }

    private static string FichierTest(string d, string? id = null) => Path.Combine(d, "tests", (id ?? Guid.NewGuid().ToString("N")) + ".json");

    // ---------------------------------------------------------------- Stats

    [Fact] public void StatsRestentCoherentesPourToutesLesParties()
    {
        var alea = new Random(3);
        for (var n = 1; n <= 300; n++)
        {
            var images = Enumerable.Range(0, n).Select(_ => .1 + 200 * Math.Pow(alea.NextDouble(), 4)).ToList();
            var s = StatsImages.Calculer(images);
            Assert.Equal(images.Max(), s.PireMs);
            Assert.InRange(s.Regularite, 0, 1);
            Assert.InRange(s.Saccades, 0, n / 2);
            Assert.InRange(1000 / s.UnPourcentBas, images.Min() - 1e-9, s.PireMs + 1e-9);
            Assert.InRange(s.MedianeMs, StatsImages.Centile(images.OrderBy(x => x).ToList(), 50) * .5, s.PireMs);
            Assert.InRange(s.FpsMoyen, 1000 / images.Max() - 1e-9, 1000 / images.Min() + 1e-9);
            images.Reverse();
            Assert.Equal(s.Saccades, StatsImages.Calculer(images).Saccades);
        }
    }

    [Fact] public void HorlogeQuiReculeNeCreePasDImageNegative()
    {
        Assert.Equal([10, 10, 10], FiltreImages.Durees([0, 10, 20, 5, 15, 15], [new(0, double.PositiveInfinity)]));
        Assert.Empty(FiltreImages.Durees([0, 10, 20], [new(20, 0), new(500, 900), new(10, 10)]));
        Assert.Empty(FiltreImages.Durees([], [new(0, 100)]));
    }

    [Fact] public void PingsVidesOuSeuls()
    {
        Assert.Null(StatsReseau.Calculer([]));
        Assert.Null(StatsReseau.Calculer([null, null]));
        Assert.Equal(new(12, 0, 0, 1), StatsReseau.Calculer([null, new(12)]));
        Assert.Equal(new(12, 0, 50, 2), StatsReseau.Calculer([new(12), new((double?)null)]));
    }

    // ---------------------------------------------------------------- Moteur

    /// <summary>2000 PC au hasard, mesures manquantes comprises : jamais de plantage, jamais de phrase absurde.</summary>
    [Fact] public void ToutPcDonneUnVerdictLisible()
    {
        var alea = new Random(5);
        double? Usage() => alea.Next(5) == 0 ? null : alea.Next(3) == 0 ? 100 : 100 * alea.NextDouble();
        Ping? Envoi(int pertes) => alea.Next(10) == 0 ? null : new(alea.Next(100) < pertes ? null : 300 * alea.NextDouble());
        for (var i = 0; i < 2000; i++)
        {
            var ms = 3 + 60 * alea.NextDouble();
            var (retards, pertes) = (alea.Next(3) * 30, alea.Next(3) * 20);
            var r = new Releve { Carte = Usage(), CoeurMax = Usage(), ProcesseurTotal = Usage(), RamUtiliseeGo = Usage() / 100 * 16, RamTotaleGo = 16, VramUtiliseeGo = Usage() / 10, VramTotaleGo = alea.Next(4) == 0 ? 0 : 10 };
            var m = Partie(ms, r, 30) with
            {
                ObjectifFps = alea.Next(-1, 400), FrequenceEcran = alea.Next(3) switch { 0 => null, 1 => 0, _ => 60 }, SynchroVerticale = alea.Next(3) switch { 0 => null, 1 => true, _ => false },
                Releves = Enumerable.Range(0, alea.Next(40)).Select(_ => r with { Box = Envoi(pertes), Internet = Envoi(pertes) }).ToList(),
                Applis = Enumerable.Range(0, alea.Next(3)).Select(k => new AppliFond("Appli" + k, Usage() ?? 0, 900)).ToList(),
            };
            m = m with { Images = m.Images.Select((x, k) => k < retards ? x * 5 : x).ToList() };

            var d = new Moteur().Analyser(m);
            var tous = d.Autres.Prepend(d.Principal).ToList();
            Assert.Equal(tous.Count, tous.Select(v => v.Cause).Distinct().Count());
            if (tous.Any(v => v.Cause == Cause.ToutVaBien)) Assert.Single(tous);
            foreach (var v in tous)
            {
                Assert.InRange(v.Preuves.Count, v.Cause == Cause.FpsLimites ? 1 : 2, 4); // le cas à une preuve a son propre test
                Assert.Equal(v.Cause == Cause.ToutVaBien, v.Actions.Count == 0);
                Assert.DoesNotContain(v.Preuves.Concat(v.Actions).Append(v.Titre).Append(v.Resume), t => string.IsNullOrWhiteSpace(t) || t.Contains("NaN") || t.Contains('∞') );
            }
        }
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void UneValeurImpossibleNInventePasDeVerdict(double valeur)
    {
        var m = Partie(8, Calme);
        var v = new Moteur().Analyser(m with { Images = [.. m.Images, valeur] }).Principal;
        // Deux réponses honnêtes : ignorer cette image (le reste va bien), ou refuser de conclure.
        Assert.Contains(v.Cause, new[] { Cause.ToutVaBien, Cause.DonneesInsuffisantes });
        Assert.DoesNotContain(v.Preuves, p => p.Contains("NaN") || p.Contains('∞'));
        // Un capteur qui rend n'importe quoi est une mesure manquante, pas une carte « pas saturée ».
        Assert.Contains("manquent", new Moteur().Analyser(Partie(20.5, Calme with { Carte = valeur })).Principal.Resume);
    }

    [Fact] public void UneLimiteDeFpsSansMesureDeLaCarteADeuxPreuves()
    {
        var v = new Moteur().Analyser(Partie(1000 / 60.0, new Releve())).Principal;
        Assert.Equal(Cause.FpsLimites, v.Cause);
        Assert.InRange(v.Preuves.Count, 2, 4);
    }

    [Theory]
    [InlineData("{\"DureeMinimumSecondes\":0}")]
    [InlineData("{\"DureeMinimumSecondes\":\"NaN\"}")]
    public void UneDureeMinimumAbsurdeNeFaitPasJugerUnePartieVide(string regles)
    {
        var f = Path.GetTempFileName();
        try { File.WriteAllText(f, regles); Assert.Equal(Cause.DonneesInsuffisantes, new Moteur(Regles.Lire(f)).Analyser(new()).Principal.Cause); }
        finally { File.Delete(f); }
    }

    // ---------------------------------------------------------------- Comparaison

    [Fact] public void ComparerDansLesDeuxSensNeSeContreditJamais()
    {
        var alea = new Random(9);
        TestEnregistre Au() => new() { Executable = alea.Next(2) == 0 ? "Jeu.exe" : "JEU.EXE", Stats = new() { Nombre = 5000, DureeSecondes = 60, FpsMoyen = 200 * alea.NextDouble(), UnPourcentBas = 150 * alea.NextDouble(), Saccades = alea.Next(60) } };
        for (var i = 0; i < 2000; i++)
        {
            TestEnregistre a = Au(), b = Au();
            Assert.Equal(Resultat.Pareil, Comparaison.Entre(a, a).Resultat);
            var (aller, retour) = (Comparaison.Entre(a, b).Resultat, Comparaison.Entre(b, a).Resultat);
            Assert.True(aller == Resultat.Pareil || aller != retour, $"{aller} dans les deux sens : {a.Stats} / {b.Stats}");
        }
    }

    // ---------------------------------------------------------------- Radeon

    [Fact] public void RadeonLitUnFichierMalFini()
    {
        const string jeu = """{"NAME":"Jeu","Exe_Path":"D:/Jeux/Jeu.EXE","FrameGen_Enabled":" On ","upscaling_enabled":null}""";
        Assert.Equal(new("Jeu", "Jeu.EXE", true, null), Assert.Single(LecteurRadeon.Lire("\uFEFF" + jeu + "\r\n\0\0\0")));
        Assert.Empty(LecteurRadeon.Lire(jeu.Substring(0, jeu.Length - 1)));
        Assert.Empty(LecteurRadeon.Lire("""[null,{"title":3,"path":[],"framegen_enabled":true},{"title":"X","framegen_enabled":{},"upscaling_enabled":2}]"""));
        Assert.Empty(LecteurRadeon.Lire(string.Concat(Enumerable.Repeat("{\"a\":", 5000)) + "1" + new string('}', 5000)));
    }

    [Fact] public void RadeonGardeLesDeuxOptionsRangeesSeparement()
    {
        var p = LecteurRadeon.Lire("""{"title":"Jeu","afmf":{"framegen_enabled":true},"rsr":{"upscaling_enabled":false}}""");
        Assert.Equal(new ProfilRadeon("Jeu", null, true, false), Assert.Single(p));
    }

    [Fact] public void RadeonGardeDeuxJeuxDontLeProgrammeALeMemeNom()
    {
        var p = LecteurRadeon.Lire("""[{"title":"Jeu A","exe_path":"D:\\A\\Game.exe","framegen_enabled":true},{"title":"Jeu B","exe_path":"D:\\B\\Game.exe","framegen_enabled":false}]""");
        Assert.Equal(["Jeu A", "Jeu B"], p.Select(x => x.Jeu));
    }

    // ---------------------------------------------------------------- Processus

    [Theory]
    [InlineData("LSASS.EXE", @"D:\x\lsass.exe", true)]
    [InlineData("MONJEU", @"D:\Perso\MONJEU.EXE", true)]
    [InlineData("truc", @"c:\WINDOWS\truc.exe", true)]
    [InlineData("truc", @"C:\WindowsApps\truc.exe", false)]
    [InlineData("truc", "", true)]
    public void ProtectionSansTenirCompteDeLaCasse(string nom, string chemin, bool attendu) =>
        Assert.Equal(attendu, Processus.EstProtege(nom, chemin, @"C:\Windows\", ["MonJeu.Exe"]));

    /// <summary>En turc, « I » en minuscule n'est pas « i » : un classique qui casse les comparaisons.</summary>
    [Fact] public void WindowsEnTurcNeChangeRien()
    {
        var avant = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new("tr-TR");
            Assert.True(Processus.EstProtege("WINLOGON", @"D:\x.exe", null));
            Assert.True(Processus.EstProtege("FACEITCLIENT", @"D:\x.exe", null));
            Assert.True(Processus.NestPasUnJeu("DISCORD.EXE"));
            Assert.False(Assert.Single(LecteurRadeon.Lire("""{"TITLE":"J","FRAMEGEN_ENABLED":"DISABLED"}""")).GenerationImages);
        }
        finally { CultureInfo.CurrentCulture = avant; }
    }

    // ---------------------------------------------------------------- Magasin

    [Fact] public void LesReglagesDeLa020SontGardes() => AvecDossier((d, m) =>
    {
        File.WriteAllText(Path.Combine(d, "reglages.json"), """{"ObjectifFps":144,"MesurerFpsAuDemarrage":true,"Jeux":["a.exe"],"PasDesJeux":["b.exe"],"CleInconnue":{"x":1}}""");
        var r = m.Reglages();
        Assert.Equal((144, true, false, false), (r.ObjectifFps, r.MesurerFpsAuDemarrage, r.ModePerformances, r.ChercherMaj));
        Assert.Equal(["a.exe", "b.exe"], r.Jeux.Concat(r.PasDesJeux));
        Assert.Empty(r.AFermer);
        Assert.Equal(default, r.DerniereRechercheUtc);
    });

    [Fact] public void DesReglagesAbimesRedonnentLesValeursDeDepart() => AvecDossier((d, m) =>
    {
        foreach (var j in new[] { "", "null", "[]", "3", "\0\0\0\0", "{\"ObjectifFps\":14", "{\"ObjectifFps\":99999999999}", "{\"ObjectifFps\":-60}", "{\"Jeux\":null}", "{\"AFermer\":\"a.exe\"}", "{\"DerniereRechercheUtc\":\"hier\"}", "{\"ModePerformances\":null}" })
        {
            File.WriteAllText(Path.Combine(d, "reglages.json"), j);
            Assert.Equal((60, false, 0), (m.Reglages().ObjectifFps, m.Reglages().ModePerformances, m.Reglages().Jeux.Count));
        }
        // Un reste d'écriture coupée ne doit pas bloquer la suivante.
        File.WriteAllText(Path.Combine(d, "reglages.json.tmp"), "{ coup");
        m.Enregistrer(new Reglages { ObjectifFps = 75 });
        Assert.Equal(75, m.Reglages().ObjectifFps);
    });

    [Fact] public void UnTrouDansLaListeDesJeuxNeFaitPasPlanterLaProtection() => AvecDossier((d, m) =>
    {
        File.WriteAllText(Path.Combine(d, "reglages.json"), """{"ObjectifFps":60,"Jeux":[null,"a.exe"]}""");
        Assert.False(Processus.EstProtege("spotify", @"C:\x\spotify.exe", @"C:\Windows", m.Reglages().Jeux));
    });

    [Fact] public void DatesExtremesEtValeursImpossiblesSurviventAuDisque() => AvecDossier((_, m) =>
    {
        foreach (var date in new[] { DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc), new(2024, 2, 29, 23, 59, 59, DateTimeKind.Utc), DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc) })
            m.Enregistrer(new TestEnregistre { DateUtc = date, Jeu = "Éà \"日本\" \0", Stats = new() { Nombre = 1, FpsMoyen = double.NaN, PireMs = double.PositiveInfinity } });
        var l = m.Tests();
        Assert.Equal([9999, 2024, 1], l.Select(t => t.DateUtc.Year));
        Assert.All(l, t => Assert.Equal(("Éà \"日本\" \0", double.NaN, double.PositiveInfinity), (t.Jeu, t.Stats.FpsMoyen, t.Stats.PireMs)));
    });

    [Theory]
    [InlineData("\"Executable\":null")]
    [InlineData("\"Diagnostic\":{}")]
    [InlineData("\"Diagnostic\":{\"Principal\":{\"Preuves\":null},\"Autres\":[]}")]
    public void UnTestATrousEstIgnoreOuUtilisable(string trou) => AvecDossier((d, m) =>
    {
        var id = Guid.NewGuid().ToString("N");
        File.WriteAllText(FichierTest(d, id), $$"""{"Id":"{{id}}","DateUtc":"2026-01-01T00:00:00Z","Stats":{"Nombre":10},{{trou}}}""");
        foreach (var t in m.Tests())
        {
            Assert.NotNull(t.Executable);
            Assert.Equal(Resultat.Pareil, Comparaison.Entre(t, t).Resultat);
            if (t.Diagnostic is { } g) Assert.NotNull(g.Principal.Preuves);
        }
    });

    /// <summary>Sinon il porte la date du moment, reste en tête de liste et ne s'efface jamais.</summary>
    [Fact] public void UnFichierSansIdentifiantNEstPasUnTest() => AvecDossier((d, m) =>
    {
        File.WriteAllText(FichierTest(d), "{}");
        Assert.Empty(m.Tests());
    });

    [Fact] public void LeDossierDesTestsEffaceNeFaitRienPlanter() => AvecDossier((d, m) =>
    {
        Directory.Delete(Path.Combine(d, "tests"));
        Assert.Empty(m.Tests());
        m.Enregistrer(new TestEnregistre { Jeu = "A" });
        Assert.Single(m.Tests());
    });

    // ---------------------------------------------------------------- Automate

    /// <summary>Joue 500 parties au hasard, horloge folle comprise. Rien ne doit rester allumé une fois le jeu fermé.</summary>
    [Fact] public void CeQuiEstPrepareEstToujoursRemis()
    {
        for (var graine = 0; graine < 500; graine++)
        {
            var alea = new Random(graine);
            var a = new Automate();
            var (ms, jeu, allume, tests) = (0.0, 0, false, 0);
            for (var i = 0; i < 400; i++)
            {
                if (alea.Next(60) == 0) jeu = alea.Next(3);
                ms += alea.Next(40) switch { 0 => -5000, 1 => 3_600_000, 2 => 0, _ => 1000 };
                foreach (var o in a.Tour(i == 399 ? 0 : jeu, alea.Next(8) > 0, true, alea.Next(90) == 0, true, ms))
                    switch (o)
                    {
                        case Ordre.FermerApplis: break;
                        case Ordre.Performances: Assert.True(!allume); allume = true; break;
                        case Ordre.Remettre: Assert.True(allume); allume = false; tests = 0; break;
                        default: Assert.Equal(1, ++tests); break;
                    }
            }
            Assert.False(allume, $"Graine {graine} : préparé, jamais remis.");
        }
    }

    [Fact] public void UnReglageChangeNeFaitPasOublierDeRemettre()
    {
        var a = new Automate();
        for (var s = 0; s <= 10; s++) a.Tour(7, true, false, false, false, s * 1000);
        a.RefermerApplis(); // le joueur change un réglage dans Fluide, puis ferme son jeu sans y revenir
        Assert.Equal([Ordre.Remettre], a.Tour(0, false, false, false, false, 12_000));
    }

    [Fact] public void UneHorlogeQuiReculeNeFaitNiPerdreNiGagnerDuTemps()
    {
        var a = new Automate();
        double[] horloge = [100_000, 101_000, 102_000, 103_000, 104_000, 105_000, 1_000, 2_000, 3_000, 4_000, 5_000];
        Assert.All(horloge, ms => Assert.Empty(a.Tour(7, true, false, false, false, ms))); // 5 s + 4 s
        Assert.Equal([Ordre.Performances, Ordre.FermerApplis], a.Tour(7, true, false, false, false, 6_000));
    }

    // ---------------------------------------------------------------- Mise à jour

    private static string Publication(string tag, string taille = "1700000", string? nom = null) =>
        $$"""{"tag_name":{{tag}},"assets":[{"name":{{nom ?? "\"Fluide-Installation-0.4.0.exe\""}},"size":{{taille}},"browser_download_url":"https://github.com/{{MiseAJour.Depot}}/releases/download/{{tag.Trim('"')}}/Fluide-Installation-0.4.0.exe","digest":"sha256:{{new string('0', 64)}}"}]}""";

    [Theory]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    [InlineData("1", true)]
    [InlineData("104857600", true)]
    [InlineData("104857601", false)]
    [InlineData("99999999999999999999999", false)]
    [InlineData("1e400", false)]
    [InlineData("\"gros\"", false)]
    [InlineData("null", false)]
    [InlineData("{}", false)]
    public void TailleDeLaMiseAJour(string taille, bool acceptee) => Assert.Equal(acceptee, MiseAJour.Lire(Publication("\"v0.4.0\"", taille)) is not null);

    [Fact] public void UneReponseDeformeeEstRefuseeSansPlanter()
    {
        foreach (var j in new[] { "null", "3", Publication("null"), Publication("4"), Publication("[]"), Publication("\"v0.4\""), Publication("\"v0.4.0.0\""), Publication("\"v0.4.0-beta\""), Publication("\"v0.4.99999999999\""),
            Publication("\"v0.4.0\"", nom: "{}"), Publication("\"v0.4.0\"").Replace("[{", "{\"x\":{").Replace("}]", "}}"), Publication("\"v0.4.0\"").Replace("{\"tag", "{\"draft\":[],\"tag"), string.Concat(Enumerable.Repeat("[", 5000)) })
            Assert.Null(MiseAJour.Lire(j));
    }

}
