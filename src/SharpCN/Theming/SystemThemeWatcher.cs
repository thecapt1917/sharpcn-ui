using Microsoft.Win32;

namespace SharpCN.Theming;

/// <summary>
/// Monitors the Windows Apps light/dark theme preference via the registry and system events.
/// </summary>
internal static class SystemThemeWatcher
{
    private const string PersonalizeSubKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string AppsUseLightThemeValue = "AppsUseLightTheme";

    private static bool _isListening;
    private static bool _lastIsDark = ReadSystemIsDark();

    /// <summary>
    /// Raised when the Windows system light/dark preference changes.
    /// </summary>
    public static event EventHandler<bool>? SystemThemeChanged;

    /// <summary>
    /// Gets whether Windows is currently configured to use dark mode for apps.
    /// </summary>
    public static bool IsSystemDark => ReadSystemIsDark();

    /// <summary>
    /// Starts listening for Windows theme preference changes if not already started.
    /// </summary>
    public static void EnsureListening()
    {
        if (_isListening)
        {
            return;
        }

        _isListening = true;
        _lastIsDark = ReadSystemIsDark();
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
    }

    private static void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category != UserPreferenceCategory.General)
        {
            return;
        }

        bool isDark = ReadSystemIsDark();
        if (isDark != _lastIsDark)
        {
            _lastIsDark = isDark;
            SystemThemeChanged?.Invoke(null, isDark);
        }
    }

    private static bool ReadSystemIsDark()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(PersonalizeSubKey);
            object? value = key?.GetValue(AppsUseLightThemeValue);
            if (value is int intVal)
            {
                return intVal == 0;
            }
        }
        catch
        {
            // Fallback gracefully to Light mode if registry cannot be read.
        }

        return false;
    }
}
