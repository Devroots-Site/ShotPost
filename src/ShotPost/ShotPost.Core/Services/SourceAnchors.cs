using System;
using System.Collections.Generic;
using System.Linq;
using ShotPost.Models;

namespace ShotPost.Services;

/// <summary>
/// Sample of Scheiben from the Meyton database that is sent with every request. Meyton stores no ID
/// for a database, so the server recognises it by Scheiben it already knows. Nothing has to be
/// stored locally, so this also works after a new installation of ShotPost.
/// Contains only ScheibenID and time, no names.
/// </summary>
public static class SourceAnchors
{
    /// <summary>Per group: newest Scheiben, spread over the older ones, sent in this run.</summary>
    private const int GroupSize = 100;

    /// <param name="scheiben">All Scheiben of the database (only ID and times are needed).</param>
    public static List<Scheibe> Sample(IEnumerable<Scheibe> scheiben)
    {
        var newestFirst = scheiben.OrderByDescending(TimeOf).ThenBy(s => s.ScheibenID).ToList();
        var older = newestFirst.Skip(GroupSize).ToList();
        // Spread evenly, so a long time without sync still leaves Scheiben the server knows.
        var step = Math.Max(1, (older.Count + GroupSize - 1) / GroupSize);
        return [.. newestFirst.Take(GroupSize), .. older.Where((_, index) => index % step == 0)];
    }

    /// <summary>
    /// The "Quelle" object of the payload. Scheiben already sent in this run are included, because
    /// they are the only known ones when a new database is sent for the first time.
    /// </summary>
    public static Dictionary<string, object?> Build(
        IEnumerable<Scheibe> sample,
        IEnumerable<Scheibe> sentInThisRun
    ) =>
        new()
        {
            ["Anker"] = sample
                .Concat(sentInThisRun.TakeLast(GroupSize))
                .DistinctBy(s => s.ScheibenID)
                .Select(s => new Dictionary<string, object?>
                {
                    [nameof(Scheibe.ScheibenID)] = s.ScheibenID,
                    [nameof(Scheibe.Zeitstempel)] = TimeOf(s),
                })
                .ToList(),
        };

    private static DateTime? TimeOf(Scheibe scheibe) => scheibe.Zeitstempel ?? scheibe.Startzeit;
}
