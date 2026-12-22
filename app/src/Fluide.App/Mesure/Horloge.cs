using System.Diagnostics;

namespace Fluide.App.Mesure;

/// <summary>Une seule horloge pour les images et le premier plan : le compteur QPC de Windows.</summary>
internal static class Horloge
{
    public static double Ms => EnMs(Stopwatch.GetTimestamp());
    public static double EnMs(long qpc) => qpc * 1000.0 / Stopwatch.Frequency;
}
