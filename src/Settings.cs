using System.IO;
using System.Text.Json;

namespace EwrGui;

/// <summary>What the interface remembers between runs, in %LOCALAPPDATA%\EWR.</summary>
public sealed class Settings
{
    public string? Language { get; set; }
    public string Theme { get; set; } = "system";
    /// <summary>"stable" or "experimental"; null until chosen, and then it follows the version in use.</summary>
    public string? Channel { get; set; }

    public static string Folder => Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA")
        ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EWR");
    static string File_ => Path.Combine(Folder, "gui-settings.json");

    public static Settings Load()
    {
        try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(File_)) ?? new(); }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { return new(); }
    }

    // Losing a preference is not worth interrupting anyone.
    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(File_, JsonSerializer.Serialize(this));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
