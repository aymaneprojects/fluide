using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Faux jeu Direct3D 11 : affiche des images à une cadence connue, avec des saccades voulues.
// Usage : FauxJeu <ms par image> <une saccade toutes les N images> <secondes> <fichier de sortie>
// Il écrit l'instant réel de chaque image, pour comparer avec ce que mesure Fluide.
static unsafe class Programme
{
    [StructLayout(LayoutKind.Sequential)]
    struct Chaine
    {
        public uint Largeur, Hauteur, FreqNum, FreqDen, Format, Balayage, Echelle, Echantillons, Qualite, Usage, Tampons;
        public IntPtr Fenetre;
        public int Fenetree;
        public uint Effet, Drapeaux;
    }

    [DllImport("d3d11.dll")]
    static extern int D3D11CreateDeviceAndSwapChain(IntPtr a, int type, IntPtr m, uint f, IntPtr n, uint nn, uint sdk, ref Chaine c, out IntPtr chaine, out IntPtr app, out int niveau, out IntPtr ctx);

    [STAThread]
    static int Main(string[] a)
    {
        // « FauxJeu fenetre » : une simple appli, pour essayer la fermeture automatique.
        if (a[0] == "fenetre") { Application.Run(new Form { Text = "Appli d'essai" }); return 0; }
        double ms = double.Parse(a[0], CultureInfo.InvariantCulture);
        int chaque = int.Parse(a[1]);
        double secondes = double.Parse(a[2], CultureInfo.InvariantCulture);
        var f = new Form { Text = "Faux jeu", FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, Bounds = Screen.PrimaryScreen!.Bounds, TopMost = true, BackColor = Color.Black };
        f.Show();
        f.Activate();
        var d = new Chaine { Largeur = 320, Hauteur = 240, Format = 28, Echantillons = 1, Usage = 0x20, Tampons = 2, Fenetre = f.Handle, Fenetree = 1, Effet = 4 };
        int hr = -1;
        IntPtr chaine = IntPtr.Zero;
        foreach (var type in new[] { 1, 5 }) // carte réelle, sinon rendu logiciel WARP
            if ((hr = D3D11CreateDeviceAndSwapChain(IntPtr.Zero, type, IntPtr.Zero, 0, IntPtr.Zero, 0, 7, ref d, out chaine, out _, out _, out _)) == 0) break;
        if (hr != 0) { File.WriteAllText(a[3], "erreur " + hr.ToString("x")); return 1; }
        var present = (delegate* unmanaged[Stdcall]<IntPtr, uint, uint, int>)(*(void***)chaine)[8];

        var temps = new List<long>();
        long debut = Stopwatch.GetTimestamp(), prochain = debut;
        for (long i = 1; Stopwatch.GetTimestamp() - debut < secondes * Stopwatch.Frequency; i++)
        {
            temps.Add(Stopwatch.GetTimestamp());
            present(chaine, 0, 0);
            Application.DoEvents();
            prochain = temps[temps.Count - 1] + (long)((chaque > 0 && i % chaque == 0 ? 60 : ms) * Stopwatch.Frequency / 1000);
            while (prochain - Stopwatch.GetTimestamp() > Stopwatch.Frequency / 400) System.Threading.Thread.Sleep(1);
            while (Stopwatch.GetTimestamp() < prochain) { }
        }
        File.WriteAllLines(a[3], temps.ConvertAll(t => (t * 1000.0 / Stopwatch.Frequency).ToString("R", CultureInfo.InvariantCulture)).ToArray());
        return 0;
    }
}
