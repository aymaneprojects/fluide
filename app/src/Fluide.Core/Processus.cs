namespace Fluide.Core;

/// <summary>Ce que Fluide refuse de fermer, et ce qu'il refuse de prendre pour un jeu.</summary>
public static class Processus
{
    private static readonly HashSet<string> Systeme = new(StringComparer.OrdinalIgnoreCase)
    {
        "system", "idle", "registry", "memory compression", "secure system", "smss", "csrss", "wininit", "winlogon", "services", "lsass", "lsaiso",
        "svchost", "dwm", "explorer", "fontdrvhost", "sihost", "taskhostw", "ctfmon", "conhost", "runtimebroker", "dllhost", "spoolsv", "audiodg",
        "searchhost", "searchindexer", "startmenuexperiencehost", "shellexperiencehost", "shellhost", "textinputhost", "applicationframehost",
        "systemsettings", "taskmgr", "securityhealthservice", "securityhealthsystray", "msmpeng", "nissrv", "mpdefendercoreservice", "smartscreen",
        "wudfhost", "wmiprvse", "logonui", "lockapp", "userinit", "consent", "sppsvc", "trustedinstaller", "tiworker", "vmmem", "vmcompute", "fluide",
    };

    /// <summary>Comparés par début de nom : « GameMon.des », « BEService_x64 »…</summary>
    private static readonly string[] AntiTriche = ["vgc", "vgk", "vgtray", "vgm", "easyanticheat", "start_protected_game", "beservice", "bedaisy", "faceit", "eaanticheat", "gameguard", "gamemon", "xigncode", "xhunter", "equ8", "ace-", "sguard", "pnkbstr"];

    /// <summary>Un jeu en cours peut en dépendre : les couper peut le fermer ou le déconnecter.</summary>
    private static readonly HashSet<string> Lanceurs = new(StringComparer.OrdinalIgnoreCase)
    {
        "steam", "steamwebhelper", "steamservice", "gameoverlayui", "gameoverlayui64", "epicgameslauncher", "epicwebhelper", "epiconlineservicesuserhelper", "eosoverlayrenderer-win64-shipping",
        "riotclientservices", "riotclientux", "riotclientuxrender", "riotclientcrashhandler", "riot client", "leagueclient", "leagueclientux", "leagueclientuxrender",
        "battle.net", "agent", "eadesktop", "ealauncher", "ealocalhostsvc", "eabackgroundservice", "eacefsubprocess", "origin", "originwebhelperservice",
        "upc", "ubisoftconnect", "uplaywebcore", "uplayservice", "galaxyclient", "galaxyclient helper", "galaxyclientservice", "galaxycommunication", "xboxpcapp", "xboxpcappft", "gamingservices", "gamingservicesnet",
        "rockstarservice", "socialclubhelper", "playgtav", "msedgewebview2",
    };

    /// <summary>Pilotes graphiques et son : les fermer peut faire disparaître l'affichage ou le casque.</summary>
    private static readonly string[] Pilotes = ["atiesrxx", "atieclxx", "amdrssrcext", "amdrsserv", "amdow", "amdfendrsr", "nvcontainer", "nvdisplay.container", "igfxem", "igfxcuiservice", "rtkauduservice64", "radeonsoftware"];

    private static readonly HashSet<string> PasUnJeu = new(StringComparer.OrdinalIgnoreCase)
    {
        "chrome", "msedge", "firefox", "opera", "opera_gx", "brave", "vivaldi", "discord", "slack", "teams", "ms-teams", "spotify", "vlc", "obs64",
        "gamebar", "gamebarftserver", "overwolf", "overwolfbrowser",
        "code", "devenv", "cmd", "powershell", "pwsh", "windowsterminal", "notepad", "winword", "excel", "powerpnt", "outlook", "photos", "video.ui", "wallpaper32", "wallpaper64", "rtss", "msiafterburner",
        "tiktok live studio", "streamlabs desktop",
    };

    private static readonly string[] DossiersJeux =
    [
        @"\steamapps\common\", @"\epic games\", @"\riot games\", @"\xboxgames\", @"\gog galaxy\games\", @"\gog games\", @"\ubisoft game launcher\games\",
        @"\ea games\", @"\origin games\", @"\battle.net\games\", @"\rockstar games\", @"\.minecraft\", @"\roblox\versions\", @"\itch\apps\",
    ];

    public static bool EstProtege(string nom, string? chemin, string? dossierWindows, IEnumerable<string>? jeux = null)
    {
        nom = SansExe(nom);
        if (Systeme.Contains(nom)) return true;
        if (EstAntiTriche(nom) || Lanceurs.Contains(nom) || Pilotes.Contains(nom, StringComparer.OrdinalIgnoreCase)) return true;
        if (nom.IndexOf("anticheat", StringComparison.OrdinalIgnoreCase) >= 0 || nom.IndexOf("antivirus", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (jeux?.Any(j => SansExe(j).Equals(nom, StringComparison.OrdinalIgnoreCase)) == true) return true;
        // Chemin illisible : processus protégé par Windows. Dans le doute, on n'y touche pas.
        if (string.IsNullOrEmpty(chemin)) return true;
        if (EstCheminDeJeu(chemin!)) return true;
        return !string.IsNullOrEmpty(dossierWindows) && chemin!.StartsWith(dossierWindows!.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);
    }

    public static bool EstAntiTriche(string nom) => AntiTriche.Any(x => nom.StartsWith(x, StringComparison.OrdinalIgnoreCase));

    public static bool EstCheminDeJeu(string chemin) => DossiersJeux.Any(d => chemin.IndexOf(d, StringComparison.OrdinalIgnoreCase) >= 0);

    /// <summary>Une appli connue pour ne pas être un jeu, même en plein écran.</summary>
    public static bool NestPasUnJeu(string nom) => PasUnJeu.Contains(SansExe(nom)) || Lanceurs.Contains(SansExe(nom)) || Systeme.Contains(SansExe(nom))
        || EstAntiTriche(nom) || nom.IndexOf("launcher", StringComparison.OrdinalIgnoreCase) >= 0;

    public static bool EstJeu(string nom, string? chemin, bool pleinEcran, double? fps, bool choisiParJoueur)
    {
        if (choisiParJoueur) return true;
        if (NestPasUnJeu(nom)) return false;
        if (chemin is not null && EstCheminDeJeu(chemin)) return true;
        if (SansExe(nom).Equals("javaw", StringComparison.OrdinalIgnoreCase)) return pleinEcran || fps >= 20;
        return pleinEcran && fps is null or >= 20;
    }

    public static string SansExe(string n) => n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? n.Substring(0, n.Length - 4) : n;
}
