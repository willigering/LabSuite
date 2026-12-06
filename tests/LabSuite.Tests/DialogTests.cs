using System.Windows;
using System.Windows.Media;
using Xunit;

namespace LabSuite.Tests;

public class DialogTests
{
    [Fact]
    public void UpdateKnopfLaesstSichErzeugen()
    {
        Exception fehler = null;
        var thread = new Thread(() =>
        {
            try
            {
                var abbrechen = Dialoge.Knopf("Abbrechen", false);
                var aktualisieren = Dialoge.Knopf("Aktualisieren", true);
                aktualisieren.ApplyTemplate();
                Assert.Equal("Aktualisieren", aktualisieren.Content);
                Assert.IsType<System.Windows.Controls.Border>(VisualTreeHelper.GetChild(aktualisieren, 0));
                Assert.NotNull(abbrechen.Template);
            }
            catch (Exception ex)
            {
                fehler = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(20)));
        if (fehler != null)
            throw fehler;
    }
}
