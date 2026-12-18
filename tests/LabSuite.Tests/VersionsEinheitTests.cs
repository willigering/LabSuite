using System.Text.RegularExpressions;
using Xunit;

namespace LabSuite.Tests;

/// <summary>
/// Die Suite vergleicht ihre eigene Version mit dem neuesten Release. Steht in Produkt.Version etwas anderes als in den
/// Projektdateien und im Installer, hält sich die installierte Suite für älter und bietet das Update immer wieder an.
/// </summary>
public class VersionsEinheitTests
{
    private static string Wurzel()
    {
        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner != null && !File.Exists(Path.Combine(ordner.FullName, "LabSuite.sln")))
            ordner = ordner.Parent;
        Assert.NotNull(ordner);
        return ordner.FullName;
    }

    private static string Lies(string relativ) => File.ReadAllText(Path.Combine(Wurzel(), relativ));

    [Theory]
    [InlineData("src/LabSuite/LabSuite.csproj")]
    [InlineData("src/LabSuite.Kern/LabSuite.Kern.csproj")]
    [InlineData("src/PowerShellLab/PowerShellLab.csproj")]
    public void ProjektVersionEntsprichtProduktVersion(string projekt)
    {
        var treffer = Regex.Match(Lies(projekt), "<Version>([^<]+)</Version>");
        Assert.True(treffer.Success);
        Assert.Equal(Produkt.Version, treffer.Groups[1].Value.Trim());
    }

    [Theory]
    [InlineData("installer/LabSuite.nsi")]
    [InlineData("installer/PowerShellLab.nsi")]
    public void InstallerVersionEntsprichtProduktVersion(string installer)
    {
        var treffer = Regex.Match(Lies(installer), "!define VERSION \"([^\"]+)\"");
        Assert.True(treffer.Success);
        Assert.Equal(Produkt.Version, treffer.Groups[1].Value);
    }

    [Fact]
    public void VersionshinweiseBeginnenMitDerAktuellenVersion()
    {
        Assert.StartsWith("DEV Suite " + Produkt.Version, Lies("Versionshinweise.txt"));
    }
}
