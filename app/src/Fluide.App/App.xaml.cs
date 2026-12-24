using System.ComponentModel;
using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Windows;
using Fluide.App.Mesure;
using Fluide.App.Ui;
using Fluide.Core;

namespace Fluide.App;

public partial class App : Application
{
    private const string Relance = "--relance";
    private EventWaitHandle? _montrer;
    private Mutex? _unique;
    private Sonde? _sonde;
    private Automatismes? _auto;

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

        if (e.Args.Length >= 4 && e.Args[0] == "--essai-auto")
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            Task.Run(() => Automatismes.Essai(e.Args[1], e.Args[2], e.Args[3])).ContinueWith(t => Dispatcher.Invoke(() => { if (t.Exception is { } x) Journal.Ecrire(x); Shutdown(t.IsFaulted ? 1 : t.Result); }));
            return;
        }

        if (e.Args.Length == 1 && e.Args[0] == Automatismes.RemettreSeul) { ShutdownMode = ShutdownMode.OnExplicitShutdown; new Automatismes().Remettre(); Shutdown(); return; }

        var discret = e.Args.Contains(Automatismes.Discret);
        var relance = e.Args.Length > 0 && e.Args[0] == Relance;
        // Sur un compte Windows sans droits, l'accord vient d'un autre compte : on garde les données du joueur.
        if (relance && e.Args.Length > 1 && Path.IsPathRooted(e.Args[1]) && !e.Args[1].StartsWith(@"\\") && Directory.Exists(e.Args[1])) Journal.Dossier = e.Args[1];
        if (!EtreSeul(relance ? 10_000 : 0)) { if (!discret) MontrerAutre(); Shutdown(); return; }

        // Avec des droits élevés, écrire à travers un lien pourrait toucher un fichier de Windows.
        foreach (var d in new[] { Journal.Dossier, Path.Combine(Journal.Dossier, "tests") })
            if (Directory.Exists(d) && (File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0)
            {
                MessageBox.Show($"Le dossier {d} est un lien vers un autre endroit. Par sécurité, Fluide ne démarre pas. Supprime ce lien, puis réessaie.", "Fluide");
                Shutdown();
                return;
            }
        var magasin = new Magasin(Journal.Dossier);
        var reglages = magasin.Reglages();
        if (reglages.MesurerFpsAuDemarrage && !relance && !discret && !MesureImages.Autorise && RelancerEnAdministrateur()) return;

        _sonde = new(reglages.ObjectifFps, reglages.Jeux, reglages.PasDesJeux, MesureImages.Autorise);
        _auto = new();
        _auto.Remettre(); // si la dernière fois s'est mal terminée
        MainWindow = new Fenetre(magasin, regles, _sonde, _auto);
        // Ouvert avec Windows : réduit dans la barre des tâches, sans demander de droits.
        if (discret) MainWindow.WindowState = WindowState.Minimized;
        MainWindow.Show();
        AttendreRappel();
        _sonde.Demarrer();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _auto?.Remettre(); // d'abord : à l'arrêt de Windows, le temps est compté
        _sonde?.Dispose();
        base.OnExit(e);
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        _auto?.Remettre();
        base.OnSessionEnding(e);
    }

    private bool EtreSeul(int attenteMs)
    {
        var chrono = Stopwatch.StartNew();
        while (true)
        {
            try
            {
                _unique ??= new Mutex(false, @"Local\Fluide.Instance");
                try { return _unique.WaitOne(Math.Max(0, attenteMs - (int)chrono.ElapsedMilliseconds)); }
                catch (AbandonedMutexException) { return true; }
            }
            catch (UnauthorizedAccessException) // l'autre Fluide tourne sous un autre compte ou en administrateur
            {
                if (chrono.ElapsedMilliseconds >= attenteMs) return false;
                Thread.Sleep(200);
            }
        }
    }

    private const string Rappel = @"Local\Fluide.Montrer";

    /// <summary>Un second lancement réveille cette fenêtre, même si elle tourne en administrateur.</summary>
    private void AttendreRappel()
    {
        var droits = new EventWaitHandleSecurity();
        droits.AddAccessRule(new(new SecurityIdentifier(WellKnownSidType.AuthenticatedUserSid, null), EventWaitHandleRights.Modify | EventWaitHandleRights.Synchronize, AccessControlType.Allow));
        using (var moi = WindowsIdentity.GetCurrent()) droits.AddAccessRule(new(moi.User!, EventWaitHandleRights.FullControl, AccessControlType.Allow));
        try { _montrer = new EventWaitHandle(false, EventResetMode.AutoReset, Rappel, out _, droits); }
        catch (UnauthorizedAccessException) { return; }
        ThreadPool.RegisterWaitForSingleObject(_montrer, (_, _) => Dispatcher.BeginInvoke(() =>
        {
            if (MainWindow is not { } f) return;
            if (f.WindowState == WindowState.Minimized) f.WindowState = WindowState.Normal;
            f.Activate();
        }), null, -1, false);
    }

    private static void MontrerAutre()
    {
        try { using var e = EventWaitHandle.OpenExisting(Rappel, EventWaitHandleRights.Modify); e.Set(); }
        catch (Exception x) when (x is WaitHandleCannotBeOpenedException or UnauthorizedAccessException) { }
    }

    /// <summary>Faux si le joueur refuse. Vrai : le nouveau Fluide démarre et celui-ci se ferme.</summary>
    internal bool RelancerEnAdministrateur()
    {
        try
        {
            using var moi = Process.GetCurrentProcess();
            Process.Start(new ProcessStartInfo(moi.MainModule!.FileName, $"{Relance} \"{Journal.Dossier}\"") { UseShellExecute = true, Verb = "runas" })?.Dispose();
            Shutdown();
            return true;
        }
        catch (Win32Exception) { return false; }
    }
}
