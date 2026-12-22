using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using Fluide.App.Mesure;
using Fluide.App.Ui;
using Fluide.Core;

namespace Fluide.App;

public partial class App : Application
{
    private const string Relance = "--relance";
    private Mutex? _unique;
    private Sonde? _sonde;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += (_, x) =>
        {
            Journal.Ecrire(x.Exception);
            x.Handled = MainWindow is { IsLoaded: true };
            if (!x.Handled) MessageBox.Show("Fluide n'a pas pu démarrer. Le détail est dans " + Path.Combine(Journal.Dossier, "erreurs.log"), "Fluide");
        };
        AppDomain.CurrentDomain.UnhandledException += (_, x) => { if (x.ExceptionObject is Exception ex) Journal.Ecrire(ex); };

        var regles = Regles.Lire(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "regles.json"));
        if (e.Args.Length >= 2 && e.Args[0] == "--captures") { ShutdownMode = ShutdownMode.OnExplicitShutdown; Captures.Faire(e.Args[1], regles); Shutdown(); return; }
        if (e.Args.Length >= 2 && e.Args[0] == "--autotest") { ShutdownMode = ShutdownMode.OnExplicitShutdown; Autotest.Lancer(e.Args[1], regles, c => Dispatcher.Invoke(() => Shutdown(c))); return; }

        var relance = e.Args.Contains(Relance);
        if (!EtreSeul(relance ? 10_000 : 0)) { MontrerAutre(); Shutdown(); return; }

        var magasin = new Magasin(Journal.Dossier);
        var reglages = magasin.Reglages();
        if (reglages.MesurerFpsAuDemarrage && !relance && !MesureImages.Autorise && RelancerEnAdministrateur()) return;

        _sonde = new(reglages.ObjectifFps, reglages.Jeux, MesureImages.Autorise);
        MainWindow = new Fenetre(magasin, regles, _sonde);
        MainWindow.Show();
        _sonde.Demarrer();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _sonde?.Dispose();
        base.OnExit(e);
    }

    private bool EtreSeul(int attenteMs)
    {
        try
        {
            _unique = new Mutex(false, @"Local\Fluide.Instance");
            try { return _unique.WaitOne(attenteMs); }
            catch (AbandonedMutexException) { return true; }
        }
        catch (UnauthorizedAccessException) { return false; } // l'autre Fluide tourne en administrateur
    }

    private static void MontrerAutre()
    {
        foreach (var p in Process.GetProcessesByName("Fluide"))
            using (p)
                if (p.Id != Process.GetCurrentProcess().Id && p.MainWindowHandle != IntPtr.Zero) { ShowWindow(p.MainWindowHandle, 9); SetForegroundWindow(p.MainWindowHandle); }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr f);
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr f, int c);

    /// <summary>Faux si le joueur refuse. Vrai : le nouveau Fluide démarre et celui-ci se ferme.</summary>
    internal bool RelancerEnAdministrateur()
    {
        try
        {
            using var moi = Process.GetCurrentProcess();
            Process.Start(new ProcessStartInfo(moi.MainModule!.FileName, Relance) { UseShellExecute = true, Verb = "runas" })?.Dispose();
            Shutdown();
            return true;
        }
        catch (Win32Exception) { return false; }
    }
}
