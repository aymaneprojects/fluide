namespace Fluide.Core;

public enum Ordre { Performances, FermerApplis, Tester, Remettre }

/// <summary>
/// Décide quand agir pendant une partie. Ne fait rien lui-même : il donne des ordres.
/// Le temps ne compte que quand le jeu est devant, pour ne pas réagir à un programme ouvert par erreur.
/// </summary>
public sealed class Automate
{
    public const double AvantPreparation = 10, AvantTest = 120, AbsenceMax = 300;
    private readonly HashSet<int> _fermees = new(), _testes = new();
    private int _jeu;
    private double _devant, _absent;
    private double? _dernier;
    private bool _performances;

    /// <param name="jeu">Numéro du processus d'un jeu dont on est sûr, 0 sinon.</param>
    /// <param name="ms">Horloge en millisecondes.</param>
    public IReadOnlyList<Ordre> Tour(int jeu, bool devant, bool fpsActifs, bool testEnCours, bool testAuto, double ms)
    {
        var ordres = new List<Ordre>();
        if (jeu != _jeu)
        {
            Remettre(ordres);
            (_jeu, _devant, _absent, _dernier) = (jeu, 0, 0, null);
        }
        // Un trou de plus de 3 s est une mise en veille, pas du temps de jeu.
        var ecart = _dernier is { } d && ms - d is > 0 and < 3000 ? (ms - d) / 1000 : 0;
        _dernier = ms;
        if (jeu == 0) return ordres;
        if (testEnCours) _testes.Add(jeu);
        if (!devant)
        {
            // Jeu réduit et oublié : le PC n'a pas à rester à fond toute la nuit.
            if ((_absent += ecart) >= AbsenceMax) { Remettre(ordres); _devant = 0; }
            return ordres;
        }
        _absent = 0;
        _devant += ecart;
        if (_devant < AvantPreparation) return ordres;
        if (!_performances) { _performances = true; ordres.Add(Ordre.Performances); }
        // Une seule fois par partie : une appli rouverte exprès n'est pas refermée. Jamais pendant un test, qu'elle fausserait.
        if (!testEnCours && _fermees.Add(jeu)) ordres.Add(Ordre.FermerApplis);
        if (testAuto && fpsActifs && _devant >= AvantTest && _testes.Add(jeu)) ordres.Add(Ordre.Tester);
        return ordres;
    }

    private void Remettre(List<Ordre> ordres)
    {
        if (_performances) ordres.Add(Ordre.Remettre);
        _performances = false;
    }

    /// <summary>Le joueur a changé ses applis à fermer : on refait un passage. Le retour du mode performances reste dû.</summary>
    public void RefermerApplis() => _fermees.Clear();

    /// <summary>Le joueur vient d'allumer le mode performances : on le redemande.</summary>
    public void RedemanderPerformances() => _performances = false;
}

/// <summary>Plans d'alimentation de Windows.</summary>
public static class Alimentation
{
    public static readonly Guid Economie = new("a1841308-3541-4fab-bc81-f71556f20b4a");
    public static readonly Guid Normal = new("381b4222-f694-41f0-9685-ff5bb260df2e");
    public static readonly Guid Performances = new("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");

    /// <summary>On ne quitte que les deux plans de base. Un plan du fabricant ou du joueur est un choix : on le garde.</summary>
    public static bool PeutPasser(Guid actuel, bool surBatterie) => !surBatterie && (actuel == Economie || actuel == Normal);

    /// <summary>On ne remet l'ancien plan que si le nôtre est encore là : sinon, le joueur a choisi entre-temps.</summary>
    public static bool FautRemettre(Guid actuel) => actuel == Performances;
}
