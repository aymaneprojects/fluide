namespace Fluide.Core;

public enum Resultat { Pire, Pareil, Mieux }

public sealed record Comparaison(Resultat Resultat, string Titre, string Detail)
{
    /// <summary>Le 1 % bas et les saccades passent avant la moyenne.</summary>
    public static Comparaison Entre(TestEnregistre avant, TestEnregistre apres)
    {
        StatsImages a = avant.Stats, b = apres.Stats;
        if (!string.Equals(avant.Executable, apres.Executable, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Les deux tests ne portent pas sur le même jeu.");
        if (Manque(avant) || Manque(apres))
            return new(Resultat.Pareil, "On ne peut pas comparer.", "Un des deux tests manque de données.");

        var moyenne = Sens(a.FpsMoyen, b.FpsMoyen, .05, 2);
        // Des événements rares varient tout seuls d'un test à l'autre, d'environ la racine de leur nombre. Le facteur 2 est une estimation.
        var hasard = 2 * Math.Sqrt(a.Saccades + b.Saccades) * 60 / Math.Min(a.DureeSecondes, b.DureeSecondes);
        var saccades = -Sens(a.SaccadesParMinute, b.SaccadesParMinute, .30, Math.Max(5, hasard));
        // Le 1 % bas bascule d'un coup quand les saccades passent sous 1 % des images : seul, il ne prouve rien.
        var bas = Sens(a.UnPourcentBas, b.UnPourcentBas, .10, 3);
        if (bas != moyenne && bas != saccades) bas = 0;
        var score = 2 * bas + 2 * saccades + moyenne;
        var detail = $"1 % bas : {a.UnPourcentBas:0} → {b.UnPourcentBas:0} FPS. Saccades par minute : {a.SaccadesParMinute:0} → {b.SaccadesParMinute:0}.";
        return score >= 2 ? new(Resultat.Mieux, "C'est mieux.", detail)
            : score <= -2 ? new(Resultat.Pire, "C'est pire.", detail)
            : new(Resultat.Pareil, "C'est pareil.", detail + " La différence est trop faible ou trop mélangée pour conclure.");
    }

    private static bool Manque(TestEnregistre t) => t.Stats.Nombre == 0 || t.Diagnostic?.Principal.Cause == Cause.DonneesInsuffisantes;

    private static int Sens(double a, double b, double relatif, double absolu)
    {
        var d = b - a;
        return Math.Abs(d) >= absolu && Math.Abs(d) >= relatif * a ? Math.Sign(d) : 0;
    }
}
