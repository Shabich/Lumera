using System.Diagnostics;
using System.IO.Compression;

namespace Lumera.Core;

/// <summary>
/// Remplace le jeu une fois fermé, grâce à un petit script. L'ancienne version est gardée à côté
/// (« .ancienne »). Les mondes, l'identité et les réglages sont ailleurs : ils ne bougent pas.
/// </summary>
public static class Installer
{
    // Chemins reçus en arguments, jamais insérés dans le texte du script.
    // « ${x:?} » arrête tout si une variable est vide : rm ne peut pas viser autre chose que prévu.
    private const string MacScript = """
        #!/bin/sh
        while kill -0 "${1:?}" 2>/dev/null; do sleep 1; done
        new="${2:?}"; app="${3:?}"
        case "$app" in /*.app) ;; *) exit 1 ;; esac
        [ -d "$new" ] || exit 1
        rm -rf "${app:?}.ancienne"
        mv "$app" "$app.ancienne" || exit 1
        mv "$new" "$app" || { mv "$app.ancienne" "$app"; exit 1; }
        rm -rf "${app:?}.ancienne"
        [ "$4" = "relancer" ] && open "$app"
        exit 0
        """;

    private const string LinuxScript = """
        #!/bin/sh
        while kill -0 "${1:?}" 2>/dev/null; do sleep 1; done
        new="${2:?}"; dir="${3:?}"
        [ -d "$new" ] && [ -d "$dir" ] || exit 1
        for path in "$new"/*; do
          name=$(basename "${path:?}")
          rm -rf "${dir:?}/${name:?}.ancienne"
          [ -e "$dir/$name" ] && mv "$dir/$name" "$dir/$name.ancienne"
          mv "$path" "$dir/$name" && rm -rf "${dir:?}/${name:?}.ancienne"
        done
        chmod +x "$dir/Lumera.x86_64"
        [ "$4" = "relancer" ] && "$dir/Lumera.x86_64" &
        exit 0
        """;

    private const string WindowsScript = """
        @echo off
        if "%~1"=="" exit /b 1
        if "%~2"=="" exit /b 1
        if "%~3"=="" exit /b 1
        if not exist "%~3\Lumera.exe" exit /b 1
        :wait
        tasklist /fi "PID eq %~1" 2>nul | %SystemRoot%\System32\find.exe "%~1" >nul && (ping -n 2 127.0.0.1 >nul & goto wait)
        for /f "delims=" %%e in ('dir /b /a "%~2"') do (
          if exist "%~3\%%e.ancienne\" rmdir /s /q "%~3\%%e.ancienne"
          if exist "%~3\%%e.ancienne" del /q "%~3\%%e.ancienne"
          if exist "%~3\%%e" move /y "%~3\%%e" "%~3\%%e.ancienne" >nul
          move /y "%~2\%%e" "%~3\%%e" >nul
          if exist "%~3\%%e" if exist "%~3\%%e.ancienne\" rmdir /s /q "%~3\%%e.ancienne"
          if exist "%~3\%%e" if exist "%~3\%%e.ancienne" del /q "%~3\%%e.ancienne"
        )
        if "%~4"=="relancer" start "" "%~3\Lumera.exe"
        """;

    /// <summary>Ce qu'il faut remplacer : l'application sur Mac, le dossier du jeu ailleurs.</summary>
    public static string Target(string executable)
    {
        var folder = Path.GetDirectoryName(executable)!;
        return OperatingSystem.IsMacOS() ? Path.GetFullPath(Path.Combine(folder, "..", "..")) : folder;
    }

    /// <summary>Null si on peut installer ; sinon la raison, à afficher.</summary>
    public static string? Problem(string target)
    {
        if (OperatingSystem.IsMacOS() && !target.EndsWith(".app", StringComparison.Ordinal))
            return "Cette copie du jeu ne peut pas se mettre à jour.";
        if (target.Contains("/AppTranslocation/"))
            return "Déplace d'abord Lumera dans le dossier Applications, puis relance-le.";
        try
        {
            var parent = OperatingSystem.IsMacOS() ? Path.GetDirectoryName(target)! : target;
            var probe = Path.Combine(parent, ".lumera-essai-" + Guid.NewGuid().ToString("N"));
            File.WriteAllText(probe, "");
            File.Delete(probe);
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return "Le dossier du jeu n'est pas modifiable. Déplace le jeu ailleurs.";
        }
    }

    /// <summary>
    /// Prépare la nouvelle version, vérifiée. D'abord en ne téléchargeant que les différences avec le jeu
    /// en place ; au moindre problème, avec l'archive complète. Renvoie ce qui remplacera la cible.
    /// </summary>
    public static async Task<string> Prepare(HttpClient http, AvailableUpdate update, string target, string work,
        string asset, Action<long, long>? progress = null, CancellationToken stop = default, Action<string>? note = null)
    {
        if (update.Delta is { } delta)
        {
            var staging = Path.Combine(work, "nouveau");
            try
            {
                var mac = OperatingSystem.IsMacOS();
                await Delta.Rebuild(http, update.Url, delta, target, staging, mac ? "Lumera.app/" : "", progress, stop);
                if (!mac) return staging;
                var app = Path.Combine(staging, "Lumera.app");
                // Une application dont le sceau est cassé ne s'ouvrirait plus.
                using var codesign = Process.Start(new ProcessStartInfo("/usr/bin/codesign", ["--verify", "--deep", "--strict", app]))!;
                await codesign.WaitForExitAsync(stop);
                return codesign.ExitCode == 0 ? app : throw new InvalidDataException("Sceau de l'application refusé.");
            }
            catch (Exception e) when (!stop.IsCancellationRequested)
            {
                note?.Invoke($"Mise à jour par différences abandonnée : {e.Message}");
                if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true);
            }
        }
        var archive = Path.Combine(work, asset);
        await Updates.Download(http, update, archive, progress, stop);
        return Unpack(archive, work);
    }

    /// <summary>Décompresse l'archive déjà vérifiée. Renvoie ce qui remplacera la cible.</summary>
    public static string Unpack(string archive, string work)
    {
        var staging = Path.Combine(work, "nouveau");
        if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true);
        Directory.CreateDirectory(staging);
        if (!OperatingSystem.IsMacOS())
        {
            ZipFile.ExtractToDirectory(archive, staging);
            return staging;
        }
        // ditto garde les droits et la signature de l'application.
        using var ditto = Process.Start(new ProcessStartInfo("/usr/bin/ditto", ["-x", "-k", archive, staging]))!;
        ditto.WaitForExit();
        var app = Path.Combine(staging, "Lumera.app");
        return ditto.ExitCode == 0 && Directory.Exists(app) ? app : throw new InvalidDataException("Archive illisible.");
    }

    /// <summary>
    /// Efface les anciennes versions laissées à côté du jeu par les mises à jour d'avant. Seulement quand
    /// l'élément neuf est bien là à côté.
    /// </summary>
    public static void Sweep(string target)
    {
        try
        {
            if (OperatingSystem.IsMacOS())
            {
                if (target.EndsWith(".app", StringComparison.Ordinal) && Directory.Exists(target) && Directory.Exists(target + ".ancienne"))
                    Directory.Delete(target + ".ancienne", recursive: true);
                return;
            }
            foreach (var old in Directory.GetFileSystemEntries(target, "*.ancienne"))
            {
                var current = old[..^".ancienne".Length];
                if (File.Exists(current) && File.Exists(old)) File.Delete(old);
                else if (Directory.Exists(current) && Directory.Exists(old)) Directory.Delete(old, recursive: true);
            }
        }
        // Ce n'est que du ménage : on réessaiera au prochain lancement.
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Lance le script qui attend la fin du processus puis remplace le jeu.</summary>
    public static Process Start(string work, int waitFor, string unpacked, string target, bool relaunch)
    {
        var windows = OperatingSystem.IsWindows();
        var script = Path.Combine(work, windows ? "installer.bat" : "installer.sh");
        File.WriteAllText(script, windows ? WindowsScript.ReplaceLineEndings("\r\n")
            : (OperatingSystem.IsMacOS() ? MacScript : LinuxScript).ReplaceLineEndings("\n"));
        List<string> arguments = [waitFor.ToString(), unpacked, target, relaunch ? "relancer" : "non"];
        // Windows : cmd retire la première et la dernière paire de guillemets, d'où la paire en plus.
        // Un chemin Windows ne peut pas contenir de guillemet.
        var start = windows
            ? new ProcessStartInfo("cmd.exe",
                "/s /c \"" + string.Join(' ', arguments.Prepend(script).Select(a => $"\"{a}\"")) + "\"") { CreateNoWindow = true }
            : new ProcessStartInfo("/bin/sh", [script, .. arguments]);
        start.UseShellExecute = false;
        start.WorkingDirectory = work;
        return Process.Start(start)!;
    }
}
