using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace LabSuite.Tests;

public class ScrollbarTests
{
    [Fact]
    public void LeisteIstSchmalDunkelUndBedienbar()
    {
        Exception fehler = null;
        var thread = new Thread(() =>
        {
            try { Ablauf(); }
            catch (Exception ex) { fehler = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(40)), "Der UI-Thread ist hängen geblieben.");
        if (fehler != null)
            throw fehler;
    }

    private static void Ablauf()
    {
        var ordner = Path.Combine(Path.GetTempPath(), "devsuite-scrollbar");
        Directory.CreateDirectory(ordner);
        if (Application.Current == null)
            new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };

        var vorher = Bild(Bereich(horizontal: false));
        Speichern(vorher, Path.Combine(ordner, "render-vorher.png"));
        Assert.True(HellePixel(Streifen(vorher, senkrecht: true)) > 20, "Die Standardleiste sollte vor der Umstellung hell sein.");

        var dict = new ResourceDictionary
        {
            Source = new Uri("/LabSuite;component/Themen/Scrollbar.xaml", UriKind.Relative)
        };
        Application.Current.Resources.MergedDictionaries.Add(dict);
        var breite = (double)Application.Current.FindResource("GdScrollBreite");
        Assert.InRange(breite, 6, 8);

        var appXaml = File.ReadAllText(QuellDatei("src", "LabSuite", "App.xaml"));
        Assert.Contains("Themen/Scrollbar.xaml", appXaml, StringComparison.Ordinal);

        var senkrecht = Bereich(horizontal: false);
        var presenter = Finde<ScrollContentPresenter>(senkrecht).Single();
        var leiste = Finde<ScrollBar>(senkrecht).Single(bar => bar.Orientation == Orientation.Vertical);
        Assert.InRange(senkrecht.ActualWidth - presenter.ActualWidth, breite - 0.6, breite + 0.6);
        Assert.InRange(leiste.ActualWidth, breite - 0.6, breite + 0.6);
        Assert.Empty(Finde<System.Windows.Shapes.Path>(leiste));
        Assert.All(Finde<RepeatButton>(leiste), knopf => Assert.Equal(0, knopf.Opacity));
        Assert.Null(leiste.ContextMenu);

        var vorherBreite = presenter.ActualWidth;
        senkrecht.Content = Karten(40);
        senkrecht.UpdateLayout();
        Assert.InRange(presenter.ActualWidth, vorherBreite - 0.6, vorherBreite + 0.6);

        senkrecht.Content = Karten(720);
        senkrecht.UpdateLayout();
        Assert.True(senkrecht.ScrollableHeight > 40);
        Assert.InRange(presenter.ActualWidth, vorherBreite - 0.6, vorherBreite + 0.6);
        Assert.InRange(leiste.ActualWidth, breite - 0.6, breite + 0.6);

        senkrecht.Width = 280;
        senkrecht.UpdateLayout();
        Assert.InRange(leiste.ActualWidth, breite - 0.6, breite + 0.6);
        senkrecht.Width = 760;
        senkrecht.UpdateLayout();
        Assert.InRange(leiste.ActualWidth, breite - 0.6, breite + 0.6);
        senkrecht.Width = 360;

        senkrecht.ScrollToTop();
        senkrecht.UpdateLayout();
        var rad = new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, -240)
        {
            RoutedEvent = UIElement.MouseWheelEvent,
            Source = senkrecht
        };
        senkrecht.RaiseEvent(rad);
        senkrecht.UpdateLayout();
        Assert.True(senkrecht.VerticalOffset > 0, "Das Mausrad hat nicht gescrollt.");

        var vorTaste = senkrecht.VerticalOffset;
        var quelle = PresentationSource.FromVisual(senkrecht);
        Assert.NotNull(quelle);
        senkrecht.Focus();
        var taste = new KeyEventArgs(Keyboard.PrimaryDevice, quelle, 0, Key.PageDown)
        {
            RoutedEvent = Keyboard.KeyDownEvent
        };
        senkrecht.RaiseEvent(taste);
        senkrecht.UpdateLayout();
        Assert.True(senkrecht.VerticalOffset > vorTaste, "Die Tastatur hat nicht gescrollt.");

        var vorZug = senkrecht.VerticalOffset;
        var griff = Finde<Thumb>(leiste).Single();
        griff.RaiseEvent(new DragStartedEventArgs(0, 0) { RoutedEvent = Thumb.DragStartedEvent });
        griff.RaiseEvent(new DragDeltaEventArgs(0, 48) { RoutedEvent = Thumb.DragDeltaEvent });
        griff.RaiseEvent(new DragCompletedEventArgs(0, 48, false) { RoutedEvent = Thumb.DragCompletedEvent });
        senkrecht.UpdateLayout();
        Assert.True(senkrecht.VerticalOffset > vorZug, "Der Scrollgriff ließ sich nicht ziehen.");

        var nachher = Bild(senkrecht);
        Speichern(nachher, Path.Combine(ordner, "render-nachher.png"));
        var streifen = Streifen(nachher, senkrecht: true);
        Assert.Equal(0, HellePixel(streifen));
        Assert.True(ViolettePixel(streifen) > 8, "Der senkrechte Griff fehlt im Bild.");
        Assert.True(griff.ActualHeight >= 28);

        var gross = Bild(leiste, 144);
        Assert.Equal(0, HellePixel(gross));
        Assert.True(ViolettePixel(gross) > 8);
        var erwartet = (int)Math.Round(leiste.ActualWidth * 1.5);
        Assert.InRange(gross.PixelWidth, erwartet - 1, erwartet + 1);
        Speichern(gross, Path.Combine(ordner, "render-144dpi.png"));

        var quer = Bereich(horizontal: true);
        var querPresenter = Finde<ScrollContentPresenter>(quer).Single();
        var querLeiste = Finde<ScrollBar>(quer).Single(bar => bar.Orientation == Orientation.Horizontal);
        var querKurz = querPresenter.ActualHeight;
        quer.Content = new Border { Width = 40, Height = 24, Background = new SolidColorBrush(Color.FromRgb(0x13, 0x13, 0x1D)) };
        quer.UpdateLayout();
        Assert.InRange(querPresenter.ActualHeight, querKurz - 0.6, querKurz + 0.6);
        quer.Content = new Border { Width = 900, Height = 24, Background = new SolidColorBrush(Color.FromRgb(0x13, 0x13, 0x1D)) };
        quer.UpdateLayout();
        Assert.True(quer.ScrollableWidth > 40);
        Assert.InRange(querLeiste.ActualHeight, breite - 0.6, breite + 0.6);
        Assert.InRange(querPresenter.ActualHeight, querKurz - 0.6, querKurz + 0.6);
        Assert.Empty(Finde<System.Windows.Shapes.Path>(querLeiste));
        quer.ScrollToLeftEnd();
        quer.UpdateLayout();
        ScrollBar.PageRightCommand.Execute(null, querLeiste);
        quer.UpdateLayout();
        Assert.True(quer.HorizontalOffset > 0, "Die waagerechte Leiste hat nicht gescrollt.");
        var querBild = Bild(quer);
        Speichern(querBild, Path.Combine(ordner, "render-horizontal.png"));
        var querStreifen = Streifen(querBild, senkrecht: false);
        Assert.Equal(0, HellePixel(querStreifen));
        Assert.True(ViolettePixel(querStreifen) > 8, "Der waagerechte Griff fehlt im Bild.");

        var feld = new TextBox
        {
            Width = 220,
            Height = 36,
            Text = @"C:\Labs\Gering Digital\LabSuite",
            Padding = new Thickness(8, 0, 8, 0),
            VerticalContentAlignment = VerticalAlignment.Center,
            Background = new SolidColorBrush(Color.FromRgb(0x13, 0x13, 0x1D)),
            Foreground = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.FromRgb(0x30, 0x30, 0x3E))
        };
        var feldHost = Zeigen(feld, 240, 56);
        feldHost.UpdateLayout();
        var feldScroll = Finde<ScrollViewer>(feld).Single();
        var feldPresenter = Finde<ScrollContentPresenter>(feldScroll).Single();
        var delta = feldScroll.ActualWidth - feldPresenter.ActualWidth;
        var textRand = feldScroll.Padding.Left + feldScroll.Padding.Right;
        Assert.True(Math.Abs(delta - textRand) < 0.6,
            "Das einzeilige Feld reserviert eine Leiste. Delta=" + delta.ToString("0.##")
            + " Padding=" + feldScroll.Padding
            + " V=" + feldScroll.VerticalScrollBarVisibility);
        Assert.Equal(@"C:\Labs\Gering Digital\LabSuite", feld.Text);

        var mehrzeilig = new TextBox
        {
            Width = 220,
            Height = 70,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.NoWrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Text = string.Join(Environment.NewLine, Enumerable.Repeat("Lernstand bleibt erhalten", 12)),
            Background = new SolidColorBrush(Color.FromRgb(0x13, 0x13, 0x1D)),
            Foreground = Brushes.White
        };
        var mehrHost = Zeigen(mehrzeilig, 240, 90);
        mehrHost.UpdateLayout();
        var mehrScroll = Finde<ScrollViewer>(mehrzeilig).Single();
        mehrScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        mehrHost.UpdateLayout();
        var mehrLeiste = Finde<ScrollBar>(mehrzeilig).Single(bar => bar.Orientation == Orientation.Vertical && bar.ActualWidth > 1);
        Assert.InRange(mehrLeiste.ActualWidth, breite - 0.6, breite + 0.6);
        var mehrBild = Bild(mehrScroll);
        Speichern(mehrBild, Path.Combine(ordner, "render-dialog.png"));
        var mehrStreifen = Streifen(mehrBild, senkrecht: true);
        Assert.Equal(0, HellePixel(mehrStreifen));
        Assert.True(ViolettePixel(mehrStreifen) > 8, "Der Griff im Textfeld fehlt im Bild.");

        foreach (var fenster in Application.Current.Windows.Cast<Window>().ToList())
            fenster.Close();
    }

    private static ScrollViewer Bereich(bool horizontal)
    {
        var viewer = new ScrollViewer
        {
            Width = horizontal ? 280 : 360,
            Height = horizontal ? 72 : 220,
            Background = new SolidColorBrush(Color.FromRgb(0x09, 0x09, 0x0F)),
            VerticalScrollBarVisibility = horizontal ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = horizontal ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled,
            Content = horizontal
                ? new Border { Width = 640, Height = 28, Background = new SolidColorBrush(Color.FromRgb(0x13, 0x13, 0x1D)) }
                : Karten(640)
        };
        Zeigen(viewer, viewer.Width, viewer.Height);
        viewer.UpdateLayout();
        return viewer;
    }

    private static StackPanel Karten(double hoehe)
    {
        var panel = new StackPanel();
        var namen = new[] { "JSLab", "PythonLab", "C#Lab", "SQLLab", "NetLab", "LinuxLab", "FixLab", "PowerShellLab" };
        foreach (var name in namen)
        {
            panel.Children.Add(new Border
            {
                Height = Math.Max(36, hoehe / namen.Length),
                Margin = new Thickness(16, 8, 16, 0),
                CornerRadius = new CornerRadius(12),
                Background = new SolidColorBrush(Color.FromRgb(0x13, 0x13, 0x1D)),
                Child = new TextBlock
                {
                    Text = name,
                    Margin = new Thickness(12, 8, 12, 8),
                    Foreground = Brushes.White,
                    FontSize = 16
                }
            });
        }
        return panel;
    }

    private static Window Zeigen(FrameworkElement inhalt, double breite, double hoehe)
    {
        var fenster = new Window
        {
            Width = breite + 16,
            Height = hoehe + 16,
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            ShowActivated = false,
            Background = new SolidColorBrush(Color.FromRgb(0x09, 0x09, 0x0F)),
            Content = inhalt,
            Left = -3200,
            Top = 40
        };
        fenster.Show();
        fenster.UpdateLayout();
        return fenster;
    }

    // Render() zeichnet ein bereits eingehängtes Element an seinem Layoutversatz und schneidet die Leiste ab.
    private static BitmapSource Bild(FrameworkElement element, double dpi = 96)
    {
        element.UpdateLayout();
        var faktor = dpi / 96.0;
        var dipBreite = Math.Max(1, element.ActualWidth);
        var dipHoehe = Math.Max(1, element.ActualHeight);
        var breite = Math.Max(1, (int)Math.Round(dipBreite * faktor));
        var hoehe = Math.Max(1, (int)Math.Round(dipHoehe * faktor));
        var zeichnung = new DrawingVisual();
        using (var kontext = zeichnung.RenderOpen())
        {
            var pinsel = new VisualBrush(element)
            {
                Stretch = Stretch.Fill,
                AlignmentX = AlignmentX.Left,
                AlignmentY = AlignmentY.Top
            };
            kontext.DrawRectangle(pinsel, null, new Rect(0, 0, dipBreite, dipHoehe));
        }
        var bild = new RenderTargetBitmap(breite, hoehe, dpi, dpi, PixelFormats.Pbgra32);
        bild.Render(zeichnung);
        return bild;
    }

    private static BitmapSource Streifen(BitmapSource bild, bool senkrecht)
    {
        var dicke = Math.Min(8, senkrecht ? bild.PixelWidth : bild.PixelHeight);
        var rect = senkrecht
            ? new Int32Rect(bild.PixelWidth - dicke, 0, dicke, bild.PixelHeight)
            : new Int32Rect(0, bild.PixelHeight - dicke, bild.PixelWidth, dicke);
        var bytes = new byte[rect.Width * rect.Height * 4];
        bild.CopyPixels(rect, bytes, rect.Width * 4, 0);
        var ausschnitt = BitmapSource.Create(rect.Width, rect.Height, bild.DpiX, bild.DpiY, PixelFormats.Pbgra32, null, bytes, rect.Width * 4);
        ausschnitt.Freeze();
        return ausschnitt;
    }

    private static void Speichern(BitmapSource bild, string pfad)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bild));
        using var stream = File.Create(pfad);
        encoder.Save(stream);
    }

    private static int HellePixel(BitmapSource bild)
    {
        var bytes = Pixel(bild);
        var treffer = 0;
        for (var i = 0; i < bytes.Length; i += 4)
        {
            var b = bytes[i];
            var g = bytes[i + 1];
            var r = bytes[i + 2];
            if (r > 210 && g > 210 && b > 210)
                treffer++;
        }
        return treffer;
    }

    private static int ViolettePixel(BitmapSource bild)
    {
        var bytes = Pixel(bild);
        var treffer = 0;
        for (var i = 0; i < bytes.Length; i += 4)
        {
            var b = bytes[i];
            var g = bytes[i + 1];
            var r = bytes[i + 2];
            if (b > 160 && r > 110 && b > g + 25)
                treffer++;
        }
        return treffer;
    }

    private static byte[] Pixel(BitmapSource bild)
    {
        var bytes = new byte[bild.PixelWidth * bild.PixelHeight * 4];
        bild.CopyPixels(bytes, bild.PixelWidth * 4, 0);
        return bytes;
    }

    private static IEnumerable<T> Finde<T>(DependencyObject wurzel) where T : DependencyObject
    {
        if (wurzel == null)
            yield break;
        var anzahl = VisualTreeHelper.GetChildrenCount(wurzel);
        for (var i = 0; i < anzahl; i++)
        {
            var kind = VisualTreeHelper.GetChild(wurzel, i);
            if (kind is T treffer)
                yield return treffer;
            foreach (var tiefer in Finde<T>(kind))
                yield return tiefer;
        }
    }

    private static string QuellDatei(params string[] teile)
    {
        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner != null && !File.Exists(Path.Combine(ordner.FullName, "LabSuite.sln")))
            ordner = ordner.Parent;
        if (ordner == null)
            throw new DirectoryNotFoundException("LabSuite.sln nicht gefunden.");
        return Path.Combine(new[] { ordner.FullName }.Concat(teile).ToArray());
    }
}
