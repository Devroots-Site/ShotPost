using System;
using System.IO;

namespace ShotPost.Screenshots;

public static class RepoRoot
{
    /// <summary>Walks up from the working directory to the folder containing ShotPost.slnx.</summary>
    public static string Find()
    {
        for (
            var dir = new DirectoryInfo(Environment.CurrentDirectory);
            dir is not null;
            dir = dir.Parent
        )
        {
            if (File.Exists(Path.Combine(dir.FullName, "ShotPost.slnx")))
                return dir.FullName;
        }
        throw new InvalidOperationException(
            "ShotPost.slnx nicht gefunden. Im Repository starten oder einen Ausgabeordner angeben."
        );
    }
}
