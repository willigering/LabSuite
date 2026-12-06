using Xunit;

namespace LabSuite.Tests;

public class DevSuiteTests
{
    [Fact]
    public void JedeKachelNutztTitelbildUndLogo()
    {
        foreach (var lab in Katalog.Alle)
        {
            Assert.False(string.IsNullOrWhiteSpace(lab.TitelDatei));
            Assert.EndsWith(".png", lab.TitelDatei, StringComparison.OrdinalIgnoreCase);
            Assert.False(string.IsNullOrWhiteSpace(lab.IconDatei));
            Assert.False(lab.TitelIstKachel);
            Assert.DoesNotContain("Werkzeuge", lab.Kurz ?? "", StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void AnsichtFilterTrenntInstalliertUndUpdates()
    {
        Assert.True(Filter.Passt("JSLab", "", "JavaScript lernen", "JS", true, false, AppAnsicht.Installiert, ""));
        Assert.False(Filter.Passt("JSLab", "", "JavaScript lernen", "JS", false, false, AppAnsicht.Installiert, ""));
        Assert.True(Filter.Passt("C#Lab", "", "C# und .NET", "C#", true, true, AppAnsicht.Updates, ""));
        Assert.False(Filter.Passt("C#Lab", "", "C# und .NET", "C#", true, false, AppAnsicht.Updates, "sql"));
        Assert.True(Filter.Passt("SQLLab", "SQL", "SQL und Datenbanken", "SQL", false, false, AppAnsicht.Alle, "daten"));
    }

    [Fact]
    public void PortabelNurBeiPassenderExeUndNichtVorDerVerwaltetenInstallation()
    {
        var lab = Katalog.Alle.Single(eintrag => eintrag.Id == "sqllab");
        Assert.True(Installation.IstErwarteteExe(lab.ExeName, @"D:\Portable\SQLLab.exe", _ => true));
        Assert.False(Installation.IstErwarteteExe(lab.ExeName, @"D:\Portable\Anderes.exe", _ => true));
        Assert.False(Installation.IstErwarteteExe(lab.ExeName, @"D:\Portable\SQLLab.exe", _ => false));

        var nurPortabel = Installation.Lesen(lab, (_, _) => null, pfad => pfad == @"D:\Portable\SQLLab.exe", _ => "0.3.0", @"D:\Portable\SQLLab.exe");
        Assert.True(nurPortabel.ExeDa);
        Assert.True(nurPortabel.Portable);
        Assert.Null(nurPortabel.QuietUninstall);
        Assert.Equal("0.3.0", nurPortabel.Version);

        var verwaltet = Installation.Lesen(lab, (key, name) =>
        {
            if (key == lab.UninstallKey && name == "InstallLocation") return @"C:\Labs\SQLLab";
            if (key == lab.UninstallKey && name == "QuietUninstallString") return "\"C:\\Labs\\SQLLab\\Uninstall.exe\" /S";
            if (key == lab.UninstallKey && name == "DisplayVersion") return "0.2.0";
            return null;
        }, pfad => pfad == @"C:\Labs\SQLLab\SQLLab.exe", _ => "0.9.0", @"D:\Portable\SQLLab.exe");
        Assert.False(verwaltet.Portable);
        Assert.Equal(@"C:\Labs\SQLLab\SQLLab.exe", verwaltet.ExePfad);
        Assert.Contains("Uninstall.exe", verwaltet.QuietUninstall);
    }

    [Fact]
    public void AbbruchLoeschtNurDateienImDownloadOrdner()
    {
        Assert.False(DownloadRegeln.DarfAbbrechen(DownloadRegeln.PhaseInstallation));
        Assert.True(DownloadRegeln.DarfAbbrechen(DownloadRegeln.PhaseDownload));
        Assert.Equal("1,0 MB/s", DownloadTempo.Text(0, 1048576, 1));
        Assert.Null(DownloadTempo.Text(100, 50, 1));

        var wurzel = Path.Combine(Path.GetTempPath(), "labsuite-dl-test-" + Guid.NewGuid().ToString("N"));
        var fremd = Path.Combine(wurzel, "fremd.exe");
        var erlaubt = DownloadPfade.Datei(wurzel, "jslab", "JSLab-Setup.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(erlaubt));
        File.WriteAllBytes(fremd, new byte[] { 1 });
        File.WriteAllBytes(erlaubt, new byte[] { 2 });
        try
        {
            Assert.False(DownloadPfade.DarfEntfernen(wurzel, fremd));
            Assert.False(DownloadPfade.Entfernen(wurzel, fremd));
            Assert.True(File.Exists(fremd));
            Assert.True(DownloadPfade.Entfernen(wurzel, erlaubt));
            Assert.False(File.Exists(erlaubt));
            Assert.Throws<ArgumentException>(() => DownloadPfade.Datei(wurzel, "..", "JSLab-Setup.exe"));
        }
        finally
        {
            if (Directory.Exists(wurzel))
                Directory.Delete(wurzel, true);
        }
    }

    [Fact]
    public void PortablePfadeBleibenBeimRoundtripErhalten()
    {
        var ordner = Path.Combine(Path.GetTempPath(), "labsuite-pfad-" + Guid.NewGuid().ToString("N"));
        var pfad = Path.Combine(ordner, "einstellungen.json");
        try
        {
            var original = Einstellungen.Neu();
            original.InstallationsOrt = @"D:\Labs";
            original.SetzePortable("jslab", @"D:\Portable\JSLab.exe");
            original.SetzePortable("jslab", null);
            original.SetzePortable("sqllab", @"D:\Portable\SQLLab.exe");
            original.Speichern(pfad);
            var geladen = Einstellungen.Laden(pfad);
            Assert.Null(geladen.PortablePfad("jslab"));
            Assert.Equal(@"D:\Portable\SQLLab.exe", geladen.PortablePfad("SQLLab"));
        }
        finally
        {
            if (Directory.Exists(ordner))
                Directory.Delete(ordner, true);
        }
    }
}
