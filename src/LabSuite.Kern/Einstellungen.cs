using System.Text.Json;
using System.Text.Json.Serialization;

namespace LabSuite;

public sealed class Einstellungen
{
    [JsonPropertyName("installationsOrt")]
    public string InstallationsOrt { get; set; }

    [JsonPropertyName("updateBeimStart")]
    public bool UpdateBeimStart { get; set; } = true;

    public static string StandardOrt()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(local, "Programs");
    }

    public static string DateiPfad()
    {
        var app = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(app, "LabSuite", "einstellungen.json");
    }

    public static Einstellungen Laden(string pfad)
    {
        var standard = Neu();
        if (string.IsNullOrWhiteSpace(pfad) || !File.Exists(pfad))
            return standard;
        try
        {
            var json = File.ReadAllText(pfad);
            var gelesen = JsonSerializer.Deserialize<Einstellungen>(json);
            if (gelesen == null)
                return standard;
            if (string.IsNullOrWhiteSpace(gelesen.InstallationsOrt))
                gelesen.InstallationsOrt = StandardOrt();
            return gelesen;
        }
        catch (JsonException)
        {
            return standard;
        }
        catch (IOException)
        {
            return standard;
        }
    }

    public void Speichern(string pfad)
    {
        var ordner = Path.GetDirectoryName(pfad);
        if (!string.IsNullOrEmpty(ordner))
            Directory.CreateDirectory(ordner);
        var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(pfad, json);
    }

    public static Einstellungen Neu()
    {
        return new Einstellungen
        {
            InstallationsOrt = StandardOrt(),
            UpdateBeimStart = true
        };
    }
}
