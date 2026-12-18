using PowerShellLab;
using Xunit;

namespace LabSuite.Tests;

public class PowerShellLabTests
{
    [Fact]
    public void ModulHatEigenesSetupImSuiteRelease()
    {
        var lab = Katalog.Alle.Single(x => x.Id == "powershelllab");
        Assert.Equal(Produkt.Repo, lab.Repo);
        Assert.Equal("PowerShellLab.exe", lab.ExeName);
        var release = ReleaseLesen.AusJson(lab, """
          {"tag_name":"v0.3.5","assets":[{"name":"LabSuite-Setup.exe","browser_download_url":"suite"},{"name":"PowerShellLab-Setup.exe","browser_download_url":"shell"},{"name":"PowerShellLab-Setup.exe.sha256","browser_download_url":"hash"}]}
          """);
        Assert.Equal("shell", release.SetupUrl);
        Assert.Equal("hash", release.ShaUrl);
    }

    [Fact]
    public void KatalogHatEindeutigeAufgabenUndTestfaelle()
    {
        Assert.Equal(22, Lernpfad.Alle.Length);
        Assert.Equal(22, Lernpfad.Alle.Select(x => x.Id).Distinct().Count());
        Assert.All(Lernpfad.Alle, a => { Assert.NotEmpty(a.Tests); Assert.False(string.IsNullOrWhiteSpace(a.Loesung)); });
    }

    [Fact]
    public async Task MusterloesungenLaufenMitEchterPowerShell()
    {
        var shell = PowerShellRunner.Find();
        if (shell is null && Environment.GetEnvironmentVariable("GITHUB_ACTIONS") != "true") return;
        Assert.NotNull(shell);
        foreach (var a in Lernpfad.Alle)
            foreach (var t in a.Tests)
            {
                var result = await PowerShellRunner.Run(shell!, a.Loesung, t.Eingabe, CancellationToken.None);
                Assert.True(result.Matches(t.Ausgabe), $"{a.Id}: {result.Output} / {result.Error}");
            }
    }

    [Fact]
    public void AuswertungBeachtetFehlercodeUndAusgabe()
    {
        Assert.True(new PowerShellResult(0, "Hallo\r\n", "").Matches("Hallo"));
        Assert.False(new PowerShellResult(1, "Hallo", "").Matches("Hallo"));
        Assert.False(new PowerShellResult(0, "Hallo", "Warning").Matches("Hallo"));
        Assert.False(new PowerShellResult(0, "Anders", "").Matches("Hallo"));
    }
}
