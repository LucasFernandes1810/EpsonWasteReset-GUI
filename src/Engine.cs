using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace EwrGui;

/// <summary>The outcome of one ewr run: its final "result" line.</summary>
public sealed record EngineResult(bool Ok, string? Code, string? Error, JsonObject Data);

/// <summary>
/// Drives ewr.exe through its documented --json contract (docs/json-output.md).
/// All protocol work, gates, backups and read-backs stay in the engine.
/// </summary>
public sealed class Engine
{
    public string Exe { get; }
    public string Folder => Path.GetDirectoryName(Exe)!;
    public string? Version { get; private set; }
    public long? Contract { get; private set; }

    public event Action<string>? Log;
    public event Action<JsonObject>? Progress;

    public Engine(string exe) => Exe = Path.GetFullPath(exe);

    /// <summary>EWR_ENGINE wins, then ewr.exe beside this program.</summary>
    public static string? Locate()
    {
        var configured = Environment.GetEnvironmentVariable("EWR_ENGINE");
        if (!string.IsNullOrWhiteSpace(configured) && File.Exists(configured)) return configured;
        var beside = Path.Combine(AppContext.BaseDirectory, "ewr.exe");
        return File.Exists(beside) ? beside : null;
    }

    public async Task<EngineResult> RunAsync(IEnumerable<string> args, CancellationToken cancel)
    {
        var info = new ProcessStartInfo(Exe)
        {
            WorkingDirectory = Folder,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var a in args) info.ArgumentList.Add(a);
        info.ArgumentList.Add("--json");
        Log?.Invoke($"> ewr {string.Join(' ', info.ArgumentList.Select(a => a.Contains(' ') ? $"\"{a}\"" : a))}");

        using var process = new Process { StartInfo = info };
        try { process.Start(); }
        catch (Win32Exception e) { return Fail("start_failed", e.Message); }

        process.StandardInput.Close();
        using var kill = cancel.Register(() =>
        {
            try { process.Kill(); } catch (Exception e) when (e is InvalidOperationException or Win32Exception) { }
        });

        var errors = Task.Run(async () =>
        {
            while (await process.StandardError.ReadLineAsync() is { } line)
                if (!string.IsNullOrWhiteSpace(line)) Log?.Invoke("  " + line);
        });

        EngineResult? result = null;
        while (await process.StandardOutput.ReadLineAsync() is { } line)
        {
            JsonObject? message;
            try { message = JsonNode.Parse(line) as JsonObject; }
            catch (JsonException) { Log?.Invoke("  " + line); continue; }
            if (message is null) continue;

            // Unknown types and codes are ignored, as the contract asks.
            switch (message.Str("type"))
            {
                case "hello":
                    Version = message.Str("ewr");
                    Contract = message.Num("v");
                    break;
                case "event":
                    Log?.Invoke($"  [{message.Str("code")}] {message.Str("message")}");
                    Progress?.Invoke(message);
                    break;
                case "result":
                    result = new EngineResult(message["ok"]?.GetValue<bool>() ?? false, message.Str("error_code"),
                        message.Str("error"), message["data"] as JsonObject ?? new JsonObject());
                    break;
            }
        }
        await errors;
        await process.WaitForExitAsync();

        if (cancel.IsCancellationRequested) result = Fail("cancelled", null);
        // No result line means the engine died: the outcome is unknown.
        result ??= Fail("no_result", $"exit code {process.ExitCode}");
        Log?.Invoke(result.Ok ? "= ok" : $"= {result.Code}: {result.Error}");
        return result;
    }

    static EngineResult Fail(string code, string? error) => new(false, code, error, new JsonObject());
}

public static class JsonExtensions
{
    public static string? Str(this JsonNode? node, string key) =>
        node is JsonObject o && o[key] is JsonValue v ? (v.TryGetValue<string>(out var s) ? s : v.ToString()) : null;

    public static long? Num(this JsonNode? node, string key) =>
        node is JsonObject o && o[key] is JsonValue v && v.TryGetValue<double>(out var n) ? (long)n : null;

    public static IEnumerable<JsonObject> Items(this JsonNode? node, string key) =>
        node is JsonObject o && o[key] is JsonArray a ? a.OfType<JsonObject>() : [];
}
