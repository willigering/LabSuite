using System.Net;
using System.Text;
using Xunit;

namespace LabSuite.Tests;

public class KatalogTests
{
    [Fact]
    public void GenauAchtLernlabsUndEinCsharp()
    {
        Assert.Equal(8, Katalog.Alle.Count);
        Assert.Contains(Katalog.Alle, lab => lab.Name == "PowerShellLab");
        Assert.Contains(Katalog.Alle, lab => lab.Name == "FixLab");
        Assert.Single(Katalog.Alle, lab => lab.Name == "C#Lab");
        Assert.DoesNotContain(Katalog.Alle, lab => lab.Name == "SharpLab");
        Assert.DoesNotContain(Katalog.Alle, lab => lab.Name.Contains("Convy", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(Katalog.Alle, lab => lab.Name.Contains("Desk", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(Katalog.Alle, lab => lab.Name == "SQLLab");
        Assert.Contains(Katalog.Alle, lab => lab.Name == "NetLab");
        Assert.Contains(Katalog.Alle, lab => lab.Name == "LinuxLab");
        Assert.Contains(Katalog.Alle, lab => lab.Name == "JSLab");
        Assert.Contains(Katalog.Alle, lab => lab.Name == "PythonLab");
        Assert.Equal(Katalog.Alle.Count, Katalog.Alle.Select(lab => lab.Id).Distinct().Count());
    }

    [Fact]
    public void JedesLabHatEigeneFarbeKuerzelUndSymbol()
    {
        Assert.Equal(Katalog.Alle.Count, Katalog.Alle.Select(lab => lab.Farbe.ToUpperInvariant()).Distinct().Count());
        Assert.Equal(Katalog.Alle.Count, Katalog.Alle.Select(lab => lab.Kuerzel).Distinct().Count());
        Assert.Equal(Katalog.Alle.Count, Katalog.Alle.Select(lab => lab.IconDatei).Distinct().Count());
    }

    [Fact]
    public void CsharpLabNutztDasSharpLabRelease()
    {
        var lab = Katalog.Alle.Single(eintrag => eintrag.Id == "csharplab");
        Assert.Equal("C#Lab", lab.Name);
        Assert.Equal("willigering/SharpLab", lab.Repo);
        Assert.Equal("SharpLab-Setup.exe", lab.SetupName);
        Assert.Equal("SharpLab.exe", lab.ExeName);
        Assert.Equal(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\SharpLab", lab.UninstallKey);
        Assert.Equal("SharpLab", lab.StandardOrdner);
        Assert.Equal("#3FCB6E", lab.Farbe);
    }

    [Fact]
    public void FarbenStammenAusDenLabs()
    {
        Assert.Equal("#F7DF1E", Katalog.Alle.Single(lab => lab.Id == "jslab").Farbe);
        Assert.Equal("#79B5E5", Katalog.Alle.Single(lab => lab.Id == "pythonlab").Farbe);
        Assert.Equal("#3AA0FF", Katalog.Alle.Single(lab => lab.Id == "sqllab").Farbe);
        var netlab = Katalog.Alle.Single(lab => lab.Id == "netlab");
        Assert.Equal("#00D9DF", netlab.Farbe);
        Assert.Equal("willigering/NetLab", netlab.Repo);
        Assert.Equal("NetLab-Setup.exe", netlab.SetupName);
        Assert.Equal("NetLab.exe", netlab.ExeName);
        Assert.Equal("https://geringdigital.de/netlab/", netlab.Seite);
        var linuxlab = Katalog.Alle.Single(lab => lab.Id == "linuxlab");
        Assert.Equal("#F28C28", linuxlab.Farbe);
        Assert.Equal("LX", linuxlab.Kuerzel);
        Assert.Equal("willigering/LinuxLab", linuxlab.Repo);
        Assert.Equal("LinuxLab-Setup.exe", linuxlab.SetupName);
        Assert.Equal("LinuxLab.exe", linuxlab.ExeName);
        Assert.Equal("https://geringdigital.de/linuxlab/", linuxlab.Seite);
        Assert.Equal("linuxlab.ico", linuxlab.IconDatei);
        var fixlab = Katalog.Alle.Single(lab => lab.Id == "fixlab");
        Assert.Equal("#A78BFA", fixlab.Farbe);
        Assert.Equal("willigering/FixLab", fixlab.Repo);
        Assert.Equal("FixLab-Setup.exe", fixlab.SetupName);
    }

    [Fact]
    public void SuiteIstKeinLabInDerListe()
    {
        Assert.DoesNotContain(Katalog.Alle, lab => lab.Id == "labsuite");
        Assert.Equal("DEV Suite", Produkt.Name);
        Assert.Equal("LabSuite.exe", Produkt.ExeName);
        Assert.Equal("LabSuite-Setup.exe", Produkt.Suite.SetupName);
        Assert.Equal("willigering/LabSuite", Produkt.Suite.Repo);
        Assert.Equal("LabSuite/" + Produkt.Version + " (Gering Digital)", Produkt.UserAgent);
        Assert.DoesNotContain("Werkzeuge", Produkt.Name, StringComparison.OrdinalIgnoreCase);
    }
}

public class VersionenTests
{
    [Theory]
    [InlineData("1.0.27", "1.0.26", 1)]
    [InlineData("v1.0.26", "1.0.26", 0)]
    [InlineData("1.0.26.0", "1.0.26", 0)]
    [InlineData("0.1.0", "0.2.0", -1)]
    [InlineData("0.2.0", "0.1.9", 1)]
    public void VergleichtDreistellig(string a, string b, int erwartet)
    {
        Assert.Equal(erwartet, Math.Sign(Versionen.Compare(a, b)));
    }

    [Fact]
    public void IstNeuerNurWennDieFreigabeHoeherIst()
    {
        Assert.True(Versionen.IstNeuer("1.0.27", "v1.0.26"));
        Assert.False(Versionen.IstNeuer("0.1.0", "0.1.0"));
        Assert.False(Versionen.IstNeuer(null, "0.1.0"));
        Assert.False(Versionen.IstNeuer("0.2.0", ""));
    }
}

public class StatusTests
{
    [Fact]
    public void Zustaende()
    {
        Assert.Equal(LabZustand.NichtInstalliert, StatusLogik.Bewerten(true, false, null, "0.1.0", false, false));
        Assert.Equal(LabZustand.Installiert, StatusLogik.Bewerten(true, true, "0.1.0", "0.1.0", false, false));
        Assert.Equal(LabZustand.UpdateVerfuegbar, StatusLogik.Bewerten(true, true, "0.1.0", "0.2.0", false, false));
        Assert.Equal(LabZustand.DownloadLaeuft, StatusLogik.Bewerten(true, true, "0.1.0", "0.2.0", true, false));
        Assert.Equal(LabZustand.Fehler, StatusLogik.Bewerten(true, false, null, null, false, true));
        Assert.Equal(LabZustand.NochNichtVeroeffentlicht, StatusLogik.Bewerten(false, false, null, null, false, false));
        Assert.Equal(LabZustand.Installiert, StatusLogik.Bewerten(false, true, "0.1.0", null, false, false));
    }
}

public class InstallationTests
{
    [Fact]
    public void RegistryUndExeErgebenDieInstallation()
    {
        var lab = Katalog.Alle.Single(eintrag => eintrag.Id == "jslab");
        var befund = Installation.Lesen(lab, (key, name) =>
        {
            if (key == lab.UninstallKey && name == "DisplayVersion") return "0.1.0";
            if (key == lab.UninstallKey && name == "InstallLocation") return @"C:\Labs\JSLab";
            if (key == lab.UninstallKey && name == "QuietUninstallString") return "\"C:\\Labs\\JSLab\\Uninstall.exe\" /S";
            return null;
        }, pfad => pfad == @"C:\Labs\JSLab\JSLab.exe", _ => null);

        Assert.True(befund.ExeDa);
        Assert.True(befund.RegistryDa);
        Assert.Equal("0.1.0", befund.Version);
        Assert.Equal(@"C:\Labs\JSLab\JSLab.exe", befund.ExePfad);
        Assert.Contains("Uninstall.exe", befund.QuietUninstall);
    }

    [Fact]
    public void DebugExeOhneRegistryZaehltNicht()
    {
        var lab = Katalog.Alle.Single(eintrag => eintrag.Id == "sqllab");
        var befund = Installation.Lesen(lab, (_, _) => null, _ => true, _ => "0.0.1");
        Assert.False(befund.ExeDa);
        Assert.False(befund.RegistryDa);
    }

    [Fact]
    public void DateiversionSpringtEinWennDisplayVersionFehlt()
    {
        var lab = Katalog.Alle.Single(eintrag => eintrag.Id == "pythonlab");
        var befund = Installation.Lesen(lab, (key, name) =>
        {
            if (key == lab.AppKey && name == "InstallDir") return @"D:\Labs\PythonLab";
            return null;
        }, pfad => pfad == @"D:\Labs\PythonLab\PythonLab.exe", _ => "0.2.0+abcd");
        Assert.True(befund.ExeDa);
        Assert.Equal("0.2.0+abcd", befund.Version);
    }

    [Fact]
    public void NeuinstallationSetztDenOrdnerOhneAnfuehrungszeichen()
    {
        var ziel = Installation.Zielordner(@"C:\Users\A\AppData\Local\Programs\", "JSLab");
        var neu = InstallBefehl.Argumente(false, ziel);
        var update = InstallBefehl.Argumente(true, ziel);
        Assert.Equal(@"C:\Users\A\AppData\Local\Programs\JSLab", ziel);
        Assert.Equal(@"/S /D=C:\Users\A\AppData\Local\Programs\JSLab", neu);
        Assert.Equal("/S", update);
        Assert.DoesNotContain("\"", neu);
    }

    [Fact]
    public void QuietUninstallWirdGesplittetUndLoeschtKeinAppData()
    {
        var (datei, argumente) = BefehlTeilen.Teilen("\"C:\\Labs\\JSLab\\Uninstall.exe\" /S");
        Assert.Equal(@"C:\Labs\JSLab\Uninstall.exe", datei);
        Assert.Equal("/S", argumente);
        Assert.DoesNotContain("AppData", datei + argumente);
        Assert.True(DatenSchutz.IstGeschuetzt("CSharpLernen"));
        Assert.True(DatenSchutz.IstGeschuetzt("JSLab"));
        Assert.True(DatenSchutz.IstGeschuetzt("NetLab"));
        Assert.True(DatenSchutz.IstGeschuetzt("LinuxLab"));
        Assert.True(DatenSchutz.IstGeschuetzt("FixLab"));
        Assert.True(DatenSchutz.IstGeschuetzt("PowerShellLab"));
        Assert.False(DatenSchutz.IstGeschuetzt("DeskRecall"));
    }
}

public class SuiteUpdateStartTests
{
    [Fact]
    public void SkriptWartetUndStartetUeberShellExecute()
    {
        var skript = SuiteUpdateStart.Skript;
        Assert.Contains("LABSUITE_PID", skript);
        Assert.Contains("LABSUITE_SETUP", skript);
        Assert.Contains("LABSUITE_ARGS", skript);
        Assert.Contains("LABSUITE_EXE", skript);
        Assert.Contains("UseShellExecute = $true", skript);
        Assert.Contains("WaitForExit", skript);
        Assert.DoesNotContain("Zone.Identifier", skript);
        Assert.DoesNotContain("cmd.exe", skript);
        Assert.DoesNotContain("start /D", skript);
        var fehlen = skript.IndexOf("Setup-Datei fehlt", StringComparison.Ordinal);
        var suite = skript.IndexOf("$app.UseShellExecute = $true", StringComparison.Ordinal);
        Assert.True(fehlen >= 0 && suite > fehlen);
    }

    [Fact]
    public void ProzessGibtArgumenteUnveraendertWeiter()
    {
        var argumente = @"/S /D=C:\Users\A B\Programs\LabSuite";
        var psi = SuiteUpdateStart.Prozess(
            @"C:\Temp\LabSuite\suite-update.ps1",
            4242,
            @"C:\Temp\LabSuite\downloads\labsuite\LabSuite-Setup.exe",
            argumente,
            @"C:\Users\A B\Programs\LabSuite\LabSuite.exe");
        Assert.Equal("4242", psi.Environment["LABSUITE_PID"]);
        Assert.Equal(argumente, psi.Environment["LABSUITE_ARGS"]);
        Assert.Equal(@"C:\Temp\LabSuite\downloads\labsuite\LabSuite-Setup.exe", psi.Environment["LABSUITE_SETUP"]);
        Assert.Equal(@"C:\Users\A B\Programs\LabSuite\LabSuite.exe", psi.Environment["LABSUITE_EXE"]);
        Assert.Contains("-File \"", psi.Arguments);
        Assert.False(psi.UseShellExecute);
        Assert.DoesNotContain("start ", psi.Arguments);
    }

    [Fact]
    public void AnfuehrungszeichenImPfadWerdenAbgelehnt()
    {
        Assert.False(SuiteUpdateStart.PfadeTragbar("C:\\a\"b\\LabSuite-Setup.exe", @"C:\Lab\LabSuite.exe", "/S"));
        Assert.False(SuiteUpdateStart.PfadeTragbar(@"C:\Temp\LabSuite-Setup.exe", @"C:\Lab\LabSuite.exe", "/S \"x\""));
        Assert.True(SuiteUpdateStart.PfadeTragbar(
            @"C:\Temp\LabSuite-Setup.exe",
            @"C:\Users\A B\Programs\LabSuite\LabSuite.exe",
            "/S"));
    }

    [Fact]
    public void SchreibeSkriptLegtDieDateiAn()
    {
        var ordner = Path.Combine(Path.GetTempPath(), "labsuite-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var pfad = SuiteUpdateStart.SchreibeSkript(ordner);
            Assert.Equal(SuiteUpdateStart.SkriptDateiName, Path.GetFileName(pfad));
            var text = File.ReadAllText(pfad);
            Assert.Equal(SuiteUpdateStart.Skript, text);
            Assert.Equal((byte)0xEF, File.ReadAllBytes(pfad)[0]);
        }
        finally
        {
            if (Directory.Exists(ordner))
                Directory.Delete(ordner, true);
        }
    }
}

public class TextTests
{
    [Fact]
    public void FarbwortUndSucheUndGroesse()
    {
        var teile = TextTeilen.Farbwort("Der interaktive JavaScript-Trainer", "JavaScript");
        Assert.Equal("Der interaktive ", teile.Davor);
        Assert.Equal("JavaScript", teile.Wort);
        Assert.Equal("-Trainer", teile.Danach);
        Assert.True(Filter.Passt("JSLab", "Trainer", "JavaScript lernen", "JS", true, false, "java"));
        Assert.False(Filter.Passt("JSLab", "Trainer", "JavaScript lernen", "JS", false, true, ""));
        Assert.True(Filter.Passt("SQLLab", "SQL", "Datenbanken", "SQL", true, true, "daten"));
        Assert.Equal("42 MB von 88 MB", GroessenText.Fortschritt(42L * 1048576, 88L * 1048576));
        Assert.Equal("11 MB", GroessenText.Kurz((long)Math.Round(10.5 * 1048576)));
        Assert.Equal("0,5 MB", GroessenText.Kurz(524288));
    }
}

public class HashTests
{
    [Fact]
    public void DigestUndSidecarUndDatei()
    {
        var daten = Encoding.UTF8.GetBytes("lab");
        var hash = HashPruefung.Sha256(daten);
        Assert.Equal(64, hash.Length);
        Assert.True(HashPruefung.Gleich(hash, hash.ToUpperInvariant()));
        Assert.Equal(hash, HashPruefung.AusDigest("sha256:" + hash));
        Assert.Equal(hash, HashPruefung.AusSidecar(hash + "  LabSuite-Setup.exe\r\n"));
        var konflikt = HashPruefung.Erwarten("sha256:" + new string('a', 64), hash + "\n");
        Assert.True(konflikt.Konflikt);
        var nurDigest = HashPruefung.Erwarten("sha256:" + hash, null);
        Assert.True(nurDigest.Vorhanden);
        Assert.Equal(hash, nurDigest.Hex);

        var pfad = Path.Combine(Path.GetTempPath(), "labsuite-hash-" + Guid.NewGuid().ToString("N") + ".bin");
        File.WriteAllBytes(pfad, daten);
        try
        {
            Assert.Equal(hash, HashPruefung.Sha256Datei(pfad));
        }
        finally
        {
            File.Delete(pfad);
        }
    }
}

public class EinstellungenTests
{
    [Fact]
    public void Roundtrip()
    {
        var ordner = Path.Combine(Path.GetTempPath(), "labsuite-test-" + Guid.NewGuid().ToString("N"));
        var pfad = Path.Combine(ordner, "einstellungen.json");
        try
        {
            var original = new Einstellungen
            {
                InstallationsOrt = @"D:\Labs",
                UpdateBeimStart = false
            };
            original.Speichern(pfad);
            var geladen = Einstellungen.Laden(pfad);
            Assert.Equal(@"D:\Labs", geladen.InstallationsOrt);
            Assert.False(geladen.UpdateBeimStart);

            File.WriteAllText(pfad, "{");
            var fallback = Einstellungen.Laden(pfad);
            Assert.True(fallback.UpdateBeimStart);
            Assert.EndsWith("Programs", fallback.InstallationsOrt);
        }
        finally
        {
            if (Directory.Exists(ordner))
                Directory.Delete(ordner, true);
        }
    }
}

public class ReleaseTests
{
    [Fact]
    public void LiestInstallerUndIgnoriertVorabversionen()
    {
        var lab = Katalog.Alle.Single(eintrag => eintrag.Id == "jslab");
        var json = """
        {
          "tag_name": "v0.1.0",
          "prerelease": false,
          "assets": [
            {
              "name": "JSLab-Setup.exe",
              "browser_download_url": "https://example.test/JSLab-Setup.exe",
              "size": 88,
              "digest": "sha256:aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
            },
            {
              "name": "JSLab-Setup.exe.sha256",
              "browser_download_url": "https://example.test/JSLab-Setup.exe.sha256"
            }
          ]
        }
        """;
        var info = ReleaseLesen.AusJson(lab, json);
        Assert.True(info.Veroeffentlicht);
        Assert.Equal("0.1.0", info.Version);
        Assert.Equal("https://example.test/JSLab-Setup.exe", info.SetupUrl);
        Assert.Equal(88, info.SetupGroesse);
        Assert.Contains("JSLab-Setup.exe.sha256", info.ShaUrl);

        var vorab = json.Replace("\"prerelease\": false", "\"prerelease\": true", StringComparison.Ordinal);
        Assert.False(ReleaseLesen.AusJson(lab, vorab).Veroeffentlicht);
    }

    [Fact]
    public async Task NichtGefundenUndUserAgent()
    {
        var gesehen = "";
        var handler = new StubHandler(anfrage =>
        {
            gesehen = anfrage.Headers.UserAgent.ToString();
            return new HttpResponseMessage(HttpStatusCode.NotFound);
        });
        var http = new HttpClient(handler);
        http.DefaultRequestHeaders.UserAgent.ParseAdd(Produkt.UserAgent);
        var client = new GithubReleases(http);
        var info = await client.Latest(Katalog.Alle.Single(lab => lab.Id == "sqllab"), CancellationToken.None);
        Assert.False(info.Veroeffentlicht);
        Assert.Contains("LabSuite/" + Produkt.Version, gesehen);
    }

    [Fact]
    public async Task DownloadSchreibtDieDatei()
    {
        var inhalt = Encoding.UTF8.GetBytes("installer");
        var handler = new StubHandler(_ =>
        {
            var antwort = new HttpResponseMessage(HttpStatusCode.OK);
            antwort.Content = new ByteArrayContent(inhalt);
            return antwort;
        });
        var ziel = Path.Combine(Path.GetTempPath(), "labsuite-dl-" + Guid.NewGuid().ToString("N") + ".bin");
        try
        {
            var fortschritt = new Direkt((stand) => { });
            await DateiDownload.Laden(new HttpClient(handler), "https://example.test/datei", ziel, fortschritt, CancellationToken.None);
            Assert.Equal(inhalt.Length, fortschritt.Bisher);
            Assert.Equal(inhalt, File.ReadAllBytes(ziel));
        }
        finally
        {
            if (File.Exists(ziel))
                File.Delete(ziel);
        }
    }

    private sealed class Direkt : IProgress<(long Bisher, long Gesamt)>
    {
        public long Bisher;
        public Direkt(Action<(long, long)> _ ) { }
        public void Report((long Bisher, long Gesamt) value) => Bisher = value.Bisher;
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _antwort;
        public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> antwort) => _antwort = antwort;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(_antwort(request));
    }
}
