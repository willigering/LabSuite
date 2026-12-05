using System.Net;
using System.Text.Json;

namespace LabSuite;

public sealed class ReleaseInfo
{
    public bool Veroeffentlicht { get; init; }
    public string Tag { get; init; }
    public string Version { get; init; }
    public string SetupUrl { get; init; }
    public long SetupGroesse { get; init; }
    public string Digest { get; init; }
    public string ShaUrl { get; init; }
    public string Fehler { get; init; }

    public static ReleaseInfo Unveroeffentlicht()
    {
        return new ReleaseInfo { Veroeffentlicht = false };
    }

    public static ReleaseInfo MitFehler(string text)
    {
        return new ReleaseInfo { Veroeffentlicht = true, Fehler = text };
    }
}

public static class ReleaseLesen
{
    public static ReleaseInfo AusJson(LabEintrag lab, string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return ReleaseInfo.MitFehler("Die Versionsangabe von GitHub war leer.");
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.TryGetProperty("prerelease", out var pre) && pre.ValueKind == JsonValueKind.True)
                return ReleaseInfo.Unveroeffentlicht();
            var tag = root.TryGetProperty("tag_name", out var tagEl) ? tagEl.GetString() : "";
            string setupUrl = null;
            long groesse = 0;
            string digest = null;
            string shaUrl = null;
            if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
            {
                foreach (var asset in assets.EnumerateArray())
                {
                    var name = asset.TryGetProperty("name", out var nameEl) ? nameEl.GetString() : "";
                    if (string.IsNullOrEmpty(name))
                        continue;
                    if (string.Equals(name, lab.SetupName, StringComparison.OrdinalIgnoreCase))
                    {
                        setupUrl = asset.TryGetProperty("browser_download_url", out var urlEl) ? urlEl.GetString() : null;
                        if (asset.TryGetProperty("size", out var sizeEl) && sizeEl.TryGetInt64(out var size))
                            groesse = size;
                        if (asset.TryGetProperty("digest", out var digestEl))
                            digest = digestEl.GetString();
                    }
                    else if (string.Equals(name, lab.SetupName + ".sha256", StringComparison.OrdinalIgnoreCase))
                    {
                        shaUrl = asset.TryGetProperty("browser_download_url", out var urlEl) ? urlEl.GetString() : null;
                    }
                }
            }
            if (string.IsNullOrEmpty(setupUrl))
                return ReleaseInfo.MitFehler("Für diese Version gibt es noch keinen Installer.");
            return new ReleaseInfo
            {
                Veroeffentlicht = true,
                Tag = tag ?? "",
                Version = Versionen.OhneV(tag),
                SetupUrl = setupUrl,
                SetupGroesse = groesse,
                Digest = digest,
                ShaUrl = shaUrl
            };
        }
        catch (JsonException)
        {
            return ReleaseInfo.MitFehler("Die Versionsangabe von GitHub ließ sich nicht lesen.");
        }
    }
}

public sealed class GithubReleases
{
    private readonly HttpClient _http;

    public GithubReleases(HttpClient http)
    {
        _http = http;
    }

    public static HttpClient Erzeugen()
    {
        var http = new HttpClient();
        http.DefaultRequestHeaders.UserAgent.ParseAdd(Produkt.UserAgent);
        http.Timeout = TimeSpan.FromMinutes(20);
        return http;
    }

    public async Task<ReleaseInfo> Latest(LabEintrag lab, CancellationToken ct)
    {
        if (lab == null || string.IsNullOrWhiteSpace(lab.Repo))
            return ReleaseInfo.Unveroeffentlicht();
        var url = "https://api.github.com/repos/" + lab.Repo.Trim().Trim('/') + "/releases/latest";
        try
        {
            using var anfrage = new HttpRequestMessage(HttpMethod.Get, url);
            anfrage.Headers.Accept.ParseAdd("application/vnd.github+json");
            anfrage.Headers.TryAddWithoutValidation("X-GitHub-Api-Version", "2022-11-28");
            using var antwort = await _http.SendAsync(anfrage, ct).ConfigureAwait(false);
            if (antwort.StatusCode == HttpStatusCode.NotFound)
                return ReleaseInfo.Unveroeffentlicht();
            var code = (int)antwort.StatusCode;
            if (code == 403 || code == 429)
                return ReleaseInfo.MitFehler("GitHub ist gerade nicht erreichbar (zu viele Anfragen). Bitte später erneut prüfen.");
            if (!antwort.IsSuccessStatusCode)
                return ReleaseInfo.MitFehler("Die Versionsabfrage ist fehlgeschlagen (" + code + ").");
            var json = await antwort.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            return ReleaseLesen.AusJson(lab, json);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (HttpRequestException)
        {
            return ReleaseInfo.MitFehler("Keine Verbindung zu GitHub. Bitte die Internetverbindung prüfen.");
        }
    }

    public async Task<string> Text(string url, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(url))
            return null;
        using var antwort = await _http.GetAsync(url, ct).ConfigureAwait(false);
        if (!antwort.IsSuccessStatusCode)
            return null;
        return await antwort.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
    }
}

public static class DateiDownload
{
    public static async Task Laden(HttpClient http, string url, string ziel, IProgress<(long Bisher, long Gesamt)> fortschritt, CancellationToken ct)
    {
        var ordner = Path.GetDirectoryName(ziel);
        if (!string.IsNullOrEmpty(ordner))
            Directory.CreateDirectory(ordner);
        using var antwort = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        antwort.EnsureSuccessStatusCode();
        var gesamt = antwort.Content.Headers.ContentLength ?? -1;
        using var eingang = await antwort.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        using var ausgang = new FileStream(ziel, FileMode.Create, FileAccess.Write, FileShare.None);
        var puffer = new byte[81920];
        long bisher = 0;
        int n;
        while ((n = await eingang.ReadAsync(puffer, ct).ConfigureAwait(false)) > 0)
        {
            await ausgang.WriteAsync(puffer.AsMemory(0, n), ct).ConfigureAwait(false);
            bisher += n;
            fortschritt?.Report((bisher, gesamt));
        }
    }
}
