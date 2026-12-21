using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Input;
using System.Xml;
using ICSharpCode.AvalonEdit.Highlighting;
using ICSharpCode.AvalonEdit.Highlighting.Xshd;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using DevSuite.Speicherung;

namespace PowerShellLab;

public sealed class Lernstand
{
    public string Auswahl { get; set; } = "echo";
    public Dictionary<string, string> Code { get; set; } = new();
    public HashSet<string> Geloest { get; set; } = new();
}

public partial class MainWindow : Window
{
    private readonly string _local = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeringDigital", "PowerShellLab");
    private readonly string _progressFile;
    private readonly System.Windows.Threading.DispatcherTimer _saveTimer = new() { Interval = TimeSpan.FromMilliseconds(700) };
    private Lernstand _state = new();
    private Aufgabe? _current;
    private string? _shell;
    private CancellationTokenSource? _running;
    private bool _ready;
    private bool _loading;
    private string? _loadWarning;
    private bool _allowSave = true;
    private string? _lastSaved;
    private string? _recoveryFile;
    private bool _executionConfirmed;
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        // Same native dark-window setting as C#Lab / PythonLab; Windows 11 additionally honors caption color.
        var hwnd = new WindowInteropHelper(this).Handle;
        int dark = 1;
        if (DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int)) != 0)
            DwmSetWindowAttribute(hwnd, 19, ref dark, sizeof(int));
        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
        {
            int caption = 0x100C0A; // COLORREF: #0A0C10, the actual background brush
            int text = 0xE4DCD8;    // #D8DCE4
            DwmSetWindowAttribute(hwnd, 35, ref caption, sizeof(int));
            DwmSetWindowAttribute(hwnd, 36, ref text, sizeof(int));
        }
    }

    private void KeyboardShortcuts(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F5 && Keyboard.Modifiers == ModifierKeys.Shift) { _running?.Cancel(); e.Handled = true; }
        else if (e.Key == Key.F5) { Run(sender, e); e.Handled = true; }
        else if (e.Key == Key.F6) { Check(sender, e); e.Handled = true; }
        else if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control && Editor.IsKeyboardFocusWithin)
        { Run(sender, e); e.Handled = true; }
        else if (e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control) { Save(); e.Handled = true; }
    }
    private const string Free = "frei";
    private const string FreeCode = "# Dein eigenes Skript\nWrite-Output 'Hallo PowerShell!'\n";
    private string CurrentKey => _current?.Id ?? Free;

    public MainWindow()
    {
        InitializeComponent();
        using (var stream = typeof(MainWindow).Assembly.GetManifestResourceStream("PowerShellLab.PowerShellDunkel.xshd")!)
        using (var reader = XmlReader.Create(stream))
            Editor.SyntaxHighlighting = HighlightingLoader.Load(reader, HighlightingManager.Instance);
        Editor.Options.ConvertTabsToSpaces = true;
        Editor.Options.IndentationSize = 4;
        Editor.Options.EnableHyperlinks = false;
        Editor.Options.EnableEmailHyperlinks = false;
        PreviewKeyDown += KeyboardShortcuts;
        var fallback = Path.Combine(_local, "fortschritt.json");
        var location = GlobalerLernstand.Ermitteln("PowerShellLab", fallback, fallback);
        _progressFile = location.Datei;
        _loadWarning = location.Hinweis;
        try
        {
            if (File.Exists(_progressFile))
            {
                _lastSaved = File.ReadAllText(_progressFile);
                _state = JsonSerializer.Deserialize<Lernstand>(_lastSaved) ?? throw new JsonException();
                if (_state.Code == null || _state.Geloest == null) throw new JsonException();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _state = new();
            _allowSave = false;
            _loadWarning = "Der vorhandene Lernstand konnte nicht gelesen werden; er bleibt unverändert. Änderungen dieser Sitzung werden nicht gespeichert.";
        }
        try
        {
            var config = Path.Combine(_local, "powershell-pfad.txt");
            if (File.Exists(config))
            {
                var saved = File.ReadAllText(config).Trim();
                if (Path.IsPathFullyQualified(saved) && IsShell(saved)) _shell = saved;
            }
        }
        catch (IOException) {} catch (UnauthorizedAccessException) {}
        _shell ??= PowerShellRunner.Find();
        UpdateRuntime();
        _saveTimer.Tick += (_, _) => { _saveTimer.Stop(); Save(); };
        Closing += (_, _) => { _running?.Cancel(); _saveTimer.Stop(); Save(); };
        _ready = true;
        RefreshList();
        var index = Array.FindIndex(Lernpfad.Alle, a => a.Id == _state.Auswahl);
        if (_state.Auswahl == Free) Load(null); else Lessons.SelectedIndex = Math.Max(0, index);
        SaveStatus.Text = "Lernstand: " + _progressFile + (_loadWarning is null ? "" : " | " + _loadWarning);
    }

    private static bool IsShell(string path) => PowerShellRunner.IsShell(path);
    private void UpdateRuntime()
    {
        RuntimeStatus.Text = _shell is null ? "PowerShell nicht gefunden – EXE auswählen" : "PowerShell · " + _shell;
        RuntimeStatus.ToolTip = RuntimeStatus.Text;
    }

    private void SelectShell(object sender, RoutedEventArgs e)
    {
        if (_running != null) return;
        var dialog = new OpenFileDialog { Filter = "PowerShell (powershell.exe;pwsh.exe)|powershell.exe;pwsh.exe", CheckFileExists = true, Title = "Windows PowerShell oder PowerShell 7 auswählen" };
        if (dialog.ShowDialog(this) != true) return;
        if (!IsShell(dialog.FileName)) return;
        _shell = dialog.FileName;
        UpdateRuntime();
        try { GlobalerLernstand.AtomarSchreiben(Path.Combine(_local, "powershell-pfad.txt"), _shell); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Feedback.Text = "PowerShell-Pfad konnte nicht gespeichert werden."; }
    }

    private void RefreshList()
    {
        var selected = Lessons.SelectedIndex;
        _loading = true;
        Lessons.ItemsSource = Lernpfad.Alle.Select(a => (_state.Geloest.Contains(a.Id) ? "✓  " : "○  ") + a.Titel).ToArray();
        Lessons.SelectedIndex = selected;
        _loading = false;
        int n = Lernpfad.Alle.Count(a => _state.Geloest.Contains(a.Id));
        ProgressText.Text = $"{n} / {Lernpfad.Alle.Length} gelöst";
        ProgressBar.Maximum = Lernpfad.Alle.Length;
        ProgressBar.Value = n;
    }

    private void LessonChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready || _loading || _running != null || Lessons.SelectedIndex < 0) return;
        Load(Lernpfad.Alle[Lessons.SelectedIndex]);
    }

    private void Load(Aufgabe? exercise)
    {
        _current = exercise;
        _state.Auswahl = CurrentKey;
        _loading = true;
        if (exercise is null) Lessons.SelectedIndex = -1;
        if (_state.Code.TryGetValue(CurrentKey, out var saved))
        {
            var aktualisiert = exercise?.AktualisiereKopf(saved) ?? saved;
            Editor.Text = aktualisiert;
            if (aktualisiert != saved) _state.Code[CurrentKey] = aktualisiert;
        }
        else Editor.Text = exercise?.KommentierterStart ?? FreeCode;

        Input.Text = exercise?.Tests.First().Eingabe ?? "";
        TaskTitle.Text = exercise?.Titel ?? "Freier Editor";
        ExplanationPanel.Visibility = ExamplePanel.Visibility = exercise is null ? Visibility.Collapsed : Visibility.Visible;
        InputPanel.Visibility = exercise is null || exercise.HatEingabe ? Visibility.Visible : Visibility.Collapsed;
        Explanation.Text = exercise?.Anleitung.Erklaerung ?? "";
        TaskText.Text = exercise?.Anleitung.Auftrag ?? "Schreibe und starte eigene Skripte. PowerShell läuft lokal mit deinen Benutzerrechten, nicht in einer Sandbox. Führe nur vertrauenswürdigen Code aus.";
        InputDescription.Text = exercise?.Anleitung.Eingabe ?? "Optionaler Text für dein eigenes Skript.";
        AktualisiereBeispiel();
        Terminal.Clear();
        HintPanel.Visibility = Visibility.Collapsed;
        Feedback.Text = exercise != null && _state.Geloest.Contains(exercise.Id) ? "Bereits gelöst. Du kannst erneut üben." : "Noch nicht geprüft.";
        CheckButton.IsEnabled = exercise != null;
        NextButton.IsEnabled = exercise != null && exercise != Lernpfad.Alle.Last();
        _loading = false;
        ScheduleSave();
    }

    private void InputChanged(object sender, TextChangedEventArgs e)
    {
        if (!_ready || _loading) return;
        AktualisiereBeispiel();
    }

    private void AktualisiereBeispiel()
    {
        if (_current is null) { ExampleOutput.Text = ""; return; }
        var beispiel = _current.BeispielFuer(Input.Text);
        ExampleOutput.Text = beispiel is null
            ? "Eigene Eingabe – hierfür ist keine Beispielausgabe hinterlegt."
            : AusgabeLesbar(beispiel.Ausgabe);
    }

    private static string AusgabeLesbar(string ausgabe) => string.IsNullOrEmpty(ausgabe)
        ? "(keine Ausgabe – Terminal bleibt leer)" : ausgabe;

    private void EditorChanged(object sender, EventArgs e)
    {
        if (!_ready || _loading) return;
        _state.Code[CurrentKey] = Editor.Text;
        ScheduleSave();
    }

    private void ScheduleSave()
    {
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private void Save()
    {
        if (!_ready || !_allowSave) return;
        try
        {
            var json = JsonSerializer.Serialize(_state, new JsonSerializerOptions { WriteIndented = true });
            // A second running instance or synchronized change must not silently overwrite an outside edit.
            if (_recoveryFile is null && (File.Exists(_progressFile) ? File.ReadAllText(_progressFile) : null) != _lastSaved)
                _recoveryFile = Path.Combine(_local, "Konflikt-" + Guid.NewGuid().ToString("N") + ".json");
            if (_recoveryFile is not null)
            {
                GlobalerLernstand.AtomarSchreiben(_recoveryFile, json);
                SaveStatus.Text = "Lernstand extern geändert. Diese Sitzung wurde gesichert: " + _recoveryFile + " · Bitte neu starten.";
                return;
            }
            if (json != _lastSaved)
            {
                GlobalerLernstand.AtomarSchreiben(_progressFile, json);
                _lastSaved = json;
            }
            SaveStatus.Text = "Gespeichert · " + _progressFile + (_loadWarning is null ? "" : " | " + _loadWarning);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SaveStatus.Text = "Speichern fehlgeschlagen: " + ex.Message;
        }
    }

    private void FreeEditor(object sender, RoutedEventArgs e) { if (_running is null) Load(null); }
    private void ResetCode(object sender, RoutedEventArgs e)
    {
        if (_running != null) return;
        if (MessageBox.Show(this, "Deinen Code für diese Aufgabe zurücksetzen?", "Code zurücksetzen", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            Editor.Text = _current?.KommentierterStart ?? FreeCode;
    }
    private void Hint(object sender, RoutedEventArgs e)
    {
        if (_current is null) return;
        HintText.Text = _current.Anleitung.Tipp;
        HintPanel.Visibility = HintPanel.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
    }
    private void Solution(object sender, RoutedEventArgs e)
    {
        if (_current != null && _running == null) Terminal.Text = "Musterlösung:\n" + _current.Loesung;
    }
    private void Next(object sender, RoutedEventArgs e)
    {
        if (_current == null || _running != null) return;
        var next = Array.IndexOf(Lernpfad.Alle, _current) + 1;
        if (next < Lernpfad.Alle.Length) Lessons.SelectedIndex = next;
    }

    private async void Run(object sender, RoutedEventArgs e) => await Execute(false);
    private async void Check(object sender, RoutedEventArgs e) => await Execute(true);
    private void Stop(object sender, RoutedEventArgs e) => _running?.Cancel();

    private async Task Execute(bool check)
    {
        if (_running != null || (check && _current == null)) return;
        if (_shell == null || !IsShell(_shell))
        {
            Feedback.Text = "PowerShell nicht gefunden. Wähle powershell.exe oder pwsh.exe aus.";
            return;
        }
        if (!_executionConfirmed)
        {
            if (MessageBox.Show(this, "PowerShell führt deinen Code mit deinen Benutzerrechten aus. Der temporäre Arbeitsordner ist keine Sandbox. Führe nur Code aus, dem du vertraust. Fortfahren?", "Lokale Skriptausführung", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            _executionConfirmed = true;
        }
        using var cancellation = new CancellationTokenSource();
        _running = cancellation;
        RunButton.IsEnabled = CheckButton.IsEnabled = Lessons.IsEnabled = NextButton.IsEnabled = false;
        StopButton.IsEnabled = true;
        Editor.IsReadOnly = Input.IsReadOnly = true;
        Feedback.Text = check ? "Tests laufen …" : "PowerShell läuft …";
        Terminal.Text = "";
        var code = Editor.Text;
        try
        {
            if (!check)
            {
                var result = await PowerShellRunner.Run(_shell, code, Input.Text, cancellation.Token);
                Terminal.Text = result.Output + (string.IsNullOrEmpty(result.Error) ? "" : "\n" + result.Error);
                Feedback.Text = result.ExitCode == 0 ? "Ausführung beendet." : "PowerShell meldet einen Fehler (Code " + result.ExitCode + ").";
            }
            else
            {
                var exercise = _current!;
                int passed = 0, index = 0;
                foreach (var test in exercise.Tests)
                {
                    var result = await PowerShellRunner.Run(_shell, code, test.Eingabe, cancellation.Token);
                    var ok = result.Matches(test.Ausgabe);
                    if (ok) passed++;
                    Terminal.AppendText($"{(ok ? "✓" : "✗")} Test {++index}\n" +
                        (exercise.HatEingabe ? $"Eingabe:\n{(string.IsNullOrEmpty(test.Eingabe) ? "(leer)" : test.Eingabe)}\n" : "") +
                        $"Erwartet:\n{AusgabeLesbar(test.Ausgabe)}\nDeine Ausgabe:\n{AusgabeLesbar(result.Output)}\n" +
                        (string.IsNullOrWhiteSpace(result.Error) ? "" : $"Fehler:\n{result.Error}\n") + "\n");
                }
                if (passed == exercise.Tests.Length)
                {
                    _state.Geloest.Add(exercise.Id);
                    Feedback.Text = $"Bestanden · {passed}/{exercise.Tests.Length} Tests. Gut gemacht!";
                    RefreshList();
                    Save();
                }
                else Feedback.Text = $"{passed}/{exercise.Tests.Length} Tests bestanden. Vergleiche Soll und Ist im Terminal.";
            }
        }
        catch (OperationCanceledException) { Feedback.Text = "Ausführung abgebrochen."; }
        catch (Exception ex) { Feedback.Text = "PowerShell konnte nicht ausgeführt werden: " + ex.Message; }
        finally
        {
            _running = null;
            RunButton.IsEnabled = Lessons.IsEnabled = true;
            CheckButton.IsEnabled = _current != null;
            NextButton.IsEnabled = _current != null && _current != Lernpfad.Alle.Last();
            StopButton.IsEnabled = false;
            Editor.IsReadOnly = Input.IsReadOnly = false;
        }
    }
}

