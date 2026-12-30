namespace EwrGui;

/// <summary>Translates the engine's stable identifiers; an unknown one is shown as it came.</summary>
public static class Texts
{
    static string Lookup(string prefix, string? key) =>
        key is null ? "" : Lang.Has(prefix + key) ? Lang.T(prefix + key) : key;

    public static string State(string? name) => Lookup("st.", name);
    public static string Color(string? name) => name is not null && Lang.Has("color." + name.ToLowerInvariant()) ? Lang.T("color." + name.ToLowerInvariant()) : name ?? "";
    public static string Counter(string? key) => Lookup("n.", key).Replace('_', ' ');
    public static string Kind(string? kind) => Lookup("kind.", kind);
    public static string Pad(string? kind, string? name) => kind is "main" or "platen" ? Lang.T("pad." + kind) : name ?? Lang.T("pad.other");

    public static string Error(EngineResult result)
    {
        var text = Lang.T(Lang.Has("e." + result.Code) ? "e." + result.Code : "e.unknown");
        return string.IsNullOrWhiteSpace(result.Error) ? text : $"{text}\n\n{Lang.T("e.detail", result.Error)}";
    }
}
