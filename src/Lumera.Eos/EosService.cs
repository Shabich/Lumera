#nullable enable
using Lumera.Core.Net;

namespace Lumera.Eos;

/// <summary>La porte d'entrée : existe même quand le SDK d'Epic est absent.</summary>
public static class EosService
{
    /// <summary>Essai à la main : pose un insigne sur notre place dans notre propre salon et le relit.</summary>
    public static Func<IOnline, IReadOnlyDictionary<string, string>, Task<bool>> ShowOwnBadge { get; } = (online, badge) =>
#if LUMERA_EOS
        online is EosOnline { OwnLobby: { } lobby } eos ? eos.ShowBadge(lobby, badge) : Task.FromResult(false);
#else
        Task.FromResult(false);
#endif

    public static bool Compiled =>
#if LUMERA_EOS
        true;
#else
        false;
#endif

    /// <summary>À la fin du programme, après avoir fermé la connexion.</summary>
    public static void Shutdown()
    {
#if LUMERA_EOS
        EosOnline.ShutdownSdk();
#endif
    }

    /// <summary>Essai à la main : efface l'identification de l'appareil créée par l'essai.</summary>
    public static Task<bool> ForgetDevice(IOnline online) =>
#if LUMERA_EOS
        online is EosOnline eos ? eos.ForgetDevice() : Task.FromResult(false);
#else
        Task.FromResult(false);
#endif

    /// <summary>
    /// Démarre la connexion à Epic (elle avance ensuite avec <see cref="IOnline.Tick"/>).
    /// Null si c'est impossible ici ; <paramref name="problem"/> dit alors pourquoi, pour le joueur.
    /// </summary>
    public static IOnline? Start(string playerName, IEnumerable<string> keyFiles, IEnumerable<string> libraryFolders, out string problem)
    {
#if LUMERA_EOS
        if (EosKeys.Load(keyFiles) is not { } keys)
        {
            problem = "Internet indisponible : les clés Epic (config/epic.json) manquent.";
            return null;
        }
        try
        {
            problem = "";
            return new EosOnline(keys, playerName, libraryFolders);
        }
        catch (Exception e) when (e is DllNotFoundException or BadImageFormatException or EntryPointNotFoundException or InvalidOperationException)
        {
            problem = e is InvalidOperationException ? e.Message : "Internet indisponible : la bibliothèque Epic ne se charge pas.";
            return null;
        }
#else
        problem = "Internet indisponible dans cette version du jeu (réseau local et adresse IP seulement).";
        return null;
#endif
    }
}
