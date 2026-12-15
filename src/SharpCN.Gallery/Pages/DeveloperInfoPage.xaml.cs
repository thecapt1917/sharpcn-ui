using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using SharpCN.Controls;
using SharpCN.Primitives;
using SharpCN.Theming;

namespace SharpCN.Gallery.Pages;

public partial class DeveloperInfoPage : UserControl
{
    private const string GitHubProfileUrl = "https://github.com/thecapt1917";
    private const string GitHubRepoUrl = "https://github.com/thecapt1917/sharpcn-ui";
    private const string GitHubDocsUrl = "https://github.com/thecapt1917/sharpcn-ui/blob/main/DOCS.md";
    private const string GitHubIssuesUrl = "https://github.com/thecapt1917/sharpcn-ui/issues";

    public DeveloperInfoPage()
    {
        InitializeComponent();
        PopulateDiagnostics();
        Loaded += (_, _) =>
        {
            ThemeManager.ThemeChanged += OnThemeChanged;
            UpdateThemeInfo();
        };
        Unloaded += (_, _) => ThemeManager.ThemeChanged -= OnThemeChanged;
    }

    private void PopulateDiagnostics()
    {
        Assembly asm = typeof(SharpWindow).Assembly;
        string? infoVersion = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        string versionText = !string.IsNullOrWhiteSpace(infoVersion)
            ? infoVersion.Split('+')[0]
            : asm.GetName().Version?.ToString(3) ?? "1.0.0";

        LibraryVersionText.Text = $"v{versionText}";
        RuntimeText.Text = RuntimeInformation.FrameworkDescription;
        OsText.Text = $"{RuntimeInformation.OSDescription} ({RuntimeInformation.ProcessArchitecture})";
        MotionInfoText.Text = MotionHelper.IsReducedMotionEnabled ? "Enabled (OS Reduced Motion)" : "Disabled (Full Animations)";
        UpdateThemeInfo();
    }

    private void OnThemeChanged(object? sender, ThemeChangedEventArgs e) => UpdateThemeInfo();

    private void UpdateThemeInfo()
    {
        string mode = ThemeManager.IsDark ? "Dark" : "Light";
        ThemeInfoText.Text = $"{ThemeManager.CurrentTheme.Name} · {mode} · {ThemeManager.Radius:0.#}px · {ThemeManager.Density}";
    }

    private void OnOpenProfileClick(object sender, RoutedEventArgs e) => OpenExternalUrl(GitHubProfileUrl);

    private void OnOpenRepoClick(object sender, RoutedEventArgs e) => OpenExternalUrl(GitHubRepoUrl);

    private void OnOpenDocsClick(object sender, RoutedEventArgs e) => OpenExternalUrl(GitHubDocsUrl);

    private void OnOpenIssuesClick(object sender, RoutedEventArgs e) => OpenExternalUrl(GitHubIssuesUrl);

    private void OnCopyInstallClick(object sender, RoutedEventArgs e)
    {
        Clipboard.SetText("dotnet add package SharpCN");
        ToastService.Success("Copied to clipboard", "dotnet add package SharpCN", owner: this);
    }

    private void OpenExternalUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            ToastService.Error("Unable to open link", ex.Message, owner: this);
        }
    }
}
