using System.Diagnostics;
using System.IO;
using System.Text;

namespace PowerShellLab;

public sealed record PowerShellResult(int ExitCode, string Output, string Error)
{
    public bool Matches(string expected) => ExitCode == 0 && string.IsNullOrWhiteSpace(Error)
        && Normalize(Output) == Normalize(expected);
    private static string Normalize(string s) => s.Replace("\r\n", "\n").TrimEnd('\n');
}

public static class PowerShellRunner
{
    public static bool IsShell(string path) => File.Exists(path) &&
        (Path.GetFileName(path).Equals("powershell.exe", StringComparison.OrdinalIgnoreCase) ||
         Path.GetFileName(path).Equals("pwsh.exe", StringComparison.OrdinalIgnoreCase));

    public static string? Find()
    {
        // Windows PowerShell 5.1 is included in Windows. Prefer the fixed system location.
        var system = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
        if (IsShell(system)) return system;
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var pwsh = Path.Combine(programFiles, "PowerShell", "7", "pwsh.exe");
        if (IsShell(pwsh)) return pwsh;
        return null;
    }

    private const int OutputLimit = 64 * 1024;

    private static async Task<string> Capture(StreamReader reader, CancellationToken token)
    {
        var output = new StringBuilder();
        var buffer = new char[2048];
        int n;
        while ((n = await reader.ReadAsync(buffer.AsMemory(), token)) > 0)
        {
            if (output.Length < OutputLimit)
                output.Append(buffer, 0, Math.Min(n, OutputLimit - output.Length));
        }
        return output.Length == OutputLimit ? output + "\n[Ausgabe begrenzt]" : output.ToString();
    }

    public static async Task<PowerShellResult> Run(string exe, string code, string input, CancellationToken token)
    {
        if (!IsShell(exe)) throw new IOException("Keine gültige PowerShell-EXE ausgewählt.");
        // The script is executed only following an explicit user action in the learning UI.
        // No elevation, no change to execution policy, no user profiles loaded.
        var folder = Path.Combine(Path.GetTempPath(), "PowerShellLab-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            // Pass the script as data to the PowerShell process. The fixed bootstrap sets text encoding
            // and evaluates the learner's input; the separate LAB_INPUT value is never interpolated into code.
            var script = "[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)\n" +
                         "$ErrorActionPreference = 'Stop'\n$ProgressPreference = 'SilentlyContinue'\n" +
                         "try { & ([scriptblock]::Create($env:LAB_SCRIPT)) } catch { [Console]::Error.WriteLine($_.ToString()); exit 1 }";
            var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
            if (code.Length > 24000 || input.Length > 24000)
                return new(-1, "", "Skript oder Eingabe ist zu lang (maximal 24.000 Zeichen).");
            var info = new ProcessStartInfo(exe)
            {
                WorkingDirectory = folder, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
            };
            foreach (var arg in new[] { "-NoLogo", "-NoProfile", "-NonInteractive", "-OutputFormat", "Text", "-EncodedCommand", encoded })
                info.ArgumentList.Add(arg);
            info.Environment["LAB_SCRIPT"] = code;
            info.Environment["LAB_INPUT"] = input;
            using var process = new Process { StartInfo = info };
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
            deadline.CancelAfter(TimeSpan.FromSeconds(15));
            var ct = deadline.Token;
            ct.ThrowIfCancellationRequested();
            process.Start();
            using var registration = ct.Register(() => { try { if (!process.HasExited) process.Kill(true); } catch { } });
            var stdout = Capture(process.StandardOutput, ct);
            var stderr = Capture(process.StandardError, ct);
            try
            {
                process.StandardInput.Close();
                await process.WaitForExitAsync(ct);
                var result = new PowerShellResult(process.ExitCode, await stdout, await stderr);
                ct.ThrowIfCancellationRequested();
                return result;
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                return new(-1, "", "Zeitlimit erreicht (15 Sekunden). Prüfe deine Schleifen.");
            }
            finally
            {
                try { if (!process.HasExited) process.Kill(true); } catch { }
                try { await Task.WhenAll(stdout, stderr); } catch { }
            }
        }
        finally
        {
            try { Directory.Delete(folder, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
