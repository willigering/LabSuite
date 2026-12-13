namespace LabSuite;

/// <summary>Spaltenzahl der Modulkarten. Die Seitenleiste wird erst unter <see cref="KompaktAb"/> schmal; an dieser Grenze bleibt die Spaltenzahl gleich (kein Sprung).</summary>
public static class KartenRaster
{
    public const double KompaktAb = 900;
    public const double SeiteBreit = 224;
    public const double SeiteSchmal = 72;
    public const double Rand = 56;

    public static bool Kompakt(double fensterBreite) => fensterBreite < KompaktAb;

    public static int Spalten(double fensterBreite)
    {
        var seite = Kompakt(fensterBreite) ? SeiteSchmal : SeiteBreit;
        var inhalt = fensterBreite - seite - Rand;
        return inhalt < 520 ? 1 : inhalt < 820 ? 2 : inhalt < 1120 ? 3 : 4;
    }
}
