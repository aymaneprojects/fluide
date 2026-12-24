using System.Runtime.InteropServices;
using System.Text;

namespace Fluide.App.Mesure;

/// <summary>Appels Windows. Aucun droit de lecture mémoire, aucun hook, aucune injection.</summary>
internal static class Natif
{
    /// <summary>Le droit minimal : nom, heure et code de sortie. Ne permet pas de lire la mémoire.</summary>
    public const uint InfoLimitee = 0x1000;
    public const uint Terminer = 0x0001;

    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int G, H, D, B; }

    [StructLayout(LayoutKind.Sequential)]
    public struct EtatMemoire
    {
        public uint Taille, Charge;
        public ulong Total, Libre, TotalPage, LibrePage, TotalVirtuel, LibreVirtuel, LibreEtendu;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct InfoMoniteur
    {
        public int Taille;
        public Rect Ecran, Travail;
        public uint Drapeaux;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Nom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct ModeEcran
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Nom;
        public ushort VersionSpec, VersionPilote, Taille, Extra;
        public uint Champs;
        public int X, Y;
        public uint Orientation, SortieFixe;
        public short Couleur, Duplex, ResolutionY, Tt, Assemblage;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Formulaire;
        public ushort LogPixels;
        public uint Bits, Largeur, Hauteur, Drapeaux, Frequence;
        public uint IcmMethode, IcmIntention, Media, Trame, R1, R2, PanLargeur, PanHauteur;
    }

    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr f, out int pid);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr f, out Rect r);
    [DllImport("user32.dll")] public static extern IntPtr MonitorFromWindow(IntPtr f, uint d);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool GetMonitorInfo(IntPtr m, ref InfoMoniteur i);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool EnumDisplaySettings(string? ecran, int mode, ref ModeEcran m);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr f, StringBuilder s, int n);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterHotKey(IntPtr f, int id, uint mod, uint touche);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr f, int id);
    [DllImport("shell32.dll")] public static extern int SHQueryUserNotificationState(out int etat);
    [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr f, int a, ref int v, int n);
    [DllImport("kernel32.dll", SetLastError = true)] public static extern IntPtr OpenProcess(uint droits, bool herite, int pid);
    [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern bool QueryFullProcessImageName(IntPtr h, uint f, StringBuilder s, ref int n);
    [DllImport("kernel32.dll")] public static extern bool GetExitCodeProcess(IntPtr h, out uint code);
    [DllImport("kernel32.dll")] public static extern bool GetProcessTimes(IntPtr h, out long creation, out long sortie, out long noyau, out long util);
    [DllImport("kernel32.dll", SetLastError = true)] public static extern bool TerminateProcess(IntPtr h, uint code);
    [DllImport("kernel32.dll")] public static extern bool GlobalMemoryStatusEx(ref EtatMemoire m);
    [DllImport("powrprof.dll")] public static extern uint PowerGetActiveScheme(IntPtr racine, out IntPtr guid);
    [DllImport("powrprof.dll")] public static extern uint PowerSetActiveScheme(IntPtr racine, ref Guid plan);
    [DllImport("powrprof.dll")] public static extern uint PowerGetEffectiveOverlayScheme(out Guid g);
    [DllImport("iphlpapi.dll")] public static extern uint GetBestInterface(uint adresse, out uint index);
    [DllImport("kernel32.dll")] public static extern ulong GetTickCount64();
    [DllImport("kernel32.dll")] public static extern IntPtr LocalFree(IntPtr p);

    public static T? AvecProcessus<T>(int pid, Func<IntPtr, T?> f, uint droits = InfoLimitee)
    {
        var h = OpenProcess(droits, false, pid);
        if (h == IntPtr.Zero) return default;
        try { return f(h); } finally { CloseHandle(h); }
    }

    public static string? Chemin(int pid) => AvecProcessus(pid, CheminDe);

    public static string? CheminDe(IntPtr h)
    {
        var s = new StringBuilder(1024);
        var n = s.Capacity;
        return QueryFullProcessImageName(h, 0, s, ref n) ? s.ToString() : null;
    }

    public static Guid? PlanActif()
    {
        if (PowerGetActiveScheme(IntPtr.Zero, out var p) != 0) return null;
        try { return Marshal.PtrToStructure<Guid>(p); } finally { LocalFree(p); }
    }

    public static bool EstVivant(int pid) => AvecProcessus(pid, h => GetExitCodeProcess(h, out var c) && c == 259);

    /// <summary>Temps processeur consommé et date de création, en unités de 100 ns.</summary>
    public static (long Creation, long Travail)? Temps(int pid) => AvecProcessus<(long, long)?>(pid, h =>
        GetProcessTimes(h, out var c, out _, out var k, out var u) ? (c, k + u) : null);

    public static (double Utilisee, double Totale)? Ram()
    {
        var m = new EtatMemoire { Taille = (uint)Marshal.SizeOf<EtatMemoire>() };
        const double go = 1024.0 * 1024 * 1024;
        return GlobalMemoryStatusEx(ref m) ? ((m.Total - m.Libre) / go, m.Total / go) : null;
    }

    public static ModeEcran? Mode(string? ecran, int index = -1)
    {
        var m = new ModeEcran { Taille = (ushort)Marshal.SizeOf<ModeEcran>() };
        return EnumDisplaySettings(ecran, index, ref m) ? m : null;
    }

    public static IEnumerable<ModeEcran> Modes(string? ecran)
    {
        for (var i = 0; Mode(ecran, i) is { } m; i++) yield return m;
    }

    public static InfoMoniteur? Moniteur(IntPtr fenetre)
    {
        var i = new InfoMoniteur { Taille = Marshal.SizeOf<InfoMoniteur>() };
        return GetMonitorInfo(MonitorFromWindow(fenetre, 2), ref i) ? i : null;
    }

    public static bool EstPleinEcran(IntPtr f)
    {
        var c = new StringBuilder(64);
        GetClassName(f, c, c.Capacity);
        if (c.ToString() is "Progman" or "WorkerW" or "Shell_TrayWnd") return false;
        return Moniteur(f) is { } m && GetWindowRect(f, out var r) && r.G <= m.Ecran.G && r.H <= m.Ecran.H && r.D >= m.Ecran.D && r.B >= m.Ecran.B;
    }

    /// <summary>Vrai seulement pour le plein écran exclusif Direct3D. Nul si Windows ne répond pas.</summary>
    public static bool? PleinEcranExclusif() => SHQueryUserNotificationState(out var e) == 0 ? e == 3 : null;
}
