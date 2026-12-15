using System.Windows;
using System.Windows.Media;

namespace LabSuite;

/// <summary>Rundet den Inhalt eines Elements auf den Kartenradius.</summary>
public static class Ecken
{
    public static readonly DependencyProperty RadiusProperty =
        DependencyProperty.RegisterAttached("Radius", typeof(double), typeof(Ecken), new PropertyMetadata(0.0, Geaendert));

    public static void SetRadius(DependencyObject element, double wert) => element.SetValue(RadiusProperty, wert);
    public static double GetRadius(DependencyObject element) => (double)element.GetValue(RadiusProperty);

    private static void Geaendert(DependencyObject objekt, DependencyPropertyChangedEventArgs e)
    {
        if (objekt is not FrameworkElement element)
            return;
        element.SizeChanged -= Groesse;
        element.SizeChanged += Groesse;
        Setzen(element);
    }

    private static void Groesse(object sender, SizeChangedEventArgs e) => Setzen((FrameworkElement)sender);

    private static void Setzen(FrameworkElement element)
    {
        var radius = GetRadius(element);
        if (element.ActualWidth <= 0 || element.ActualHeight <= 0 || radius <= 0)
        {
            element.Clip = null;
            return;
        }
        element.Clip = new RectangleGeometry(new Rect(0, 0, element.ActualWidth, element.ActualHeight), radius, radius);
    }
}

/// <summary>Titelbild im Format 16:9, vollständig sichtbar, nichts wird abgeschnitten.</summary>
public sealed class Titelstreifen : System.Windows.Controls.Decorator
{
    protected override Size MeasureOverride(Size constraint)
    {
        var breite = double.IsInfinity(constraint.Width) ? 320 : Math.Max(0, constraint.Width);
        var hoehe = breite * 9 / 16;
        Child?.Measure(new Size(breite, hoehe));
        return new Size(breite, hoehe);
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        var hoehe = arrangeSize.Width * 9 / 16;
        Child?.Arrange(new Rect(0, 0, arrangeSize.Width, hoehe));
        return new Size(arrangeSize.Width, hoehe);
    }
}

/// <summary>
/// Raster für die App-Karten. Wie ein UniformGrid mit festen Spalten, aber die Karten passen sich der sichtbaren Höhe an:
/// Reicht der Platz nicht für alle Zeilen, werden die Karten (samt 16:9-Titelbild) gleichmäßig kleiner, statt dass der Inhalt
/// scrollt. Es wird nichts abgeschnitten. Wird das Fenster so klein, dass die Karten schmaler als <see cref="MinBreite"/> würden,
/// bleiben sie in normaler Größe und die Seite scrollt als Notlösung.
/// </summary>
public sealed class KartenFlaeche : System.Windows.Controls.Panel
{
    public static readonly DependencyProperty ColumnsProperty =
        DependencyProperty.Register(nameof(Columns), typeof(int), typeof(KartenFlaeche),
            new FrameworkPropertyMetadata(3, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Anzahl der Spalten.</summary>
    public int Columns
    {
        get => (int)GetValue(ColumnsProperty);
        set => SetValue(ColumnsProperty, value);
    }

    /// <summary>Platz unter dem Raster bis zum Rand des sichtbaren Bereichs.</summary>
    public double UntererAbstand { get; set; } = 0;

    /// <summary>Schmalere Karten als diese (inkl. 10 Abstand) werden nicht gebaut, dann scrollt die Seite.</summary>
    public double MinBreite { get; set; } = 200;

    /// <summary>Ab dieser Kartenbreite (inkl. 10 Abstand) wird noch nicht kompakt gebaut.</summary>
    public double KomfortBreite { get; set; } = 270;

    /// <summary>Wahr, wenn das Raster die Karten kompakt baut (ohne Beschreibungszeile). Die Karten binden sich daran.</summary>
    public static readonly DependencyProperty KompaktProperty =
        DependencyProperty.Register(nameof(Kompakt), typeof(bool), typeof(KartenFlaeche), new PropertyMetadata(false));

    public bool Kompakt
    {
        get => (bool)GetValue(KompaktProperty);
        private set => SetValue(KompaktProperty, value);
    }

    private System.Windows.Controls.ScrollViewer _scroll;
    private double _y = 100;
    private double _kartenBreite;
    private double _zeilenHoehe;
    private int _spalten = 1;

    public KartenFlaeche()
    {
        Loaded += (_, _) => Verbinden();
        Unloaded += (_, _) => Loesen();
    }

    private void Verbinden()
    {
        Loesen();
        DependencyObject p = this;
        while (p != null && p is not System.Windows.Controls.ScrollViewer)
            p = VisualTreeHelper.GetParent(p);
        _scroll = p as System.Windows.Controls.ScrollViewer;
        if (_scroll != null)
            _scroll.SizeChanged += ScrollGroesse;
        InvalidateMeasure();
    }

    private void Loesen()
    {
        if (_scroll != null)
            _scroll.SizeChanged -= ScrollGroesse;
        _scroll = null;
    }

    private void ScrollGroesse(object sender, SizeChangedEventArgs e) => InvalidateMeasure();

    private List<UIElement> Sichtbare() =>
        InternalChildren.Cast<UIElement>().Where(k => k.Visibility != Visibility.Collapsed).ToList();

    protected override Size MeasureOverride(Size constraint)
    {
        var kinder = Sichtbare();
        var n = kinder.Count;
        var breite = double.IsInfinity(constraint.Width) ? 900 : constraint.Width;
        if (n == 0)
        {
            _zeilenHoehe = 0;
            return new Size(breite, 0);
        }
        _spalten = Math.Max(1, Math.Min(Columns, n));
        var zeilen = (n + _spalten - 1) / _spalten;
        var zelle = breite / _spalten;

        double Messen(double w)
        {
            var h = 0.0;
            foreach (var k in kinder)
            {
                k.Measure(new Size(w, double.PositiveInfinity));
                h = Math.Max(h, k.DesiredSize.Height);
            }
            return h;
        }

        var sichtbar = _scroll == null ? 0 : (_scroll.ViewportHeight > 0 ? _scroll.ViewportHeight : _scroll.ActualHeight);
        var unten = ((_scroll?.Content as FrameworkElement)?.Margin.Bottom ?? 0) + UntererAbstand;
        var verfuegbar = sichtbar - _y - unten - 1;

        // Versuch: Karten so schmal machen, dass alle Zeilen in die sichtbare Höhe passen.
        // Gelingt das nicht mit mindestens MinBreite, wird nichts verkleinert und die Seite scrollt.
        (double Breite, double Hoehe, bool Passt) Versuch(bool kompakt)
        {
            Kompakt = kompakt;
            var kb = zelle;
            var h = Messen(kb);
            if (sichtbar <= 0)
                return (kb, h, true);
            for (var i = 0; i < 10 && zeilen * h > verfuegbar + 0.5; i++)
            {
                // Eine Kartenbreite weniger macht das 16:9-Bild um 9/16 davon niedriger.
                var zuviel = (zeilen * h - verfuegbar) / zeilen;
                kb -= Math.Max(1, zuviel * 16 / 9);
                if (kb < MinBreite)
                    return (zelle, Messen(zelle), false);
                h = Messen(kb);
            }
            return (kb, h, zeilen * h <= verfuegbar + 0.5);
        }

        var ergebnis = Versuch(false);
        if (!ergebnis.Passt || ergebnis.Breite < KomfortBreite)
        {
            // Zu schmal oder gar nicht passend: Beschreibungszeile weglassen, das spart Höhe.
            var kompakt = Versuch(true);
            if (kompakt.Passt && (!ergebnis.Passt || kompakt.Breite > ergebnis.Breite))
                ergebnis = kompakt;
            else
                ergebnis = Versuch(false);
        }
        var kartenBreite = ergebnis.Breite;
        var hoehe = ergebnis.Hoehe;
        _kartenBreite = kartenBreite;
        _zeilenHoehe = hoehe;
        return new Size(breite, zeilen * hoehe);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var kinder = Sichtbare();
        var zelle = finalSize.Width / _spalten;
        for (var i = 0; i < kinder.Count; i++)
        {
            var zeile = i / _spalten;
            var spalte = i % _spalten;
            kinder[i].Arrange(new Rect(spalte * zelle, zeile * _zeilenHoehe, _kartenBreite, _zeilenHoehe));
        }
        if (_scroll?.Content is UIElement inhalt && IsDescendantOf(inhalt))
        {
            // Der Außenabstand des Inhalts liegt außerhalb seines Koordinatensystems und kommt dazu.
            var y = TransformToAncestor(inhalt).Transform(new Point(0, 0)).Y + ((inhalt as FrameworkElement)?.Margin.Top ?? 0);
            if (Math.Abs(y - _y) > 0.5)
            {
                _y = y;
                InvalidateMeasure();
            }
        }
        return finalSize;
    }
}
