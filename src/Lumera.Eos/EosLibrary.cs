#if LUMERA_EOS
#nullable enable
using System.Runtime.InteropServices;

namespace Epic.OnlineServices
{
    /// <summary>Le nom que cherchent les appels du SDK ; le vrai fichier dépend du système (voir ci-dessous).</summary>
    public static partial class Library
    {
        public const string NAME = "EOSSDK";
        public const CallingConvention CALLING_CONVENTION = CallingConvention.Cdecl;
    }
}

namespace Lumera.Eos
{
    internal static class EosLibrary
    {
        private static List<string> _folders = [];
        private static bool _set;

        private static string FileName =>
            OperatingSystem.IsWindows() ? "EOSSDK-Win64-Shipping.dll"
            : OperatingSystem.IsMacOS() ? "libEOSSDK-Mac-Shipping.dylib"
            : "libEOSSDK-Linux-Shipping.so";

        public static void Use(IEnumerable<string> folders)
        {
            _folders = [.. folders, Path.GetDirectoryName(typeof(EosLibrary).Assembly.Location) ?? "", AppContext.BaseDirectory];
            if (_set) return;
            _set = true;
            NativeLibrary.SetDllImportResolver(typeof(EosLibrary).Assembly, (name, _, _) =>
            {
                if (name != Epic.OnlineServices.Library.NAME) return IntPtr.Zero;
                foreach (var folder in _folders.Where(f => f.Length > 0))
                    if (NativeLibrary.TryLoad(Path.Combine(folder, FileName), out var handle))
                        return handle;
                return IntPtr.Zero;
            });
        }
    }
}
#endif
