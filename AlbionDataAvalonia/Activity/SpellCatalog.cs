using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text.Json;

namespace AlbionDataAvalonia.Activity;

/// <summary>A pinned reference, not a guarantee that the running game uses the same spell indexes.</summary>
public sealed class SpellCatalog
{
    public sealed record Definition(int Id, string UniqueName, string Name);
    private readonly Dictionary<int, Definition> definitions = new();
    public string Source { get; } = "";
    public SpellCatalog()
    {
        using var source = Assembly.GetExecutingAssembly().GetManifestResourceStream("ReferenceData.spell-catalog.json.gz");
        if (source is null) return;
        using var gzip = new GZipStream(source, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        Source = document.RootElement.GetProperty("Source").GetString() ?? "";
        foreach (var item in document.RootElement.GetProperty("Entries").EnumerateArray())
        {
            var value = item.Deserialize<Definition>();
            if (value is not null) definitions[value.Id] = value;
        }
    }
    public string Name(int? id, bool useReference) => id is { } index
        ? useReference && definitions.TryGetValue(index, out var definition) ? definition.Name : $"Spell #{index}"
        : "Unknown spell";
    public string Detail(int? id) => id is { } index && definitions.TryGetValue(index, out var value)
        ? $"Spell #{index} · {value.UniqueName}" : id is { } unknown ? $"Spell #{unknown}" : "No matching cast start received";
}
