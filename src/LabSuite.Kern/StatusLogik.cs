namespace LabSuite;

public enum LabZustand
{
    NichtInstalliert,
    Installiert,
    UpdateVerfuegbar,
    DownloadLaeuft,
    Fehler,
    NochNichtVeroeffentlicht
}

public static class StatusLogik
{
    public static LabZustand Bewerten(bool veroeffentlicht, bool exeDa, string installiert, string verfuegbar, bool download, bool fehler)
    {
        if (download)
            return LabZustand.DownloadLaeuft;
        if (fehler)
            return LabZustand.Fehler;
        if (!veroeffentlicht && !exeDa)
            return LabZustand.NochNichtVeroeffentlicht;
        if (!exeDa)
            return LabZustand.NichtInstalliert;
        if (veroeffentlicht && Versionen.IstNeuer(verfuegbar, installiert))
            return LabZustand.UpdateVerfuegbar;
        return LabZustand.Installiert;
    }
}
