using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LabSuite;

public static class Dialoge
{
    public static bool Frage(Window owner, string titel, string text, string ja, string nein)
    {
        var ergebnis = false;
        var fenster = Rahmen(owner, titel, text, 460);
        var leiste = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
        var abbrechen = Knopf(nein, false);
        abbrechen.Click += (_, _) => fenster.Close();
        var ok = Knopf(ja, true);
        ok.Click += (_, _) => { ergebnis = true; fenster.Close(); };
        ok.Margin = new Thickness(8, 0, 0, 0);
        leiste.Children.Add(abbrechen);
        leiste.Children.Add(ok);
        ((StackPanel)fenster.Content).Children.Add(leiste);
        fenster.ShowDialog();
        return ergebnis;
    }

    public static void Hinweis(Window owner, string titel, string text)
    {
        var fenster = Rahmen(owner, titel, text, 440);
        var ok = Knopf("Schließen", true);
        ok.HorizontalAlignment = HorizontalAlignment.Right;
        ok.Margin = new Thickness(0, 18, 0, 0);
        ok.Click += (_, _) => fenster.Close();
        ((StackPanel)fenster.Content).Children.Add(ok);
        fenster.ShowDialog();
    }

    private static Window Rahmen(Window owner, string titel, string text, double breite)
    {
        var root = new StackPanel { Margin = new Thickness(22) };
        root.Children.Add(new TextBlock
        {
            Text = titel,
            FontSize = 18,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White,
            TextWrapping = TextWrapping.Wrap
        });
        root.Children.Add(new ScrollViewer
        {
            Margin = new Thickness(0, 12, 0, 0),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            MaxHeight = Math.Max(120, SystemParameters.WorkArea.Height - 240),
            Content = new TextBlock
            {
                Text = text,
                Foreground = new SolidColorBrush(Color.FromRgb(0xC8, 0xC8, 0xD2)),
                TextWrapping = TextWrapping.Wrap,
                FontSize = 14
            }
        });
        var fenster = new Window
        {
            Owner = owner,
            Title = titel,
            Width = breite,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            Background = new SolidColorBrush(Color.FromRgb(0x10, 0x10, 0x16)),
            Foreground = Brushes.White,
            FontFamily = new FontFamily("Segoe UI"),
            Content = root,
            ShowInTaskbar = false
        };
        fenster.BorderBrush = new SolidColorBrush(Color.FromRgb(0x5B, 0x3A, 0x86));
        fenster.BorderThickness = new Thickness(1);
        return fenster;
    }

    internal static Button Knopf(string text, bool primaer)
    {
        var knopf = new Button
        {
            Content = text,
            MinWidth = 120,
            Height = 34,
            Padding = new Thickness(12, 0, 12, 0),
            Background = primaer ? new SolidColorBrush(Color.FromRgb(0x7C, 0x3A, 0xED)) : Brushes.Transparent,
            Foreground = primaer ? Brushes.White : new SolidColorBrush(Color.FromRgb(0xE9, 0xD5, 0xFF)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xA8, 0x55, 0xF7)),
            BorderThickness = new Thickness(primaer ? 0 : 1),
            Cursor = System.Windows.Input.Cursors.Hand
        };
        var hintergrund = knopf.Background;
        var vorlage = new ControlTemplate(typeof(Button));
        var rahmen = new FrameworkElementFactory(typeof(Border));
        rahmen.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
        rahmen.SetValue(Border.BackgroundProperty, hintergrund);
        rahmen.SetValue(Border.BorderBrushProperty, knopf.BorderBrush);
        rahmen.SetValue(Border.BorderThicknessProperty, knopf.BorderThickness);
        rahmen.SetValue(Border.PaddingProperty, knopf.Padding);
        var inhalt = new FrameworkElementFactory(typeof(ContentPresenter));
        inhalt.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        inhalt.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        rahmen.AppendChild(inhalt);
        // Die Vorlage versiegelt sich, sobald sie der Schaltfläche gehört. Der Baum muss vorher stehen.
        vorlage.VisualTree = rahmen;
        knopf.Template = vorlage;
        return knopf;
    }
}
