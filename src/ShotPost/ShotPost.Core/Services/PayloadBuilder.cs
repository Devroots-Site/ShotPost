using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ShotPost.Models;

namespace ShotPost.Services;

/// <summary>
/// Builds the object sent to the server from a model (Scheibe, Serie, Treffer) –
/// containing only the fields selected in the settings.
/// </summary>
public static class PayloadBuilder
{
    /// <summary>Key fields are always sent, otherwise the records could not be matched.</summary>
    private static readonly Dictionary<Type, string[]> KeyFields = new()
    {
        [typeof(Scheibe)] = [nameof(Scheibe.ScheibenID)],
        [typeof(Serie)] = [nameof(Serie.ScheibenID), nameof(Serie.Stellung), nameof(Serie.SerieNr)],
        [typeof(Treffer)] =
        [
            nameof(Treffer.ScheibenID),
            nameof(Treffer.Stellung),
            nameof(Treffer.TrefferNr),
        ],
    };

    /// <summary>All sendable fields of a model (public properties with a setter), in declaration order.</summary>
    public static IReadOnlyList<string> GetFieldNames(Type modelType) =>
        GetProperties(modelType).Select(p => p.Name).ToList();

    public static bool IsKeyField(Type modelType, string fieldName) =>
        KeyFields.TryGetValue(modelType, out var keys) && keys.Contains(fieldName);

    /// <param name="item">The record to send.</param>
    /// <param name="selectedFields">Selected field names; <c>null</c> = all fields.</param>
    public static Dictionary<string, object?> Build<T>(
        T item,
        IReadOnlyCollection<string>? selectedFields
    )
        where T : class
    {
        var result = new Dictionary<string, object?>();
        foreach (var property in GetProperties(typeof(T)))
        {
            if (
                selectedFields is null
                || selectedFields.Contains(property.Name)
                || IsKeyField(typeof(T), property.Name)
            )
            {
                result[property.Name] = property.GetValue(item);
            }
        }

        return result;
    }

    /// <summary>
    /// The object POSTed to the server: { "Scheiben": [...], "Serien": [...], "Treffer": [...] }.
    /// Contains only the enabled tables and selected fields; Probeschuesse only if enabled.
    /// Shared source for the preview in the settings and for the sync.
    /// </summary>
    public static Dictionary<string, object?> BuildBatch(
        IEnumerable<Scheibe> scheiben,
        IEnumerable<Serie> serien,
        IEnumerable<Treffer> treffer,
        AppSettings settings
    )
    {
        var payload = new Dictionary<string, object?>();
        if (settings.SendScheiben)
            payload["Scheiben"] = scheiben.Select(s => Build(s, settings.ScheibenFelder)).ToList();
        if (settings.SendSerien)
            payload["Serien"] = serien.Select(s => Build(s, settings.SerienFelder)).ToList();
        if (settings.SendTreffer)
            payload["Treffer"] = FilterTreffer(treffer, settings)
                .Select(t => Build(t, settings.TrefferFelder))
                .ToList();
        return payload;
    }

    /// <summary>Treffer to be sent according to the settings (Probeschuesse only on request).</summary>
    public static IEnumerable<Treffer> FilterTreffer(
        IEnumerable<Treffer> treffer,
        AppSettings settings
    ) => settings.SendProbeschuesse ? treffer : treffer.Where(t => !t.IstProbe);

    private static IEnumerable<PropertyInfo> GetProperties(Type modelType) =>
        modelType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead && p.SetMethod is { IsPublic: true })
            .OrderBy(p => p.MetadataToken);
}
