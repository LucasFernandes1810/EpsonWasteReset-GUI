using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace EwrGui;

public sealed record FatalRow(string Kind, long? Slot, string Code, string Meaning);

/// <summary>The fatal errors a printer has logged, as the engine's <c>info</c> reports them, with what the service manuals call each one.</summary>
public sealed partial class FatalErrors
{
    // Newer printers keep two bytes and their manuals write six decimal digits: 000041, 100016.
    // The first digit is the part (0 printer, 1 scanner, 2 general); only the rest is stored.
    static readonly Dictionary<int, string> SixDigits = new()
    {
        [20] = "carriage time", [21] = "carriage load", [22] = "carriage speed", [23] = "carriage reverse", [24] = "carriage lock", [25] = "carriage slow",
        [30] = "carriage time", [31] = "carriage load", [32] = "carriage speed", [33] = "carriage reverse",
        [40] = "feed time", [41] = "feed load", [42] = "feed speed", [43] = "feed reverse", [44] = "feed lock",
        [50] = "feed time", [51] = "feed load", [52] = "feed speed", [53] = "feed reverse",
        [30001] = "paper", [30002] = "width.light", [30003] = "paper.light", [30005] = "power.cold", [30006] = "power.hot",
        [31001] = "head.hot", [31002] = "head.hot", [31003] = "transistor", [31004] = "head.temp", [31006] = "head.fuse", [31008] = "head.volt",
        [33003] = "ink", [33004] = "ink", [33005] = "ink", [34001] = "home", [34004] = "jam", [60002] = "driver",
        [100001] = "adf speed", [100002] = "adf reverse", [100003] = "adf lock", [100005] = "adf load", [100006] = "adf time",
        [100009] = "adf speed", [100010] = "adf reverse", [100011] = "adf lock", [100013] = "adf load", [100014] = "adf time",
        [100016] = "scan.home", [100017] = "scan.contact", [100020] = "scan.measure", [100032] = "scan.light", [100054] = "adf.jam",
        [100065] = "scan speed", [100066] = "scan reverse", [100067] = "scan lock", [100069] = "scan load", [100070] = "scan time",
        [100073] = "scan speed", [100074] = "scan reverse", [100075] = "scan lock", [100077] = "scan load", [100078] = "scan time",
        [202620] = "wifi", [205102] = "card",
    };

    // Older ones keep one byte, written in hexadecimal.
    static readonly Dictionary<int, string> OneByte = new()
    {
        [0x01] = "carriage load", [0x02] = "carriage speed", [0x03] = "carriage reverse", [0x04] = "carriage lock",
        [0x08] = "carriage reverse", [0x09] = "carriage speed", [0x0A] = "carriage load", [0xD1] = "carriage time", [0xD2] = "carriage time",
        [0xF1] = "feed load", [0xF2] = "feed speed", [0xF3] = "feed reverse", [0xF4] = "feed lock",
        [0xF8] = "feed reverse", [0xF9] = "feed speed", [0xFA] = "feed load", [0xFC] = "feed.position", [0xD3] = "feed time", [0xD4] = "feed time",
        [0x40] = "transistor", [0x41] = "head.hot", [0x42] = "head.hot", [0x43] = "head.temp",
        [0x50] = "home", [0x56] = "ink.contact", [0x5B] = "jam", [0x80] = "circuit",
    };
    static readonly Dictionary<int, string> OneByteScanner = new() { [0x10] = "scan.home", [0x14] = "scan.measure", [0x20] = "scan.light" };

    // The models whose own service manual has these lists; for the others of the same generation the meaning is only likely.
    [GeneratedRegex(@"^(L(11|13|21|22|30|31|35|36)\d|L4(15|16)\d|L6(16|17|19)\d|ET-(27[056]0|37[056]0|47[56]0))$")]
    private static partial Regex Documented();

    // Office and photo printers have parts these lists do not cover.
    [GeneratedRegex(@"^(L|ET-)\d")]
    private static partial Regex Tank();

    public string Model { get; }
    /// <summary>False when the database does not say where this model keeps its errors.</summary>
    public bool Known { get; }
    public IReadOnlyList<FatalRow> Rows { get; }
    /// <summary>Whether a meaning shown comes from the list of another model.</summary>
    public bool Likely { get; }

    public FatalErrors(JsonObject info, string database)
    {
        Model = info.Str("model") ?? "";
        var logged = info.Items("fatal_errors").ToList();
        Known = logged.Count > 0;
        var bytes = CodeBytes(database, Model);
        var rows = new List<FatalRow>();
        foreach (var error in logged)
        {
            if (error.Num("code") is not { } code || code == 0) continue;
            var kind = error.Str("kind") ?? "";
            var (shown, key) = code < 0 ? (Lang.T("unread"), null) : Read(kind, (int)code, bytes);
            if (!Tank().IsMatch(Model)) key = null;
            Likely |= key is not null && !Documented().IsMatch(Model);
            rows.Add(new FatalRow(Texts.Kind(kind), error.Num("slot"), shown, code < 0 ? "" : key is null ? Lang.T("fatal.unknown") : Meaning(key)));
        }
        Rows = rows;
    }

    static (string Shown, string? Key) Read(string kind, int code, int? bytes)
    {
        var part = kind switch { "printer" => 0, "scanner" => 1, "general" => 2, _ => -1 };
        if (bytes == 2 && part >= 0)
        {
            var full = part * 100000 + code;
            return ($"{full:D6}", SixDigits.GetValueOrDefault(full));
        }
        var list = bytes != 1 ? null : part == 0 ? OneByte : part == 1 ? OneByteScanner : null;
        return ($"0x{code:X2}", list?.GetValueOrDefault(code));
    }

    /// <summary>"part fault" is a sentence made of two texts; a single word is a text of its own.</summary>
    static string Meaning(string key) =>
        key.Split(' ') is [var part, var fault] ? $"{Lang.T("fatal.part." + part)}: {Lang.T("fatal.fault." + fault)}" : Lang.T("fatal." + key);

    /// <summary>How many bytes the model keeps for each printer error, which tells the two code lists apart; null when unknown.</summary>
    static int? CodeBytes(string database, string model)
    {
        try
        {
            var root = JsonNode.Parse(File.ReadAllText(database));
            var entry = root?["models"]?[model];
            // An entry's own keys win over those of its family.
            var owner = entry?["fatal"] is not null || entry.Str("spec") is not { } name ? entry : root?["specs"]?[name];
            return (owner.Items("fatal").FirstOrDefault(f => f.Str("kind") == "printer")?["addresses"] as JsonArray)?.Count;
        }
        catch (Exception e) when (e is IOException or JsonException or InvalidOperationException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
