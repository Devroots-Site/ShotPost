using System;
using System.Globalization;
using System.IO;
using System.Threading;

namespace ShotPost.Services;

/// <summary>
/// Plain text log for users and support: one file per day under <c>&lt;data folder&gt;/logs</c>
/// (<c>shotpost-yyyy-MM-dd.log</c>), kept for <see cref="KeepDays"/> days.
/// Writing never throws: a missing log must not stop the app or a sync.
/// </summary>
public static class AppLog
{
    /// <summary>Log files older than this are deleted at startup.</summary>
    public const int KeepDays = 14;

    private static readonly Lock Gate = new();

    /// <summary>Folder of the log files. Tools (TestKit, screenshots) point it elsewhere.</summary>
    public static string Directory { get; set; } =
        Path.Combine(InstallationService.DefaultDataDirectory, "logs");

    /// <summary>Path of today's log file.</summary>
    public static string CurrentFile =>
        Path.Combine(
            Directory,
            $"shotpost-{DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.log"
        );

    public static void Info(string message) => Write("INFO ", message, null);

    public static void Warn(string message) => Write("WARN ", message, null);

    /// <summary>Error with optional exception (type, message and stack trace are written).</summary>
    public static void Error(string message, Exception? exception = null) =>
        Write("ERROR", message, exception);

    /// <summary>Deletes log files older than <see cref="KeepDays"/> days.</summary>
    public static void DeleteOldFiles()
    {
        try
        {
            if (!System.IO.Directory.Exists(Directory))
                return;
            var limit = DateTime.Now.AddDays(-KeepDays);
            foreach (var file in System.IO.Directory.EnumerateFiles(Directory, "shotpost-*.log"))
            {
                if (File.GetLastWriteTime(file) < limit)
                    File.Delete(file);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Old files simply stay.
        }
    }

    private static void Write(string level, string message, Exception? exception)
    {
        var time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
        var line = $"{time} {level} {message}{Environment.NewLine}";
        if (exception is not null)
            line += exception + Environment.NewLine;

        lock (Gate)
        {
            try
            {
                System.IO.Directory.CreateDirectory(Directory);
                File.AppendAllText(CurrentFile, line);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Logging is best effort.
            }
        }
    }
}
