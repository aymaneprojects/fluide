using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Security.Principal;
using Fluide.Core;

namespace Fluide.App;

/// <summary>Parle à GitHub, et à personne d'autre. N'envoie rien sur le joueur.</summary>
internal static class Telechargement
{
    private static HttpClient Client()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("Fluide"); // GitHub refuse les demandes sans nom
        return c;
    }

    /// <summary>Nul s'il n'y a aucune version publiée. Lève HttpRequestException sans internet.</summary>
    public static async Task<VersionPubliee?> Chercher()
    {
        using var c = Client();
        using var r = await c.GetAsync(MiseAJour.Adresse);
        if (r.StatusCode == HttpStatusCode.NotFound) return null;
        r.EnsureSuccessStatusCode();
        return MiseAJour.Lire(await r.Content.ReadAsStringAsync());
    }

    /// <summary>Télécharge, vérifie l'empreinte, puis ouvre l'installateur, avec ses écrans habituels. L'empreinte protège d'un fichier abîmé ou échangé en route, pas d'un compte GitHub volé.</summary>
    public static async Task Installer(VersionPubliee v, string dossier, Action<int> avance)
    {
        // En administrateur, on n'exécute que depuis Program Files, où un programme sans droits ne peut rien échanger.
        // Sinon, le dossier du joueur suffit : Windows demandera son accord avant d'ouvrir l'installateur.
        bool eleve;
        using (var moi = WindowsIdentity.GetCurrent()) eleve = new WindowsPrincipal(moi).IsInRole(WindowsBuiltInRole.Administrator);
        var maj = Path.Combine(eleve ? AppDomain.CurrentDomain.BaseDirectory : dossier, "maj");
        Directory.CreateDirectory(maj);
        foreach (var vieux in Directory.GetFiles(maj, "Fluide-Installation-*.exe")) File.Delete(vieux);
        var f = Path.Combine(maj, $"Fluide-Installation-{v.Version}.exe");
        using (var c = Client())
        using (var r = await c.GetAsync(v.Lien, HttpCompletionOption.ResponseHeadersRead))
        {
            r.EnsureSuccessStatusCode();
            using var entree = await r.Content.ReadAsStreamAsync();
            using var s = File.Create(f);
            var bloc = new byte[81920];
            long total = 0;
            for (int n; (n = await Lire(entree, bloc)) > 0;)
            {
                if ((total += n) > v.Taille) throw new InvalidDataException("Fichier plus gros que prévu");
                await s.WriteAsync(bloc, 0, n);
                avance((int)(100 * total / v.Taille));
            }
        }
        // Gardé ouvert en lecture seule jusqu'au lancement : le fichier ne peut plus être modifié ni effacé.
        using var verrou = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.Read);
        using (var sha = SHA256.Create())
            if (BitConverter.ToString(sha.ComputeHash(verrou)).Replace("-", "").ToLowerInvariant() != v.Sha256)
                throw new InvalidDataException("Empreinte différente");
        Process.Start(new ProcessStartInfo(f) { UseShellExecute = !eleve, WorkingDirectory = maj })?.Dispose();
    }

    /// <summary>Le délai de HttpClient ne couvre pas la lecture du fichier : sans ceci, un Wi-Fi coupé la bloquerait pour toujours.</summary>
    private static async Task<int> Lire(Stream entree, byte[] bloc)
    {
        try
        {
            var lecture = entree.ReadAsync(bloc, 0, bloc.Length);
            if (await Task.WhenAny(lecture, Task.Delay(TimeSpan.FromSeconds(30))) == lecture) return await lecture;
            _ = lecture.ContinueWith(t => t.Exception, TaskContinuationOptions.OnlyOnFaulted); // abandonnée : son erreur ne compte plus
        }
        catch (IOException e) { throw new HttpRequestException("Téléchargement coupé", e); }
        throw new HttpRequestException("Plus rien reçu depuis 30 secondes");
    }
}
