using System.Media;

namespace Fluide.App;

/// <summary>Petits sons fabriqués en mémoire : montant au début, descendant à la fin.</summary>
internal static class Son
{
    public static void Debut() => Jouer(523, 784);
    public static void Fin() => Jouer(784, 659, 523);
    public static void Refus() => Jouer(262);

    private static void Jouer(params int[] notes)
    {
        const int hz = 22050, duree = hz / 7;
        var s = new MemoryStream();
        var w = new BinaryWriter(s);
        var taille = notes.Length * duree * 2;
        w.Write("RIFF".ToCharArray()); w.Write(36 + taille); w.Write("WAVEfmt ".ToCharArray()); w.Write(16);
        w.Write((short)1); w.Write((short)1); w.Write(hz); w.Write(hz * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data".ToCharArray()); w.Write(taille);
        foreach (var f in notes)
            for (var i = 0; i < duree; i++)
            {
                var enveloppe = Math.Min(1, Math.Min(i, duree - i) / 400.0);
                w.Write((short)(9000 * enveloppe * Math.Sin(2 * Math.PI * f * i / hz)));
            }
        s.Position = 0;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            try { using var p = new SoundPlayer(s); p.PlaySync(); }
            catch (Exception e) when (e is InvalidOperationException or IOException) { } // pas de carte son
        });
    }
}
