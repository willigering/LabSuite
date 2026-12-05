using System.Security.Cryptography;
using System.Text;

namespace LabSuite;

public readonly struct HashErwartung
{
    public bool Konflikt { get; init; }
    public string Hex { get; init; }
    public bool Vorhanden => !string.IsNullOrEmpty(Hex);
}

public static class HashPruefung
{
    public static string Sha256(byte[] daten)
    {
        var hash = SHA256.HashData(daten);
        return Hex(hash);
    }

    public static string Sha256Datei(string pfad)
    {
        using var strom = File.OpenRead(pfad);
        var hash = SHA256.HashData(strom);
        return Hex(hash);
    }

    public static string AusDigest(string digest)
    {
        if (string.IsNullOrWhiteSpace(digest))
            return null;
        digest = digest.Trim();
        const string prefix = "sha256:";
        if (digest.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            digest = digest.Substring(prefix.Length).Trim();
        return IstHex(digest) ? digest.ToLowerInvariant() : null;
    }

    public static string AusSidecar(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        var zeile = text.Trim().Split('\r', '\n')[0].Trim();
        if (zeile.Length == 0)
            return null;
        var token = zeile.Split(' ', '\t')[0].Trim();
        return IstHex(token) ? token.ToLowerInvariant() : null;
    }

    public static HashErwartung Erwarten(string digest, string sidecarText)
    {
        var a = AusDigest(digest);
        var b = AusSidecar(sidecarText);
        if (a != null && b != null && !Gleich(a, b))
            return new HashErwartung { Konflikt = true };
        return new HashErwartung { Hex = a ?? b };
    }

    public static bool Gleich(string a, string b)
    {
        if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b))
            return false;
        return string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static bool IstHex(string text)
    {
        if (text == null || text.Length != 64)
            return false;
        foreach (var c in text)
        {
            var ok = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
            if (!ok)
                return false;
        }
        return true;
    }

    private static string Hex(byte[] hash)
    {
        var sb = new StringBuilder(hash.Length * 2);
        foreach (var b in hash)
            sb.Append(b.ToString("x2"));
        return sb.ToString();
    }
}
