using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using SharpCN.Controls;

namespace SharpCN.Gallery.Pages;

public partial class Wave5ShowcasePage : UserControl
{
    private readonly ObservableCollection<LogEntry> _logs = [];
    private int _logSeq = 1;

    public Wave5ShowcasePage()
    {
        InitializeComponent();
        InitializeCharts();
        InitializeLogs();
        FolderPathPicker.Path = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    }

    private void InitializeCharts()
    {
        DemoBarChart.Series =
        [
            new ChartSeries("SharpCN",
            [
                new ChartDataPoint("Jan", 420),
                new ChartDataPoint("Feb", 680),
                new ChartDataPoint("Mar", 910),
                new ChartDataPoint("Apr", 1240),
                new ChartDataPoint("May", 1580)
            ]),
            new ChartSeries("SharpCN.Icons",
            [
                new ChartDataPoint("Jan", 210),
                new ChartDataPoint("Feb", 390),
                new ChartDataPoint("Mar", 540),
                new ChartDataPoint("Apr", 760),
                new ChartDataPoint("May", 980)
            ])
        ];

        DemoLineChart.Series =
        [
            new ChartSeries("FPS",
            [
                new ChartDataPoint("T1", 59),
                new ChartDataPoint("T2", 60),
                new ChartDataPoint("T3", 58),
                new ChartDataPoint("T4", 60),
                new ChartDataPoint("T5", 60),
                new ChartDataPoint("T6", 59)
            ]),
            new ChartSeries("Memory (MB)",
            [
                new ChartDataPoint("T1", 32),
                new ChartDataPoint("T2", 34),
                new ChartDataPoint("T3", 33),
                new ChartDataPoint("T4", 35),
                new ChartDataPoint("T5", 34),
                new ChartDataPoint("T6", 33)
            ])
        ];

        DemoDonutChart.Points =
        [
            new ChartDataPoint("Inputs", 24),
            new ChartDataPoint("Surfaces", 14),
            new ChartDataPoint("Overlays", 18),
            new ChartDataPoint("Workspace", 12)
        ];
    }

    private void InitializeLogs()
    {
        _logs.Add(new LogEntry(LogLevel.Info, "SharpCN-UI v1.1.0 initialized (net10.0-windows)", "Host"));
        _logs.Add(new LogEntry(LogLevel.Debug, "Loaded DynamicResource theme tokens (Neutral / Default)", "Theme"));
        _logs.Add(new LogEntry(LogLevel.Info, "Verified 0 third-party NuGet dependencies", "Build"));
        _logs.Add(new LogEntry(LogLevel.Warning, "Monitor #2 DPI scale differs from primary display", "DPI"));
        _logs.Add(new LogEntry(LogLevel.Error, "Simulated sample error for severity badge preview", "Demo"));
        DemoLogViewer.ItemsSource = _logs;
    }

    private async void OnSimulateLoadingClick(object sender, RoutedEventArgs e)
    {
        DemoLoadingOverlay.IsLoading = true;
        await Task.Delay(1800);
        DemoLoadingOverlay.IsLoading = false;
    }

    private void OnAddInfoLogClick(object sender, RoutedEventArgs e)
        => _logs.Add(new LogEntry(LogLevel.Info, $"Build step #{_logSeq++} completed in 42ms", "Build"));

    private void OnAddWarnLogClick(object sender, RoutedEventArgs e)
        => _logs.Add(new LogEntry(LogLevel.Warning, $"Cache miss #{_logSeq++} — falling back to cold path", "Cache"));

    private void OnAddErrorLogClick(object sender, RoutedEventArgs e)
        => _logs.Add(new LogEntry(LogLevel.Error, $"Simulated exception #{_logSeq++} captured by diagnostics", "Runtime"));
}
