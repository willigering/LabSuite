#nullable enable
using System;
using System.IO;
using System.Text.Json;

namespace DevSuite.Speicherung;

// Gemeinsames Dateiformat der DEV Suite. Module verwenden einen eigenen stabilen Unterordner.
internal static class GlobalerLernstand
{
    internal sealed record Einstellung(string Art, string Ordner);
    internal sealed record Startort(string Datei, bool Global, string? Hinweis);

    internal static string Konfigurationsdatei => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GeringDigital", "LabSuite", "lernstand.json");

    internal static Einstellung? Lesen(string? konfiguration = null)
    {
        try
        {
            var einstellung = JsonSerializer.Deserialize<Einstellung>(File.ReadAllText(konfiguration ?? Konfigurationsdatei));
            if (einstellung is null || string.IsNullOrWhiteSpace(einstellung.Ordner) ||
                !Path.IsPathFullyQualified(einstellung.Ordner))
                throw new IOException("Die globale Lernstand-Einstellung ist ungültig.");
            return einstellung;
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    internal static string? OneDrive()
    {
        foreach (var name in new[] { "OneDrive", "OneDriveConsumer", "OneDriveCommercial" })
        {
            var ordner = Environment.GetEnvironmentVariable(name);
            if (ordner is not null && Directory.Exists(ordner)) return ordner;
        }
        return null;
    }

    internal static void Speichern(string art, string ordner, string? konfiguration = null)
    {
        if (string.IsNullOrWhiteSpace(ordner) || !Path.IsPathFullyQualified(ordner.Trim()))
            throw new IOException("Bitte wähle einen vollständigen Ordnerpfad.");
        ordner = Path.GetFullPath(ordner.Trim());
        Schreibprobe(ordner, anlegen: true);
        AtomarSchreiben(konfiguration ?? Konfigurationsdatei, JsonSerializer.Serialize(new Einstellung(art, ordner)));
    }

    internal static Startort Ermitteln(string modul, string bisherigeDatei, string lokaleDatei,
        string? konfiguration = null)
    {
        try
        {
            var einstellung = Lesen(konfiguration);
            if (einstellung is null) return new(bisherigeDatei, false, null);

            // Die Probe darf einen fehlenden Sync- oder Netzwerkordner nicht versehentlich lokal anlegen.
            Schreibprobe(einstellung.Ordner, anlegen: false);
            var ziel = Path.Combine(einstellung.Ordner, modul, Path.GetFileName(lokaleDatei));
            var merkdatei = Path.Combine(Path.GetDirectoryName(lokaleDatei)!, "dev-suite-lernstand.txt");
            var letzteDatei = File.Exists(merkdatei) ? File.ReadAllText(merkdatei) : null;

            string? quelle = null;
            if (Path.IsPathFullyQualified(letzteDatei ?? "") && DateiVorhanden(letzteDatei!))
                quelle = letzteDatei;
            else if (DateiVorhanden(bisherigeDatei))
                quelle = bisherigeDatei;
            else if (DateiVorhanden(lokaleDatei))
                quelle = lokaleDatei;

            var zielordner = Path.GetDirectoryName(ziel)!;
            Schreibprobe(zielordner, anlegen: true);
            string? hinweis = null;
            var zielWarDa = DateiVorhanden(ziel);
            if (quelle is not null && !GleicherPfad(quelle, ziel))
            {
                if (!KopierenWennLeer(quelle, ziel))
                    hinweis = "Der Lernstand im gewählten Ordner wurde geladen. Der bisherige Lernstand bleibt an seinem Ort erhalten.";
            }

            if (zielWarDa) hinweis = KonfliktSichern(lokaleDatei, ziel, zielordner) ?? hinweis;
            AtomarSchreiben(merkdatei, ziel);
            return new(ziel, true, hinweis);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or JsonException or NotSupportedException)
        {
            return new(lokaleDatei, true, "Der globale Lernstand-Ordner ist gerade nicht nutzbar. Änderungen werden für diese Sitzung lokal gespeichert und bleiben dort erhalten.");
        }
    }

    // Waren lokal (z. B. während der Ordner offline war) und im gewählten Ordner unterschiedliche Stände vorhanden,
    // werden beide Versionen gesichert. Es wird nichts überschrieben und nichts automatisch zusammengeführt:
    // der Stand im gewählten Ordner bleibt aktiv, der lokale Stand liegt als Kopie im Konfliktordner.
    static string? KonfliktSichern(string lokaleDatei, string ziel, string zielordner)
    {
        if (GleicherPfad(lokaleDatei, ziel) || !DateiVorhanden(lokaleDatei) || !DateiVorhanden(ziel)) return null;
        var lokal = File.ReadAllBytes(lokaleDatei);
        var global = File.ReadAllBytes(ziel);
        if (lokal.AsSpan().SequenceEqual(global)) return null;
        var paar = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(lokal)) + "|" +
                   Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(global));
        var konfliktMerk = Path.Combine(Path.GetDirectoryName(lokaleDatei)!, "dev-suite-konflikt.txt");
        if (File.Exists(konfliktMerk) && File.ReadAllText(konfliktMerk) == paar) return null;
        var sicherung = Path.Combine(zielordner, "Konflikt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(sicherung);
        File.Copy(lokaleDatei, Path.Combine(sicherung, "lokal-" + Path.GetFileName(lokaleDatei)), overwrite: false);
        File.Copy(ziel, Path.Combine(sicherung, "ordner-" + Path.GetFileName(ziel)), overwrite: false);
        AtomarSchreiben(konfliktMerk, paar);
        return "Lokal und im gewählten Ordner gab es unterschiedliche Lernstände. Beide Versionen wurden gesichert in: " + sicherung +
               ". Aktiv ist der Stand im gewählten Ordner.";
    }

    static bool GleicherPfad(string links, string rechts) =>
        string.Equals(Path.GetFullPath(links), Path.GetFullPath(rechts), StringComparison.OrdinalIgnoreCase);

    static bool DateiVorhanden(string datei)
    {
        try { return (File.GetAttributes(datei) & FileAttributes.Directory) == 0; }
        catch (FileNotFoundException) { return false; }
        catch (DirectoryNotFoundException) { return false; }
    }

    static bool KopierenWennLeer(string quelle, string ziel)
    {
        if (DateiVorhanden(ziel)) return false;
        var temporaer = ziel + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.Copy(quelle, temporaer);
            try { File.Move(temporaer, ziel); }
            catch (IOException) when (DateiVorhanden(ziel)) { return false; }
            return true;
        }
        finally { File.Delete(temporaer); }
    }

    static void Schreibprobe(string ordner, bool anlegen)
    {
        if (anlegen) Directory.CreateDirectory(ordner);
        var probe = Path.Combine(ordner, ".dev-suite-" + Guid.NewGuid().ToString("N") + ".tmp");
        using var datei = new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None,
            4096, FileOptions.DeleteOnClose);
        datei.WriteByte(0);
    }

    internal static void AtomarSchreiben(string pfad, string inhalt)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(pfad)!);
        var temporaer = pfad + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporaer, inhalt);
            File.Move(temporaer, pfad, overwrite: true);
        }
        finally { File.Delete(temporaer); }
    }
}
