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
