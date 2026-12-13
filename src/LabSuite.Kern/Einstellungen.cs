using System.Text.Json;
using System.Text.Json.Serialization;

namespace LabSuite;

public sealed class Einstellungen
{
    [JsonPropertyName("installationsOrt")]
    public string InstallationsOrt { get; set; }

    [JsonPropertyName("updateBeimStart")]
    public bool UpdateBeimStart { get; set; } = true;

    [JsonPropertyName("portablePfade")]
    public Dictionary<string, string> PortablePfade { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonPropertyName("zuletzt")]
    public List<string> Zuletzt { get; set; } = new();

    /// <summary>Merkt eine geöffnete Anwendung ganz vorn; höchstens drei, ohne Doppelte.</summary>
    public void ZuletztMerken(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return;
        Zuletzt ??= new List<string>();
        Zuletzt.RemoveAll(x => string.Equals(x, id, StringComparison.OrdinalIgnoreCase));
        Zuletzt.Insert(0, id);
        if (Zuletzt.Count > 3)
            Zuletzt.RemoveRange(3, Zuletzt.Count - 3);
    }

    public string PortablePfad(string id)
    {
        if (PortablePfade == null || string.IsNullOrWhiteSpace(id))
            return null;
        foreach (var paar in PortablePfade)
        {
            if (string.Equals(paar.Key, id, StringComparison.OrdinalIgnoreCase))
                return string.IsNullOrWhiteSpace(paar.Value) ? null : paar.Value.Trim();
        }
        return null;
    }

    public void SetzePortable(string id, string pfad)
    {
        if (string.IsNullOrWhiteSpace(id))
            return;
        PortablePfade ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string alt = null;
        foreach (var schluessel in PortablePfade.Keys)
        {
            if (string.Equals(schluessel, id, StringComparison.OrdinalIgnoreCase))
            {
                alt = schluessel;
                break;
            }
        }
        if (alt != null)
            PortablePfade.Remove(alt);
        if (!string.IsNullOrWhiteSpace(pfad))
            PortablePfade[id] = pfad.Trim();
    }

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
            gelesen.PortablePfade ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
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
