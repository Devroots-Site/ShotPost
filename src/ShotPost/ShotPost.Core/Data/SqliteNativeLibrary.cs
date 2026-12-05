using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using ShotPost.Services;

namespace ShotPost.Data;

/// <summary>
/// Chooses the native SQLite library on Linux. The bundled libe_sqlite3.so (SQLitePCLRaw) needs
/// glibc 2.34; older systems such as openSUSE Leap 15.5 (glibc 2.31) cannot load it. Then the
/// system's libsqlite3.so.0 is used instead: it exports the same sqlite3_* functions.
/// Must run before the first <c>SqliteConnection</c> is created (see <see cref="SyncStore"/>).
/// </summary>
public static class SqliteNativeLibrary
{
    private const string BundledName = "e_sqlite3";
    private static readonly string[] SystemNames = ["libsqlite3.so.0", "libsqlite3.so"];

    private static readonly Lazy<IntPtr> Handle = new(
        Load,
        LazyThreadSafetyMode.ExecutionAndPublication
    );
    private static readonly Assembly Provider =
        typeof(SQLitePCL.SQLite3Provider_e_sqlite3).Assembly;
    private static int _registered;

    /// <summary>Registers the resolver once (Linux only; elsewhere nothing happens).</summary>
    public static void Register()
    {
        if (!OperatingSystem.IsLinux() || Interlocked.Exchange(ref _registered, 1) == 1)
            return;

        NativeLibrary.SetDllImportResolver(Provider, (name, _, _) =>
            name == BundledName ? Handle.Value : IntPtr.Zero
        );
    }

    private static IntPtr Load()
    {
        // Default probing (app folder, runtimes/<rid>/native); does not call the resolver again.
        if (NativeLibrary.TryLoad(BundledName, Provider, null, out var handle))
            return handle;

        foreach (var name in SystemNames)
        {
            if (NativeLibrary.TryLoad(name, out handle))
            {
                AppLog.Info(
                    $"SQLite: mitgelieferte Bibliothek nicht ladbar (glibc zu alt?), verwende {name} des Systems."
                );
                return handle;
            }
        }

        AppLog.Error(
            "SQLite: weder die mitgelieferte Bibliothek noch libsqlite3 des Systems ist ladbar."
        );
        // IntPtr.Zero = default probing; it then reports the original error.
        return IntPtr.Zero;
    }
}
