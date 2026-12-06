using System.Windows;

namespace LabSuite;

public partial class App : Application
{
    private Mutex _mutex;
    private bool _mutexGehalten;
    private EventWaitHandle _aktivieren;
    private volatile bool _ende;
    private Thread _lauschen;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += (_, ev) =>
        {
            try
            {
                var ordner = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LabSuite");
                Directory.CreateDirectory(ordner);
                File.AppendAllText(Path.Combine(ordner, "fehler.log"), DateTime.Now.ToString("s") + " " + ev.Exception + Environment.NewLine);
            }
            catch (IOException) { }
            ev.Handled = true;
            try
            {
                MessageBox.Show(
                    "Das hat nicht geklappt: " + ev.Exception.Message,
                    Produkt.Name,
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch (InvalidOperationException) { }
        };
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        _mutex = new Mutex(false, @"Local\GeringDigital.LabSuite");
        try
        {
            _mutexGehalten = _mutex.WaitOne(0);
        }
        catch (AbandonedMutexException)
        {
            _mutexGehalten = true;
        }

        _aktivieren = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\GeringDigital.LabSuite.Activate");
        if (!_mutexGehalten)
        {
            try { _aktivieren.Set(); } catch (ObjectDisposedException) { }
            Shutdown();
            return;
        }

        var fenster = new MainWindow();
        MainWindow = fenster;
        fenster.Show();
        _lauschen = new Thread(Lauschen) { IsBackground = true, Name = "LabSuite.Activate" };
        _lauschen.Start();
    }

    private void Lauschen()
    {
        while (!_ende)
        {
            bool signal;
            try { signal = _aktivieren.WaitOne(400); }
            catch (ObjectDisposedException) { return; }
            if (signal && !_ende)
                Dispatcher.BeginInvoke(new Action(NachVorn));
        }
    }

    private void NachVorn()
    {
        var fenster = MainWindow;
        if (fenster == null)
            return;
        if (fenster.WindowState == WindowState.Minimized)
            fenster.WindowState = WindowState.Normal;
        fenster.Show();
        fenster.Activate();
        fenster.Topmost = true;
        fenster.Topmost = false;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _ende = true;
        if (_mutexGehalten)
        {
            try { _mutex.ReleaseMutex(); } catch (ApplicationException) { }
        }
        base.OnExit(e);
    }
}
