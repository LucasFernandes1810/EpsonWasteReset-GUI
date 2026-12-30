using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace EwrGui;

/// <summary>
/// A release to offer. Url and Sha256 are null when it cannot be installed from here. IsReturn: a
/// stable release older than the experimental one in use, for whoever went back to the stable channel.
/// </summary>
public sealed record Release(string Version, string? Url, string? Sha256, string Page, bool IsInterface, bool IsReturn = false)
{
    public bool IsExperimental => IsInterface && Build.Parse(Version) is { IsExperimental: true };
}

/// <summary>A version such as 1.5.0, or 1.5.0-dev.2 for an experimental one, which comes before 1.5.0 itself.</summary>
public readonly record struct Build(Version Number, int Dev) : IComparable<Build>
{
    const int Final = int.MaxValue;

    public bool IsExperimental => Dev != Final;

    public static Build? Parse(string? text)
    {
        var match = Regex.Match(text ?? "", @"^v?([0-9.]+)(?:-dev\.([0-9]{1,6}))?$");
        if (!match.Success || !Version.TryParse(match.Groups[1].Value, out var number)) return null;
        return new Build(number, match.Groups[2].Success ? int.Parse(match.Groups[2].Value) : Final);
    }

    public int CompareTo(Build other) => Number.CompareTo(other.Number) is not 0 and var order ? order : Dev.CompareTo(other.Dev);
}

/// <summary>Finds and installs newer releases, of this interface and of the EWR engine, from their GitHub repositories.</summary>
public static class Updates
{
    // By number, not name: a renamed account or repository keeps it, and nobody else can take it over.
    const string InterfaceApi = "https://api.github.com/repositories/1509123595/releases";
    const string EngineApi = "https://api.github.com/repos/RxNaison/Epson-Waste-Reset/releases/latest";
    const string Downloads = "https://github.com/";
    const long MaxBytes = 200 << 20;
    static readonly string[] Files = ["ewr.exe", "database.json"];

    /// <summary>This interface's own version. The build appends "+commit", which is dropped.</summary>
    public static string Interface { get; } = typeof(Updates).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];

    public static bool IsExperimental { get; } = Build.Parse(Interface) is { IsExperimental: true };

    /// <summary>Only an installed copy can be updated by running setup again.</summary>
    static bool Installed => File.Exists(Path.Combine(AppContext.BaseDirectory, "unins000.exe"));

    /// <summary>GitHub's "latest" is never a pre-release, so the stable channel cannot see the experimental ones.</summary>
    public static Task<Release?> NewInterfaceAsync(bool experimental) =>
        NewerAsync(InterfaceApi + (experimental ? "?per_page=30" : "/latest"), _ => "EWR-Setup.exe", Interface, true, Installed);

    /// <summary>The engine writes to printers: only its stable releases, whatever the channel.</summary>
    public static Task<Release?> NewEngineAsync(string? current) => NewerAsync(EngineApi, tag => $"EWR-{tag}-win.zip", current, false, true);

    static HttpClient Client(TimeSpan timeout)
    {
        var http = new HttpClient { Timeout = timeout };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("EWR-GUI");
        return http;
    }

    /// <summary>
    /// The latest release when it is newer than <paramref name="current"/>, or when it is the stable one to
    /// return to; null when it is neither, or GitHub is out of reach. The address may give one release or a list.
    /// </summary>
    static async Task<Release?> NewerAsync(string api, Func<string, string> assetName, string? current, bool isInterface, bool installable)
    {
        if (Build.Parse(current) is not { } mine) return null;
        try
        {
            using var http = Client(TimeSpan.FromSeconds(10));
            var answer = JsonNode.Parse(await http.GetStringAsync(api));
            var release = answer is JsonArray list ? list.Where(r => Build.Parse(r.Str("tag_name")) is not null).MaxBy(r => Build.Parse(r.Str("tag_name"))) : answer;
            var tag = release.Str("tag_name") ?? "";
            var version = tag.TrimStart('v');
            var page = release.Str("html_url");
            if (Build.Parse(tag) is not { } latest || page?.StartsWith(Downloads) != true) return null;
            var older = latest.CompareTo(mine) <= 0;
            if (older && (latest.IsExperimental || !mine.IsExperimental || answer is JsonArray)) return null;

            var asset = release.Items("assets").FirstOrDefault(a => a.Str("name") == assetName(tag));
            var url = asset.Str("browser_download_url");
            var digest = asset.Str("digest");
            return installable && url?.StartsWith(Downloads) == true && digest?.StartsWith("sha256:") == true
                ? new Release(version, url, digest["sha256:".Length..], page, isInterface, older)
                : new Release(version, null, null, page, isInterface, older);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException) { return null; }
    }

    /// <summary>
    /// Downloads this interface's setup, checks it and starts it. On null the caller must close the
    /// program: setup waits for that, replaces the files and opens it again.
    /// </summary>
    public static async Task<string?> StartSetupAsync(Release release, IProgress<double> progress, CancellationToken cancel)
    {
        var folder = Path.Combine(Path.GetTempPath(), "EWR-GUI");
        var setup = Path.Combine(folder, "EWR-Setup.exe");
        try
        {
            Directory.CreateDirectory(folder);
            await DownloadAsync(release.Url!, setup, progress, cancel);
            // Held open for reading from the check to the start, so what was checked is what runs.
            await using var file = new FileStream(setup, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (!await MatchesAsync(file, release, cancel)) return "u.hash";
            cancel.ThrowIfCancellationRequested();
            using var process = Process.Start(new ProcessStartInfo(setup) { ArgumentList = { "/SILENT", "/NORESTART", $"/LANG={Lang.Code}", "/atualizar=1" } });
            return process is null ? "u.setup" : null;
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested) { return "s.cancelled"; }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or HttpIOException) { return "u.network"; }
        catch (InvalidDataException) { return "u.content"; }
        catch (Win32Exception) { return "u.setup"; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return "u.write"; }
    }

    static async Task<bool> MatchesAsync(Stream file, Release release, CancellationToken cancel) =>
        Convert.ToHexString(await SHA256.HashDataAsync(file, cancel)).Equals(release.Sha256, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Downloads the release, checks it, tries it, and only then swaps it in, keeping the
    /// previous files as *.anterior. Returns null on success, or the text key of what went wrong;
    /// the engine in use is untouched in that case.
    /// </summary>
    public static async Task<string?> InstallEngineAsync(Release release, string folder, IProgress<double> progress, CancellationToken cancel)
    {
        var staging = Path.Combine(folder, "atualizacao");
        try
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true);
            Directory.CreateDirectory(staging);
            var zip = Path.Combine(staging, "ewr.zip");
            await DownloadAsync(release.Url!, zip, progress, cancel);

            await using (var file = File.OpenRead(zip))
                if (!await MatchesAsync(file, release, cancel)) return "u.hash";

            using (var archive = ZipFile.OpenRead(zip))
                foreach (var name in Files)
                {
                    // Only these two, by name: no path from the archive is ever used.
                    var entry = archive.Entries.FirstOrDefault(e => e.Name == name);
                    if (entry is null || entry.Length > MaxBytes) return "u.content";
                    entry.ExtractToFile(Path.Combine(staging, name));
                }

            // A read-only listing proves it starts here and still speaks our contract.
            var candidate = new Engine(Path.Combine(staging, "ewr.exe"));
            await candidate.RunAsync(["--list", "--no-update"], cancel);
            cancel.ThrowIfCancellationRequested();
            if (candidate.Version != release.Version || candidate.Contract != 1) return "u.engine";

            // The engine's own run lock: never swap under a run driving a printer.
            if (Mutex.TryOpenExisting(@"Local\EpsonWasteReset.PrinterRun", out var running))
            {
                running.Dispose();
                return "e.another_run";
            }
            Swap(staging, folder);
            // Setup reads this, so that it never puts an older engine over this one.
            File.WriteAllText(Path.Combine(folder, "motor.txt"), release.Version);
            return null;
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested) { return "s.cancelled"; }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or HttpIOException) { return "u.network"; }
        catch (InvalidDataException) { return "u.content"; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return "u.write"; }
        finally
        {
            await RemoveAsync(staging);
        }
    }

    // Windows can hold a program for a moment after it exits. What still stays is cleared by the next update.
    static async Task RemoveAsync(string folder)
    {
        for (var attempt = 0; attempt < 10 && Directory.Exists(folder); attempt++)
        {
            try { Directory.Delete(folder, recursive: true); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { await Task.Delay(300); }
        }
    }

    static async Task DownloadAsync(string url, string path, IProgress<double> progress, CancellationToken cancel)
    {
        using var http = Client(TimeSpan.FromMinutes(10));
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancel);
        response.EnsureSuccessStatusCode();
        var total = response.Content.Headers.ContentLength;
        await using var source = await response.Content.ReadAsStreamAsync(cancel);
        await using var target = File.Create(path);
        var buffer = new byte[81920];
        long done = 0;
        for (int read; (read = await source.ReadAsync(buffer, cancel)) > 0;)
        {
            done += read;
            if (done > MaxBytes) throw new InvalidDataException();
            await target.WriteAsync(buffer.AsMemory(0, read), cancel);
            if (total > 0) progress.Report(100.0 * done / total.Value);
        }
    }

    // Both files or neither.
    static void Swap(string staging, string folder)
    {
        var swapped = new List<string>();
        try
        {
            foreach (var name in Files)
            {
                var current = Path.Combine(folder, name);
                if (File.Exists(current)) File.Move(current, current + ".anterior", overwrite: true);
                swapped.Add(current);
                File.Move(Path.Combine(staging, name), current);
            }
        }
        catch
        {
            foreach (var current in swapped.Where(c => File.Exists(c + ".anterior")))
                File.Move(current + ".anterior", current, overwrite: true);
            throw;
        }
    }
}
