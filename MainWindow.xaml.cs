using System.IO;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace RAMMonitor;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(5) };
    private readonly ObservableCollection<ProcessRow> _processRows = new();
    private bool _eulaConfirmedThisSession;
    private bool _cleanupLatched;
    private bool _cleanupRunning;
    private bool _initializing = true;

    public MainWindow()
    {
        InitializeComponent();
        ProcessesGrid.ItemsSource = _processRows;
        Loaded += (_, _) =>
        {
            _initializing = false;
            UpdateModeUi();
            RefreshAll();
        };
        _timer.Tick += (_, _) => RefreshAll();
        _timer.Start();
    }

    private bool IsAutomatic => ModeSelector.SelectedIndex == 0;
    private int SelectedThreshold => LevelSelector.SelectedIndex switch
    {
        0 => ParseThreshold(LowThresholdBox.Text, 40),
        1 => ParseThreshold(MediumThresholdBox.Text, 50),
        _ => ParseThreshold(HighThresholdBox.Text, 60)
    };

    private static int ParseThreshold(string text, int fallback) =>
        int.TryParse(text, out int value) && value is >= 1 and <= 99 ? value : fallback;

    private bool ThresholdsValid()
    {
        bool ok = int.TryParse(LowThresholdBox.Text, out int low) &&
                  int.TryParse(MediumThresholdBox.Text, out int medium) &&
                  int.TryParse(HighThresholdBox.Text, out int high) &&
                  low is >= 1 and <= 97 && medium is >= 2 and <= 98 &&
                  high is >= 3 and <= 99 && low < medium && medium < high;
        ThresholdValidationText.Text = ok
            ? "Thresholds valid. Automatic cleanup rearms after RAM falls 5 percentage points below the active threshold."
            : "Invalid thresholds: enter whole numbers from 1–99 and ensure Low < Medium < High.";
        ThresholdValidationText.Foreground = ok ? System.Windows.Media.Brushes.SeaGreen : System.Windows.Media.Brushes.Firebrick;
        return ok;
    }

    private void Threshold_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_initializing || ThresholdValidationText is null) return;
        bool valid = ThresholdsValid();
        if (valid) _cleanupLatched = false;
        UpdateThresholdLabel();
    }

    private void LevelSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing || ThresholdText is null) return;
        _cleanupLatched = false;
        UpdateThresholdLabel();
    }

    private void ModeSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing || StatusText is null) return;
        _cleanupLatched = false;
        UpdateModeUi();
    }

    private void UpdateModeUi()
    {
        bool auto = IsAutomatic;
        LevelSelector.IsEnabled = auto;
        LowThresholdBox.IsEnabled = auto;
        MediumThresholdBox.IsEnabled = auto;
        HighThresholdBox.IsEnabled = auto;
        AutoModeHint();
        UpdateThresholdLabel();
        if (!auto)
            StatusText.Text = _eulaConfirmedThisSession
                ? "Manual mode: cleanup runs only when you press Clean up now."
                : "Manual mode selected. Review and confirm the Sysinternals EULA before cleanup.";
    }

    private void AutoModeHint()
    {
        ModeHelpText.Text = IsAutomatic
            ? "Automatic mode checks RAM every 5 seconds and runs cleanup once when the selected threshold is reached."
            : "Manual mode disables automatic cleanup. Press the single Clean up now button whenever you want to run RAMMap.";
    }

    private void UpdateThresholdLabel()
    {
        if (ThresholdText is null) return;
        int threshold = SelectedThreshold;
        ThresholdText.Text = IsAutomatic ? $"Automatic threshold: {threshold}%" : "Automatic cleanup: off";
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => RefreshAll();

    private void RefreshAll()
    {
        try
        {
            var memory = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
            if (!GlobalMemoryStatusEx(ref memory))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());

            ulong total = memory.TotalPhys;
            ulong available = memory.AvailPhys;
            ulong used = total - available;
            double percent = total == 0 ? 0 : used * 100.0 / total;

            TotalRamText.Text = FormatBytes(total);
            UsedRamText.Text = FormatBytes(used);
            AvailableRamText.Text = FormatBytes(available);
            UsageText.Text = $"{percent:F1}%";
            UsageBar.Value = Math.Clamp(percent, 0, 100);
            LastCheckText.Text = $"Last check: {DateTime.Now:yyyy-MM-dd HH:mm:ss}";
            RefreshProcesses();

            if (IsAutomatic && _eulaConfirmedThisSession && ThresholdsValid())
            {
                int threshold = SelectedThreshold;
                if (percent < threshold - 5)
                    _cleanupLatched = false;

                if (percent >= threshold && !_cleanupLatched && !_cleanupRunning)
                {
                    _cleanupLatched = true;
                    _ = RunCleanupAsync(true);
                }
            }
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Monitoring error: {ex.Message}";
        }
    }

    private void RefreshProcesses()
    {
        var rows = new List<ProcessRow>();
        foreach (var process in Process.GetProcesses())
        {
            try { rows.Add(new ProcessRow(process.ProcessName, process.Id, process.WorkingSet64 / 1048576.0)); }
            catch { /* Process may exit or deny access during enumeration. */ }
            finally { process.Dispose(); }
        }
        _processRows.Clear();
        foreach (var row in rows.OrderByDescending(x => x.MemoryMb).Take(10))
            _processRows.Add(row);
    }

    private void Eula_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            string path = GetRamMapPath();
            Process.Start(new ProcessStartInfo { FileName = path, WorkingDirectory = Path.GetDirectoryName(path)!, UseShellExecute = true });
            StatusText.Text = "RAMMap opened. Review and accept the Sysinternals EULA in RAMMap itself. The app will not accept it automatically.";
        }
        catch (Exception ex) { StatusText.Text = $"Could not open RAMMap: {ex.Message}"; }
    }

    private void ConfirmEula_Click(object sender, RoutedEventArgs e)
    {
        var answer = MessageBox.Show(
            "Have you personally reviewed and accepted the Sysinternals license agreement in RAMMap?",
            "EULA confirmation", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes) return;

        _eulaConfirmedThisSession = true;
        CleanupButton.IsEnabled = true;
        ConfirmEulaButton.IsEnabled = false;
        StatusText.Text = "EULA confirmed for this session. " +
            (IsAutomatic ? $"Automatic cleanup is active at {SelectedThreshold}%." : "Manual cleanup is ready.");
        RefreshAll();
    }

    private async void Cleanup_Click(object sender, RoutedEventArgs e)
    {
        if (!_eulaConfirmedThisSession)
        {
            StatusText.Text = "Review and confirm the Sysinternals EULA first.";
            return;
        }
        await RunCleanupAsync(false);
    }

    private async Task RunCleanupAsync(bool automatic)
    {
        if (_cleanupRunning || !_eulaConfirmedThisSession) return;
        _cleanupRunning = true;
        CleanupButton.IsEnabled = false;
        StatusText.Text = automatic
            ? $"RAM reached {SelectedThreshold}%. Running RAMMap -Ew..."
            : "Manual cleanup requested. Running RAMMap -Ew...";

        try
        {
            string path = GetRamMapPath();
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = path,
                    Arguments = "-Ew",
                    WorkingDirectory = Path.GetDirectoryName(path)!,
                    UseShellExecute = true
                }
            };
            if (!process.Start()) throw new InvalidOperationException("Windows did not start RAMMap.");

            bool exited = await Task.Run(() => process.WaitForExit(30000));
            if (!exited)
                StatusText.Text = "RAMMap has not exited after 30 seconds. Check for a RAMMap dialog or license prompt.";
            else
                StatusText.Text = process.ExitCode == 0
                    ? $"RAMMap -Ew process exited successfully (exit code 0) at {DateTime.Now:T}. Verify the memory reading after refresh."
                    : $"RAMMap exited with code {process.ExitCode}. Check RAMMap's own messages and permissions.";
        }
        catch (Exception ex) { StatusText.Text = $"RAMMap cleanup failed: {ex.Message}"; }
        finally
        {
            _cleanupRunning = false;
            CleanupButton.IsEnabled = _eulaConfirmedThisSession;
        }
    }

    private static string GetRamMapPath()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Resources", "RAMMap", "RAMMap.exe");
        if (!File.Exists(path)) throw new FileNotFoundException("RAMMap.exe not found at " + path);
        return path;
    }

    private static string FormatBytes(ulong bytes) => $"{bytes / 1073741824.0:F2} GB";

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MemoryStatusEx
    {
        public uint Length, MemoryLoad;
        public ulong TotalPhys, AvailPhys, TotalPageFile, AvailPageFile, TotalVirtual, AvailVirtual, AvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);

    public sealed record ProcessRow(string Name, int ProcessId, double MemoryMb);
}
