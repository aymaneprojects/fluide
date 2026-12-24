using System.Globalization;

namespace Fluide.Core;

public sealed class Moteur
{
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");
    private readonly Regles _r;
    public Moteur(Regles? regles = null) => _r = regles ?? Regles.ParDefaut;

    private static string N(double v) => Math.Round(v).ToString("0", Fr);

    /// <param name="dureeMinimum">Plus courte pour l'affichage en direct que pour un vrai test.</param>
    public Diagnostic Analyser(Mesures m, double? dureeMinimum = null)
    {
        var min = dureeMinimum ?? _r.DureeMinimumSecondes;
        var s = StatsImages.Calculer(m.Images, _r);
        var imagesMin = _r.ImagesMinimum * min / _r.DureeMinimumSecondes;
        if (s.DureeSecondes < min || s.Nombre < imagesMin) return new(Insuffisant(s, min), Array.Empty<Verdict>());

        var plancher = m.ObjectifFps * (1 - _r.ObjectifTolerancePourcent / 100);
        // La moyenne peut être gonflée par un menu : la cadence habituelle doit aussi atteindre l'objectif.
        var habituel = s.MedianeMs > 0 ? 1000 / s.MedianeMs : 0;
        var fpsBas = s.FpsMoyen < plancher || habituel < plancher;
        var lenteur = s.FpsMoyen < plancher ? $"{N(s.FpsMoyen)} FPS en moyenne pour un objectif de {m.ObjectifFps}" : $"{N(habituel)} FPS la plupart du temps pour un objectif de {m.ObjectifFps}";
        var saccades = s.SaccadesParMinute >= _r.SaccadesParMinuteBeaucoup;
        var probleme = fpsBas || saccades;

        var carte = Serie(m, x => x.Carte);
        var coeur = Serie(m, x => x.CoeurMax);
        var total = Serie(m, x => x.ProcesseurTotal);
        var vram = Serie(m, x => x.VramPourcent);
        var ram = Serie(m, x => x.RamPourcent);

        var trouves = new List<Verdict>();
        var symptome = saccades ? Saccades(s) : lenteur;

        if (saccades && vram.Typique >= _r.VramPourcent)
            trouves.Add(new()
            {
                Cause = Cause.MemoireVideo, Titre = "La mémoire de ta carte graphique est pleine.",
                Resume = "Le jeu doit sans cesse décharger et recharger des images.",
                Confiance = Niveau(vram, x => x >= _r.VramPourcent),
                Preuves = [$"Mémoire vidéo utilisée à {N(vram.Typique!.Value)} %", Saccades(s)],
                Actions = ["Baisse la qualité des textures d'un cran.", "Si ça ne suffit pas, baisse la résolution de rendu (ou « échelle de résolution »). L'image sera un peu moins nette.", "Refais le test pour vérifier."],
            });

        if (saccades && ram.Typique >= _r.RamPourcent)
        {
            var lourde = m.Applis.OrderByDescending(a => a.RamMo).FirstOrDefault();
            trouves.Add(new()
            {
                Cause = Cause.Ram, Titre = "La RAM de ton PC est pleine.",
                Resume = "Windows utilise le disque à la place, et c'est beaucoup plus lent.",
                Confiance = Niveau(ram, x => x >= _r.RamPourcent),
                Preuves = [$"RAM utilisée à {N(ram.Typique!.Value)} %", Saccades(s)],
                Actions = [lourde is null ? "Ferme les applis dont tu n'as pas besoin." : $"Ferme {lourde.Nom}, qui prend {N(lourde.RamMo)} Mo.",
                    "Redémarre ton PC si tu ne l'as pas fait depuis longtemps.", "Refais le test. Ajouter de la RAM vient seulement en dernier."],
            });
        }

        // Une limite volontaire donne des images très régulières. Un cœur à fond peut faire pareil : sans V-Sync, on n'accuse pas un réglage.
        var coeurPlein = coeur.Typique >= _r.CoeurPourcent;
        var regulier = habituel < plancher && s.Regularite >= _r.RegulariteMinimum && !(carte.Typique >= _r.CartePourcent)
            && (m.SynchroVerticale == true || !(coeurPlein || total.Typique >= _r.ProcesseurTotalPourcent));
        var connue = regulier ? CadenceConnue(habituel, m.FrequenceEcran) : null;
        // Cadence inhabituelle (72, 90, 120…) : seulement si la carte a clairement de la marge, et sans être aussi sûr.
        var limite = connue ?? (regulier && carte.Typique < _r.CarteLibrePourcent ? (int)Math.Round(habituel) : (int?)null);
        if (limite is { } l)
            trouves.Add(new()
            {
                Cause = Cause.FpsLimites, Titre = connue is null ? $"Tes FPS sont sans doute limités à {l}." : $"Tes FPS sont bloqués à {l}.",
                Resume = "Ton PC peut sans doute faire mieux, mais un réglage l'en empêche.",
                Confiance = connue is not null && carte.Typique < _r.CarteLibrePourcent ? Confiance.Elevee : Confiance.Moyenne,
                Preuves = Liste($"{N(s.Regularite * 100)} % des images ont presque la même durée", lenteur,
                    carte.Typique is { } c0 ? UsageCarte(c0) : null,
                    m.SynchroVerticale == true ? "La synchro verticale est activée dans le jeu" : null),
                Actions = ["Cherche une limite de FPS dans les réglages du jeu.",
                    m.SynchroVerticale == true ? "Désactive la synchro verticale (V-Sync)." : "Regarde si la synchro verticale (V-Sync) est activée.",
                    "Vérifie aussi la limite dans le logiciel de ta carte graphique."],
            });

        if (probleme && carte.Typique >= _r.CartePourcent)
            trouves.Add(!fpsBas ? new()
            {
                // L'objectif est atteint : la carte à fond est une piste pour les saccades, pas une certitude.
                Cause = Cause.CarteGraphique, Titre = "Ta carte graphique n'a plus de marge.",
                Resume = "Ton objectif est atteint, mais elle est à fond, et ça peut créer des saccades.",
                Confiance = Confiance.Faible,
                Preuves = [$"Carte graphique utilisée à {N(carte.Typique!.Value)} %", symptome],
                Actions = [$"Limite les FPS à {m.ObjectifFps} dans les réglages du jeu.", "Baisse la qualité des ombres si ça ne suffit pas.", "Refais le test pour vérifier."],
            } : new()
            {
                Cause = Cause.CarteGraphique, Titre = "Ta carte graphique est à fond.",
                Resume = "Elle ne peut pas aller plus vite avec ces réglages.",
                Confiance = Niveau(carte, x => x >= _r.CartePourcent),
                Preuves = [$"Carte graphique utilisée à {N(carte.Typique!.Value)} %", lenteur],
                Actions = ["Baisse la qualité des ombres.", "Baisse la résolution de rendu, ou active FSR, DLSS ou XeSS si le jeu le propose.", "Refais le test pour vérifier."],
            });

        if (probleme && limite is null && carte.Typique < _r.CartePourcent && (coeurPlein || total.Typique >= _r.ProcesseurTotalPourcent))
        {
            var noms = m.Applis.Where(a => a.Processeur >= 2).OrderByDescending(a => a.Processeur).Take(2).Select(a => a.Nom).ToList();
            var carteLibre = carte.Typique < _r.CarteLibrePourcent;
            var suite = carteLibre ? "la carte attend." : "et ta carte est déjà bien chargée.";
            trouves.Add(new()
            {
                Cause = Cause.Processeur, Titre = "Ton processeur ralentit le jeu.",
                Resume = coeurPlein ? $"Un cœur est à {N(coeur.Typique!.Value)} %, {suite}" : $"Il est presque à fond, {suite}",
                Confiance = !carteLibre ? Confiance.Faible : coeurPlein ? Niveau(coeur, x => x >= _r.CoeurPourcent) : Niveau(total, x => x >= _r.ProcesseurTotalPourcent),
                Preuves = Liste(UsageCarte(carte.Typique!.Value),
                    coeurPlein ? $"Un cœur du processeur est à {N(coeur.Typique!.Value)} %" : $"Processeur utilisé à {N(total.Typique!.Value)} % au total", symptome),
                Actions = [noms.Count > 0 ? $"Ferme {string.Join(" et ", noms)}, puis relance le test." : "Ferme les applis en fond, puis relance le test.",
                    "Baisse la distance d'affichage et la densité de foule.", "Refais le test pour vérifier."],
            });
        }

        // Cadence habituelle bonne, moyenne basse : le jeu n'a ralenti qu'une partie du temps.
        if (!saccades && fpsBas && habituel >= plancher && trouves.Count == 0)
            trouves.Add(new()
            {
                Cause = Cause.SansCauseClaire, Titre = "Le jeu a ralenti seulement par moments.", Confiance = Confiance.Faible,
                Resume = "C'est peut-être un chargement, ou un passage plus lourd.",
                Preuves = [$"{N(habituel)} FPS la plupart du temps, pour un objectif de {m.ObjectifFps}", $"{N(s.FpsMoyen)} FPS en moyenne, à cause des passages lents"],
                Actions = ["Refais le test en pleine partie, sans écran de chargement.", "Si ça ralentit toujours au même endroit, fais le test à cet endroit."],
            });

        if (probleme && trouves.Count == 0) trouves.Add(SansCause(saccades, symptome, carte.Typique, coeur.Typique, vram.Typique, ram.Typique));
        // Le réseau n'explique ni des images en retard ni des FPS trop bas : il passe alors en second.
        if (Reseau(m) is { } reseau) trouves.Add(reseau);
        if (trouves.Count == 0) trouves.Add(ToutVaBien(s, m));

        // Plusieurs causes en même temps : on est moins sûr de la première.
        if (trouves.Count(v => v.Cause != Cause.Reseau) > 1 && trouves[0].Confiance == Confiance.Elevee)
            trouves[0] = trouves[0] with { Confiance = Confiance.Moyenne };
        return new(trouves[0], trouves.Skip(1).ToList());
    }

    private Verdict? Reseau(Mesures m)
    {
        var net = StatsReseau.Calculer(m.Releves.Select(x => x.Internet));
        if (net is null || net.Envois < 5) return null;
        bool Mauvais(StatsReseau x) => x.VariationMs > _r.ReseauVariationMs
            || (x.PertesPourcent >= _r.ReseauPertesPourcent && x.PertesPourcent * x.Envois / 100 >= _r.ReseauPertesMinimum - 0.01);
        if (!Mauvais(net)) return null;
        var box = StatsReseau.Calculer(m.Releves.Select(x => x.Box));
        var chezToi = box is not null && Mauvais(box);
        return new()
        {
            Cause = Cause.Reseau,
            Titre = "Ta connexion est instable.",
            Resume = chezToi ? "Le problème est entre ton PC et ta box." : box is null ? "On n'a pas pu tester ta box séparément." : "Ta box répond bien : le problème est après elle.",
            Confiance = net.Envois < 30 ? Confiance.Faible : box is null ? Confiance.Moyenne : Confiance.Elevee,
            Preuves = Liste($"{net.PertesPourcent.ToString("0.#", Fr)} % des signaux envoyés vers internet sont restés sans réponse", $"Le ping varie de {N(net.VariationMs)} ms",
                chezToi ? "Ta box répond déjà mal" : null, "Mesuré vers internet, pas vers le serveur du jeu"),
            Actions = box is null || chezToi
                ? ["Branche ton PC à la box avec un câble Ethernet.", "Sinon, rapproche-toi de la box et passe en Wi-Fi 5 GHz.", "Arrête les téléchargements en cours, puis refais le test."]
                : ["Arrête les téléchargements et les vidéos en cours chez toi.", "Redémarre ta box.", "Si ça continue, contacte ton fournisseur internet."],
        };
    }

    private static Verdict Insuffisant(StatsImages s, double min) => new()
    {
        Cause = Cause.DonneesInsuffisantes, Titre = "Il manque des données pour conclure.", Confiance = Confiance.Faible,
        Resume = "On préfère ne rien dire plutôt que d'inventer une réponse.",
        Preuves = [$"{N(s.DureeSecondes)} s de jeu mesurées, il en faut au moins {N(min)}"],
        Actions = ["Relance le test et reste dans le jeu jusqu'au deuxième son."],
    };

    private string UsageCarte(double v) => v < _r.CarteLibrePourcent ? $"Ta carte graphique n'est utilisée qu'à {N(v)} %" : $"Carte graphique utilisée à {N(v)} %";

    private Verdict SansCause(bool saccades, string symptome, double? carte, double? coeur, double? vram, double? ram)
    {
        var mesureManquante = carte is null || coeur is null;
        // On ne dit « rien vu à fond » que si c'est vrai.
        var haut = Liste(carte >= _r.CarteLibrePourcent ? $"carte graphique à {N(carte.Value)} %" : null, vram >= _r.VramPourcent ? $"mémoire vidéo à {N(vram.Value)} %" : null, ram >= _r.RamPourcent ? $"RAM à {N(ram.Value)} %" : null,
            coeur >= _r.CoeurPourcent ? $"un cœur du processeur à {N(coeur.Value)} %" : null);
        return new()
        {
            Cause = Cause.SansCauseClaire, Confiance = Confiance.Faible,
            Titre = saccades ? "Le jeu saccade, mais on n'est pas sûr de la raison." : "Le jeu est trop lent, mais on n'est pas sûr de la raison.",
            Resume = mesureManquante ? "Certaines mesures manquent sur ce PC." : haut.Count > 0 ? "On a une piste, mais elle ne suffit pas à l'expliquer." : "On n'a rien vu à fond. Ça peut venir du jeu lui-même.",
            Preuves = [symptome,
                haut.Count > 0 ? "À surveiller : " + string.Join(", ", haut) : mesureManquante ? "Carte ou processeur non mesuré" : $"Carte graphique à {N(carte!.Value)} %, cœur le plus chargé à {N(coeur!.Value)} %"],
            Actions = ["Ferme les applis en fond, puis refais le test.", "Désactive les options de ta carte graphique (génération d'images, anti-lag), puis refais le test.",
                "Vérifie si d'autres joueurs ont le même souci : ça peut venir du jeu."],
        };
    }

    private static Verdict ToutVaBien(StatsImages s, Mesures m) => new()
    {
        // Peu de saccades, mais chacune peut être longue : on ne dit « fluide » que s'il n'y en a aucune.
        Cause = Cause.ToutVaBien, Titre = s.Saccades == 0 ? "Tout va bien." : "Objectif atteint, avec quelques accrocs.",
        Resume = s.Saccades == 0 ? "Le jeu est fluide et ton objectif est atteint." : $"L'image la plus longue est restée {N(s.PireMs)} ms à l'écran.",
        Confiance = s.DureeSecondes >= 45 && s.Saccades == 0 ? Confiance.Elevee : Confiance.Moyenne,
        Preuves = [$"{N(s.FpsMoyen)} FPS en moyenne pour un objectif de {m.ObjectifFps}", Saccades(s)],
    };

    private static string Saccades(StatsImages s) =>
        s.Saccades == 0 ? $"Aucune saccade en {N(s.DureeSecondes)} secondes" : $"{s.Saccades} saccade{(s.Saccades > 1 ? "s" : "")} en {N(s.DureeSecondes)} secondes";

    private int? CadenceConnue(double fps, double? ecran)
    {
        foreach (var c in new[] { ecran ?? 0, 30, 60 })
            if (c > 0 && Math.Abs(fps - c) <= c * _r.LimiteFpsTolerancePourcent / 100) return (int)Math.Round(c);
        return null;
    }

    private static IReadOnlyList<string> Liste(params string?[] l) => l.Where(x => x is not null).Select(x => x!).ToList();

    private sealed record SerieMesure(double? Typique, IReadOnlyList<double> Valeurs);

    private static SerieMesure Serie(Mesures m, Func<Releve, double?> f)
    {
        var l = m.Releves.Select(f).Where(x => x is >= 0 and < double.PositiveInfinity).Select(x => x!.Value).ToList();
        // La médiane : quelques secondes de chargement ne changent pas le portrait de la partie.
        return new(l.Count == 0 ? null : StatsImages.Centile(l.OrderBy(x => x).ToArray(), 50), l);
    }

    /// <summary>Confiance selon la part du temps où la condition est vraie, et le nombre de relevés.</summary>
    private static Confiance Niveau(SerieMesure s, Func<double, bool> condition)
    {
        var part = (double)s.Valeurs.Count(condition) / s.Valeurs.Count;
        if (s.Valeurs.Count < 10) return Confiance.Faible;
        return part >= .75 && s.Valeurs.Count >= 30 ? Confiance.Elevee : part >= .5 ? Confiance.Moyenne : Confiance.Faible;
    }
}
