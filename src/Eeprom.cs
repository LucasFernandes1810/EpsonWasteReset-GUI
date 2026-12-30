using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace EwrGui;

/// <summary>An EEPROM copy saved by the engine: "# key: value" lines, then "address,value,note", where "--" is an unread byte.</summary>
public sealed record EepromCopy(string Path, DateTimeOffset When, string Model, string Serial,
    SortedDictionary<int, int?> Values, Dictionary<int, string> Notes)
{
    public string Date => When.LocalDateTime.ToString("g", Lang.Culture);
    public int Read => Values.Values.Count(v => v is not null);
    public bool Partial => Read < Values.Count;

    /// <summary>The label in the lists of copies.</summary>
    public override string ToString() => string.Join(", ", new[] { Date, Model, Serial }.Where(t => t.Length > 0))
        + (Partial ? $" ({Lang.T("ee.partial")})" : "");

    public static EepromCopy Load(string file)
    {
        var header = new Dictionary<string, string>();
        var values = new SortedDictionary<int, int?>();
        var notes = new Dictionary<int, string>();
        foreach (var line in File.ReadLines(file))
        {
            if (line.StartsWith('#'))
            {
                if (line[1..].Split(": ", 2) is [var key, var text]) header[key.Trim()] = text.Trim();
                continue;
            }
            var parts = line.Split(',', 3);
            if (parts.Length < 2 || Number(parts[0]) is not { } address) continue;
            values[address] = Number(parts[1]);
            if (parts.Length == 3 && parts[2].Trim() is { Length: > 0 } note) notes[address] = note;
        }
        if (!DateTimeOffset.TryParse(header.GetValueOrDefault("created"), CultureInfo.InvariantCulture, out var when)) when = File.GetLastWriteTime(file);
        return new EepromCopy(file, when, header.GetValueOrDefault("model", ""), header.GetValueOrDefault("serial", ""), values, notes);
    }

    /// <summary>Reads "0x30" or "48"; null for anything else.</summary>
    public static int? Number(string text)
    {
        text = text.Trim();
        var hex = text.StartsWith("0x", StringComparison.OrdinalIgnoreCase);
        return int.TryParse(hex ? text[2..] : text, hex ? NumberStyles.AllowHexSpecifier : NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n >= 0 ? n : null;
    }

    /// <summary>What each address holds, as far as the engine's database knows; otherwise the notes the engine left in the file.</summary>
    public Dictionary<int, string> Purposes(string database)
    {
        try
        {
            var root = JsonNode.Parse(File.ReadAllText(database));
            var entry = root?["models"]?[Model];
            var spec = entry.Str("spec") is { } name ? root?["specs"]?[name] : null;
            if (entry is null) return Notes;
            // An entry's own keys win over those of its family.
            JsonNode? Get(string key) => entry[key] ?? spec?[key];

            var found = new SortedDictionary<int, List<string>>();
            void Add(int address, string text)
            {
                if (!found.TryGetValue(address, out var list)) found[address] = list = [];
                if (!list.Contains(text)) list.Add(text);
            }
            void AddAll(JsonNode? addresses, string text)
            {
                foreach (var address in Numbers(addresses)) Add(address, text);
            }

            var groups = Objects(Get("pad_groups")).ToList();
            foreach (var counter in groups.SelectMany(g => g.Items("counters")))
            {
                var pad = counter.Str("desc");
                var kind = pad is null ? null : pad.StartsWith("Main") ? "main" : pad.StartsWith("Platen") ? "platen" : null;
                AddAll(counter["bytes"], Texts.Pad(kind, pad));
            }
            // A group mixes pads and also resets bytes that count nothing, so only the counters name a pad.
            foreach (var address in groups.SelectMany(g => Numbers(g["addresses"])).Where(a => !found.ContainsKey(a)).ToList())
                Add(address, Lang.T("ee.reset"));
            foreach (var ink in Objects(Get("ink_groups"))) AddAll(ink["addresses"], Lang.T("ee.ink", Texts.Color(ink.Str("color"))));
            foreach (var counter in Objects(Get("report"))) AddAll(counter["addresses"], Texts.Counter(counter.Str("key")));
            foreach (var error in Objects(Get("fatal"))) AddAll(error["addresses"], Lang.T("ee.fatal"));
            AddAll(Get("serial"), Lang.T("info.serial"));
            AddAll(Get("first_use"), Lang.T("ee.first"));
            foreach (var id in new[] { "head_id", "usb_id", "net_id" }) AddAll((Get("identity") as JsonObject)?[id], Lang.T("ee." + id));
            return found.ToDictionary(f => f.Key, f => string.Join(", ", f.Value));
        }
        catch (Exception e) when (e is IOException or JsonException or InvalidOperationException or FormatException or UnauthorizedAccessException)
        {
            return Notes;
        }
    }

    static IEnumerable<JsonObject> Objects(JsonNode? list) => (list as JsonArray)?.OfType<JsonObject>() ?? [];

    /// <summary>Addresses, plain or as { "addr": n }.</summary>
    static IEnumerable<int> Numbers(JsonNode? list) =>
        (list as JsonArray)?.Select(n => n is JsonObject o ? o["addr"] : n).OfType<JsonValue>().Select(n => n.GetValue<int>()) ?? [];
}
