using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Microsoft.Win32;

namespace SharpCN.Controls;

/// <summary>
/// Dialog selection mode for <see cref="PathPicker"/>.
/// </summary>
public enum PathPickerMode
{
    /// <summary>Select an existing file using <see cref="OpenFileDialog"/>.</summary>
    OpenFile,
    /// <summary>Select a destination file path using <see cref="SaveFileDialog"/>.</summary>
    SaveFile,
    /// <summary>Select a directory using <see cref="OpenFolderDialog"/>.</summary>
    OpenFolder
}

/// <summary>
/// A single-line desktop file or folder path input with a built-in native Windows browse button,
/// optional clear action, and live filesystem existence validation.
/// </summary>
[TemplatePart(Name = PartBrowseButton, Type = typeof(ButtonBase))]
[TemplatePart(Name = PartClearButton, Type = typeof(ButtonBase))]
public class PathPicker : Control
{
    private const string PartBrowseButton = "PART_BrowseButton";
    private const string PartClearButton = "PART_ClearButton";

    private ButtonBase? _browseButton;
    private ButtonBase? _clearButton;
    private DispatcherTimer? _validationDebounceTimer;

    /// <summary>Identifies the <see cref="PathChanged"/> routed event.</summary>
    public static readonly RoutedEvent PathChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(PathChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(PathPicker));

    /// <summary>Identifies the <see cref="Mode"/> dependency property.</summary>
    public static readonly DependencyProperty ModeProperty =
        DependencyProperty.Register(
            nameof(Mode),
            typeof(PathPickerMode),
            typeof(PathPicker),
            new FrameworkPropertyMetadata(PathPickerMode.OpenFile, OnValidationRelevantChanged));

    /// <summary>Identifies the <see cref="Path"/> dependency property.</summary>
    public static readonly DependencyProperty PathProperty =
        DependencyProperty.Register(
            nameof(Path),
            typeof(string),
            typeof(PathPicker),
            new FrameworkPropertyMetadata(
                string.Empty,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnPathPropertyChanged));

    /// <summary>Identifies the <see cref="Placeholder"/> dependency property.</summary>
    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(
            nameof(Placeholder),
            typeof(string),
            typeof(PathPicker),
            new FrameworkPropertyMetadata("Select or paste a path..."));

    /// <summary>Identifies the <see cref="Filter"/> dependency property.</summary>
    public static readonly DependencyProperty FilterProperty =
        DependencyProperty.Register(
            nameof(Filter),
            typeof(string),
            typeof(PathPicker),
            new FrameworkPropertyMetadata("All Files (*.*)|*.*"));

    /// <summary>Identifies the <see cref="DialogTitle"/> dependency property.</summary>
    public static readonly DependencyProperty DialogTitleProperty =
        DependencyProperty.Register(
            nameof(DialogTitle),
            typeof(string),
            typeof(PathPicker),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="ValidateExistence"/> dependency property.</summary>
    public static readonly DependencyProperty ValidateExistenceProperty =
        DependencyProperty.Register(
            nameof(ValidateExistence),
            typeof(bool),
            typeof(PathPicker),
            new FrameworkPropertyMetadata(false, OnValidationRelevantChanged));

    /// <summary>Identifies the <see cref="AllowClear"/> dependency property.</summary>
    public static readonly DependencyProperty AllowClearProperty =
        DependencyProperty.Register(
            nameof(AllowClear),
            typeof(bool),
            typeof(PathPicker),
            new FrameworkPropertyMetadata(true, OnValidationRelevantChanged));

    /// <summary>Identifies the <see cref="IsReadOnly"/> dependency property.</summary>
    public static readonly DependencyProperty IsReadOnlyProperty =
        DependencyProperty.Register(
            nameof(IsReadOnly),
            typeof(bool),
            typeof(PathPicker),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(PathPicker),
            new FrameworkPropertyMetadata(new CornerRadius(8)));

    private static readonly DependencyPropertyKey IsPathValidPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(IsPathValid),
            typeof(bool),
            typeof(PathPicker),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="IsPathValid"/> read-only dependency property.</summary>
    public static readonly DependencyProperty IsPathValidProperty = IsPathValidPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey HasValidationErrorPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(HasValidationError),
            typeof(bool),
            typeof(PathPicker),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="HasValidationError"/> read-only dependency property.</summary>
    public static readonly DependencyProperty HasValidationErrorProperty = HasValidationErrorPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey ShowClearButtonPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(ShowClearButton),
            typeof(bool),
            typeof(PathPicker),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="ShowClearButton"/> read-only dependency property.</summary>
    public static readonly DependencyProperty ShowClearButtonProperty = ShowClearButtonPropertyKey.DependencyProperty;

    static PathPicker()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(PathPicker),
            new FrameworkPropertyMetadata(typeof(PathPicker)));
        FocusableProperty.OverrideMetadata(
            typeof(PathPicker),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Initializes a new instance of the <see cref="PathPicker"/> class.</summary>
    public PathPicker()
    {
        Unloaded += (_, _) => _validationDebounceTimer?.Stop();
    }

    /// <summary>Occurs when <see cref="Path"/> changes.</summary>
    public event RoutedEventHandler PathChanged
    {
        add => AddHandler(PathChangedEvent, value);
        remove => RemoveHandler(PathChangedEvent, value);
    }

    /// <summary>Gets or sets the dialog picker mode (<see cref="PathPickerMode.OpenFile"/>, <see cref="PathPickerMode.SaveFile"/>, or <see cref="PathPickerMode.OpenFolder"/>).</summary>
    public PathPickerMode Mode
    {
        get => (PathPickerMode)GetValue(ModeProperty);
        set => SetValue(ModeProperty, value);
    }

    /// <summary>Gets or sets the selected or typed filesystem path.</summary>
    public string Path
    {
        get => (string)GetValue(PathProperty);
        set => SetValue(PathProperty, value);
    }

    /// <summary>Gets or sets the placeholder text displayed when <see cref="Path"/> is empty.</summary>
    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>Gets or sets the file dialog filter string (used in file modes).</summary>
    public string Filter
    {
        get => (string)GetValue(FilterProperty);
        set => SetValue(FilterProperty, value);
    }

    /// <summary>Gets or sets an optional custom title for the native Windows dialog.</summary>
    public string? DialogTitle
    {
        get => (string?)GetValue(DialogTitleProperty);
        set => SetValue(DialogTitleProperty, value);
    }

    /// <summary>Gets or sets whether to validate that the entered file or folder exists on disk.</summary>
    public bool ValidateExistence
    {
        get => (bool)GetValue(ValidateExistenceProperty);
        set => SetValue(ValidateExistenceProperty, value);
    }

    /// <summary>Gets or sets whether a clear button is shown when <see cref="Path"/> is non-empty.</summary>
    public bool AllowClear
    {
        get => (bool)GetValue(AllowClearProperty);
        set => SetValue(AllowClearProperty, value);
    }

    /// <summary>Gets or sets whether direct text editing is disabled (path can still be chosen via Browse).</summary>
    public bool IsReadOnly
    {
        get => (bool)GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    /// <summary>Gets or sets the outer corner radius.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Gets whether the current <see cref="Path"/> passes validation.</summary>
    public bool IsPathValid
    {
        get => (bool)GetValue(IsPathValidProperty);
        private set => SetValue(IsPathValidPropertyKey, value);
    }

    /// <summary>Gets whether <see cref="ValidateExistence"/> is enabled and the non-empty path does not exist.</summary>
    public bool HasValidationError
    {
        get => (bool)GetValue(HasValidationErrorProperty);
        private set => SetValue(HasValidationErrorPropertyKey, value);
    }

    /// <summary>Gets whether the inline clear button should be displayed.</summary>
    public bool ShowClearButton
    {
        get => (bool)GetValue(ShowClearButtonProperty);
        private set => SetValue(ShowClearButtonPropertyKey, value);
    }

    /// <summary>Opens the native Windows file or folder dialog according to <see cref="Mode"/>.</summary>
    public void Browse()
    {
        if (!IsEnabled)
        {
            return;
        }

        string? initialDir = ResolveInitialDirectory(Path);

        switch (Mode)
        {
            case PathPickerMode.OpenFolder:
            {
                var dialog = new OpenFolderDialog
                {
                    Title = DialogTitle ?? "Select Folder",
                    Multiselect = false
                };
                if (!string.IsNullOrEmpty(initialDir))
                {
                    dialog.InitialDirectory = initialDir;
                }

                if (dialog.ShowDialog() == true)
                {
                    Path = dialog.FolderName;
                }

                break;
            }
            case PathPickerMode.SaveFile:
            {
                var dialog = new SaveFileDialog
                {
                    Title = DialogTitle ?? "Save File",
                    Filter = string.IsNullOrWhiteSpace(Filter) ? "All Files (*.*)|*.*" : Filter
                };
                if (!string.IsNullOrEmpty(initialDir))
                {
                    dialog.InitialDirectory = initialDir;
                }

                if (dialog.ShowDialog() == true)
                {
                    Path = dialog.FileName;
                }

                break;
            }
            default:
            {
                var dialog = new OpenFileDialog
                {
                    Title = DialogTitle ?? "Open File",
                    Filter = string.IsNullOrWhiteSpace(Filter) ? "All Files (*.*)|*.*" : Filter,
                    Multiselect = false
                };
                if (!string.IsNullOrEmpty(initialDir))
                {
                    dialog.InitialDirectory = initialDir;
                }

                if (dialog.ShowDialog() == true)
                {
                    Path = dialog.FileName;
                }

                break;
            }
        }
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_browseButton is not null)
        {
            _browseButton.Click -= OnBrowseClick;
        }

        if (_clearButton is not null)
        {
            _clearButton.Click -= OnClearClick;
        }

        base.OnApplyTemplate();

        _browseButton = GetTemplateChild(PartBrowseButton) as ButtonBase;
        _clearButton = GetTemplateChild(PartClearButton) as ButtonBase;

        if (_browseButton is not null)
        {
            _browseButton.Click += OnBrowseClick;
        }

        if (_clearButton is not null)
        {
            _clearButton.Click += OnClearClick;
        }

        UpdateValidationState();
    }

    private void OnBrowseClick(object sender, RoutedEventArgs e) => Browse();

    private void OnClearClick(object sender, RoutedEventArgs e) => Path = string.Empty;

    private static void OnPathPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PathPicker picker)
        {
            picker.UpdateValidationState();
            picker.RaiseEvent(new RoutedEventArgs(PathChangedEvent, picker));
        }
    }

    private static void OnValidationRelevantChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PathPicker picker)
        {
            picker.UpdateValidationState();
        }
    }

    private void UpdateValidationState()
    {
        string trimmed = (Path ?? string.Empty).Trim();
        bool hasPath = !string.IsNullOrEmpty(trimmed);
        ShowClearButton = AllowClear && hasPath;

        if (!ValidateExistence || !hasPath)
        {
            _validationDebounceTimer?.Stop();
            IsPathValid = true;
            HasValidationError = false;
            return;
        }

        // While the user is typing in a loaded control, defer filesystem checks so slow/network
        // paths do not block the UI thread on every keystroke.
        if (IsLoaded)
        {
            if (_validationDebounceTimer is null)
            {
                _validationDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
                _validationDebounceTimer.Tick += OnValidationDebounceTick;
            }
            else
            {
                _validationDebounceTimer.Stop();
            }

            _validationDebounceTimer.Start();
            return;
        }

        ValidateExistenceNow(trimmed);
    }

    private void OnValidationDebounceTick(object? sender, EventArgs e)
    {
        _validationDebounceTimer?.Stop();
        string trimmed = (Path ?? string.Empty).Trim();
        if (!ValidateExistence || string.IsNullOrEmpty(trimmed))
        {
            IsPathValid = true;
            HasValidationError = false;
            return;
        }

        ValidateExistenceNow(trimmed);
    }

    private void ValidateExistenceNow(string trimmed)
    {
        bool exists = Mode switch
        {
            PathPickerMode.OpenFolder => Directory.Exists(trimmed),
            PathPickerMode.SaveFile => Directory.Exists(System.IO.Path.GetDirectoryName(trimmed) ?? string.Empty),
            _ => File.Exists(trimmed)
        };

        IsPathValid = exists;
        HasValidationError = !exists;
    }

    private static string? ResolveInitialDirectory(string? currentPath)
    {
        if (string.IsNullOrWhiteSpace(currentPath))
        {
            return null;
        }

        try
        {
            if (Directory.Exists(currentPath))
            {
                return currentPath;
            }

            string? dir = System.IO.Path.GetDirectoryName(currentPath);
            return !string.IsNullOrEmpty(dir) && Directory.Exists(dir) ? dir : null;
        }
        catch
        {
            return null;
        }
    }
}
