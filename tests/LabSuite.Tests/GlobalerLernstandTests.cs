using DevSuite.Speicherung;
using Xunit;

namespace LabSuite.Tests;

public sealed class GlobalerLernstandTests : IDisposable
{
    private readonly string wurzel = Path.Combine(Path.GetTempPath(), "dev-suite-test-" + Guid.NewGuid().ToString("N"));
    private string Konfiguration => Path.Combine(wurzel, "konfiguration", "lernstand.json");

    [Theory]
    [InlineData("SharpLab")]
    [InlineData("PythonLab")]
    [InlineData("JSLab")]
    [InlineData("SQLLab")]
    [InlineData("NetLab")]
    [InlineData("LinuxLab")]
    [InlineData("FixLab")]
    [InlineData("PowerShellLab")]
    public void KopiertBisherigenStandUndUebernimmtSpaetereOrdnerwechsel(string modul)
    {
        var lokal = Path.Combine(wurzel, "modul", "fortschritt.json");
        var bisher = Path.Combine(wurzel, "bisher", "fortschritt.json");
        GlobalerLernstand.AtomarSchreiben(lokal, "lokal");
        GlobalerLernstand.AtomarSchreiben(bisher, "bisher");
        Assert.Equal(bisher, GlobalerLernstand.Ermitteln(modul, bisher, lokal, Konfiguration).Datei);

        var erstesZiel = Path.Combine(wurzel, "Cloud");
        GlobalerLernstand.Speichern("Cloud", erstesZiel, Konfiguration);
        var ersterStart = GlobalerLernstand.Ermitteln(modul, bisher, lokal, Konfiguration);
        Assert.True(ersterStart.Global);
        Assert.Equal(Path.Combine(erstesZiel, modul, "fortschritt.json"), ersterStart.Datei);
        Assert.Equal("bisher", File.ReadAllText(ersterStart.Datei));
        GlobalerLernstand.AtomarSchreiben(ersterStart.Datei, "neuer Fortschritt");

        var zweitesZiel = Path.Combine(wurzel, "Lokal");
        GlobalerLernstand.Speichern("Lokal", zweitesZiel, Konfiguration);
        var zweiterStart = GlobalerLernstand.Ermitteln(modul, bisher, lokal, Konfiguration);
        Assert.Equal("neuer Fortschritt", File.ReadAllText(zweiterStart.Datei));
        Assert.Equal("neuer Fortschritt", File.ReadAllText(ersterStart.Datei));
        Assert.Equal("bisher", File.ReadAllText(bisher));
        Assert.Equal("lokal", File.ReadAllText(lokal));
    }

    [Fact]
    public void UnterschiedlicheStaendeWerdenGesichertUndNichtUeberschrieben()
    {
        var lokal = Path.Combine(wurzel, "modul", "fortschritt.json");
        var bisher = Path.Combine(wurzel, "bisher", "fortschritt.json");
        var ordner = Path.Combine(wurzel, "Nas");
        GlobalerLernstand.AtomarSchreiben(lokal, "lokal geändert");
        GlobalerLernstand.AtomarSchreiben(bisher, "bisher");
        GlobalerLernstand.AtomarSchreiben(Path.Combine(ordner, "FixLab", "fortschritt.json"), "stand im ordner");
        GlobalerLernstand.Speichern("Netzwerk", ordner, Konfiguration);

        var start = GlobalerLernstand.Ermitteln("FixLab", bisher, lokal, Konfiguration);
        Assert.NotNull(start.Hinweis);
        Assert.Contains("gesichert", start.Hinweis);
        Assert.Equal("stand im ordner", File.ReadAllText(start.Datei));
        var sicherung = Directory.GetDirectories(Path.Combine(ordner, "FixLab"), "Konflikt-*").Single();
        Assert.Equal("lokal geändert", File.ReadAllText(Path.Combine(sicherung, "lokal-fortschritt.json")));
        Assert.Equal("stand im ordner", File.ReadAllText(Path.Combine(sicherung, "ordner-fortschritt.json")));

        // Derselbe Konflikt wird nicht bei jedem Start erneut gemeldet.
        Assert.Null(GlobalerLernstand.Ermitteln("FixLab", bisher, lokal, Konfiguration).Hinweis);
    }

    [Fact]
    public void ZielkonfliktUndAusfallErhaltenVorhandeneDateien()
    {
        var lokal = Path.Combine(wurzel, "modul", "fortschritt.json");
        GlobalerLernstand.AtomarSchreiben(lokal, "lokal");
        var cloud = Path.Combine(wurzel, "Cloud");
        var ziel = Path.Combine(cloud, "SQLLab", "fortschritt.json");
        GlobalerLernstand.AtomarSchreiben(ziel, "vom anderen Rechner");
        GlobalerLernstand.Speichern("Cloud", cloud, Konfiguration);

        var start = GlobalerLernstand.Ermitteln("SQLLab", lokal, lokal, Konfiguration);
        Assert.Equal(ziel, start.Datei);
        Assert.NotNull(start.Hinweis);
        Assert.Equal("vom anderen Rechner", File.ReadAllText(ziel));
        Assert.Equal("lokal", File.ReadAllText(lokal));

        Directory.Move(cloud, cloud + "-offline");
        start = GlobalerLernstand.Ermitteln("SQLLab", lokal, lokal, Konfiguration);
        Assert.True(start.Global);
        Assert.Equal(lokal, start.Datei);
        Assert.NotNull(start.Hinweis);
        Assert.False(Directory.Exists(cloud));
        Assert.Equal(cloud, GlobalerLernstand.Lesen(Konfiguration)?.Ordner);
    }

    public void Dispose()
    {
        if (Directory.Exists(wurzel)) Directory.Delete(wurzel, recursive: true);
    }
}
