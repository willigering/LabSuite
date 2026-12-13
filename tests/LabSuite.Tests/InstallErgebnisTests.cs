using Xunit;

namespace LabSuite.Tests;

public class InstallErgebnisTests
{
    [Fact]
    public void Erfolg_nur_bei_Exitcode_0_und_erwarteter_Version()
    {
        Assert.True(InstallErgebnis.Bewerten(0, true, "1.4.8", "v1.4.8").Erfolg);
        Assert.True(InstallErgebnis.Bewerten(0, true, "1.4.8.0", "1.4.8").Erfolg);
    }

    [Fact]
    public void Exitcode_ungleich_0_ist_ein_Fehler_auch_wenn_eine_Version_da_ist()
    {
        var b = InstallErgebnis.Bewerten(2, true, "1.4.8", "1.4.8");
        Assert.False(b.Erfolg);
        Assert.Contains("Code 2", b.Meldung);
        Assert.Contains("abgebrochen", InstallErgebnis.Bewerten(1, true, "1.4.8", "1.4.8").Meldung);
    }

    [Fact]
    public void Alte_Version_nach_Setup_ist_kein_Erfolg()
    {
        var b = InstallErgebnis.Bewerten(0, true, "1.4.7", "1.4.8");
        Assert.False(b.Erfolg);
        Assert.Contains("1.4.7", b.Meldung);
        Assert.Contains("1.4.8", b.Meldung);
    }

    [Fact]
    public void Fehlende_EXE_oder_fehlender_Prozess_ist_ein_Fehler()
    {
        Assert.False(InstallErgebnis.Bewerten(0, false, null, "1.0.0").Erfolg);
        Assert.False(InstallErgebnis.Bewerten(null, true, "1.0.0", "1.0.0").Erfolg);
        Assert.False(InstallErgebnis.Bewerten(0, true, "", "1.0.0").Erfolg);
    }

    [Fact]
    public void UpdateStatus_wird_gelesen_und_meldet_Fehler_mit_Hinweis_auf_alte_Version()
    {
        var s = SuiteUpdateStatus.Lesen("{\"Erfolg\":false,\"ExitCode\":2,\"Erwartet\":\"0.3.0\",\"Installiert\":\"0.2.9\",\"Zeit\":\"2026-12-13T10:00:00\"}");
        Assert.NotNull(s);
        var text = s.FehlerText();
        Assert.Contains("Code 2", text);
        Assert.Contains("bisherige Version läuft weiter", text);
        Assert.Null(SuiteUpdateStatus.Lesen("kein json"));
        Assert.Null(new SuiteUpdateStatus { Erfolg = true }.FehlerText());
    }

    [Fact]
    public void Downloadpfade_sind_pro_Lauf_eindeutig_und_bleiben_im_Downloadordner()
    {
        var temp = Path.Combine(Path.GetTempPath(), "labsuite-test-" + Guid.NewGuid().ToString("N"));
        var a = DownloadPfade.DateiEindeutig(temp, "jslab", "JSLab-Setup.exe", DownloadPfade.NeuerLauf());
        var b = DownloadPfade.DateiEindeutig(temp, "jslab", "JSLab-Setup.exe", DownloadPfade.NeuerLauf());
        Assert.NotEqual(a, b);
        Assert.True(DownloadPfade.DarfEntfernen(temp, a));
        Assert.Throws<ArgumentException>(() => DownloadPfade.DateiEindeutig(temp, "jslab", "JSLab-Setup.exe", ".."));
    }

    [Fact]
    public void Updateskript_wertet_Exitcode_und_Version_aus_und_schreibt_Status()
    {
        Assert.Contains("$exit = $setupProc.ExitCode", SuiteUpdateStart.Skript);
        Assert.Contains("LABSUITE_VERSION", SuiteUpdateStart.Skript);
        Assert.Contains("update-status.json", SuiteUpdateStart.Skript);
        var start = SuiteUpdateStart.Prozess("s.ps1", 1, "a.exe", "/S", "b.exe", "v0.3.0");
        Assert.Equal("0.3.0", start.Environment["LABSUITE_VERSION"]);
    }
}

public class KartenRasterTests
{
    [Fact]
    public void Spaltenzahl_wird_beim_Verbreitern_nie_kleiner()
    {
        var vorher = 0;
        for (double b = 480; b <= 2200; b += 1)
        {
            var spalten = KartenRaster.Spalten(b);
            Assert.True(spalten >= vorher, $"Sprung bei {b} Pixeln: {vorher} -> {spalten}");
            vorher = spalten;
        }
    }

    [Theory]
    [InlineData(1280, 3)]
    [InlineData(1366, 3)]
    [InlineData(1920, 4)]
    public void Typische_Fenstergroessen(double breite, int erwartet) => Assert.Equal(erwartet, KartenRaster.Spalten(breite));
}

public class SeitenleisteTests
{
    [Fact]
    public void Manuell_schmale_Leiste_gibt_dem_Raster_mehr_Platz()
    {
        Assert.True(KartenRaster.Spalten(1000, true) >= KartenRaster.Spalten(1000, false));
        Assert.Equal(KartenRaster.Spalten(1280), KartenRaster.Spalten(1280, false));
    }
}

public class ZuletztGeoeffnetTests
{
    [Fact]
    public void Hoechstens_drei_ohne_Doppelte_neueste_zuerst()
    {
        var e = new Einstellungen();
        foreach (var id in new[] { "a", "b", "c", "b", "d" })
            e.ZuletztMerken(id);
        Assert.Equal(new[] { "d", "b", "c" }, e.Zuletzt);
        e.ZuletztMerken("");
        Assert.Equal(3, e.Zuletzt.Count);
    }
}
