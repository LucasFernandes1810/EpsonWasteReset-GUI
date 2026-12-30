using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace EwrGui;

/// <summary>
/// What the engine's database says about the numbers in <c>info</c>. EWR joins their bytes least significant first,
/// but its databases up to 1.6.2 list them most significant first, so 0x0029 arrives as 0x2900. Later ones list them right.
/// Either database can be in use, whatever the engine's version, because a status reading may update it.
/// </summary>
public sealed class InfoBytes
{
    readonly JsonNode? _entry, _family;
    readonly bool _swapped;

    public InfoBytes(string database, string model)
    {
        try
        {
            var root = JsonNode.Parse(File.ReadAllText(database));
            _entry = root?["models"]?[model];
            _family = _entry.Str("spec") is { } name ? root?["specs"]?[name] : null;
            // Printers keep the low byte of an error at the lower address, so the order there tells which database this is.
            _swapped = new[] { "specs", "models" }.SelectMany(k => root?[k] as JsonObject ?? [])
                .SelectMany(e => e.Value.Items("fatal")).Select(Addresses)
                .FirstOrDefault(a => a.Count > 1) is [var first, var second, ..] && first > second;
        }
        catch (Exception e) when (e is IOException or JsonException or InvalidOperationException or FormatException or UnauthorizedAccessException)
        {
            // Without the database the numbers stay as they came.
        }
    }

    /// <summary>How many bytes the model keeps for each printer error, which tells the two code lists apart; 0 when unknown.</summary>
    public int ErrorBytes => Items("fatal").Where(f => f.Str("kind") == "printer").Select(f => Addresses(f).Count).FirstOrDefault();

    /// <summary>Puts right the counters and error codes that came with their bytes swapped.</summary>
    public void Fix(JsonObject info)
    {
        if (!_swapped) return;
        foreach (var counter in info.Items("counters"))
            Fix(counter, "value", Items("report").FirstOrDefault(r => r.Str("key") == counter.Str("key")));
        foreach (var error in info.Items("fatal_errors"))
            Fix(error, "code", Items("fatal").FirstOrDefault(f => f.Str("kind") == error.Str("kind") && f.Num("slot") == error.Num("slot")));
    }

    static void Fix(JsonObject item, string key, JsonObject? source)
    {
        if (source is null || item.Num(key) is not { } value || value <= 0) return;
        long right = 0;
        for (var i = Addresses(source).Count; i > 0; i--, value >>= 8) right = right << 8 | value & 0xFF;
        item[key] = (double)right; // JsonExtensions.Num reads doubles
    }

    // An entry's own keys win over those of its family.
    IEnumerable<JsonObject> Items(string key) => (_entry?[key] is not null ? _entry : _family).Items(key);

    static List<int> Addresses(JsonObject item) => (item["addresses"] as JsonArray)?.OfType<JsonValue>().Select(a => a.GetValue<int>()).ToList() ?? [];
}
