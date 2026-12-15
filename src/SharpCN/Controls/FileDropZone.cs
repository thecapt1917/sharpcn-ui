using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace SharpCN.Controls;

/// <summary>
/// A desktop drag-and-drop file upload zone with a native Windows file browser trigger,
/// extension filtering, max-file limits, and an interactive selected-files list.
/// </summary>
[TemplatePart(Name = PartDropArea, Type = typeof(UIElement))]
public class FileDropZone : Control
{
    private const string PartDropArea = "PART_DropArea";
    private UIElement? _dropArea;

    /// <summary>Identifies the <see cref="AllowMultiple"/> dependency property.</summary>
    public static readonly DependencyProperty AllowMultipleProperty =
        DependencyProperty.Register(
            nameof(AllowMultiple),
            typeof(bool),
            typeof(FileDropZone),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="AcceptExtensions"/> dependency property.</summary>
    public static readonly DependencyProperty AcceptExtensionsProperty =
        DependencyProperty.Register(
            nameof(AcceptExtensions),
            typeof(string),
            typeof(FileDropZone),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="MaxFileCount"/> dependency property.</summary>
    public static readonly DependencyProperty MaxFileCountProperty =
        DependencyProperty.Register(
            nameof(MaxFileCount),
            typeof(int),
            typeof(FileDropZone),
            new FrameworkPropertyMetadata(0));

    /// <summary>Identifies the <see cref="Title"/> dependency property.</summary>
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(
            nameof(Title),
            typeof(string),
            typeof(FileDropZone),
            new FrameworkPropertyMetadata("Drop files here or click to browse"));

    /// <summary>Identifies the <see cref="Description"/> dependency property.</summary>
    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(
            nameof(Description),
            typeof(string),
            typeof(FileDropZone),
            new FrameworkPropertyMetadata("Supports drag-and-drop from Windows Explorer"));

    /// <summary>Identifies the <see cref="ShowFileList"/> dependency property.</summary>
    public static readonly DependencyProperty ShowFileListProperty =
        DependencyProperty.Register(
            nameof(ShowFileList),
            typeof(bool),
            typeof(FileDropZone),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(FileDropZone),
            new FrameworkPropertyMetadata(new CornerRadius(10)));

    private static readonly DependencyPropertyKey IsDragOverPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(IsDragOver),
            typeof(bool),
            typeof(FileDropZone),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="IsDragOver"/> dependency property.</summary>
    public static readonly DependencyProperty IsDragOverProperty = IsDragOverPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey HasFilesPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(HasFiles),
            typeof(bool),
            typeof(FileDropZone),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="HasFiles"/> dependency property.</summary>
    public static readonly DependencyProperty HasFilesProperty = HasFilesPropertyKey.DependencyProperty;

    /// <summary>Identifies the <see cref="FilesChanged"/> routed event.</summary>
    public static readonly RoutedEvent FilesChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(FilesChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(FileDropZone));

    /// <summary>Command used by file list items to remove a specific file path.</summary>
    public static readonly RoutedCommand RemoveFileCommand = new(nameof(RemoveFileCommand), typeof(FileDropZone));

    static FileDropZone()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(FileDropZone),
            new FrameworkPropertyMetadata(typeof(FileDropZone)));
        CommandManager.RegisterClassCommandBinding(
            typeof(FileDropZone),
            new CommandBinding(RemoveFileCommand, OnRemoveFileCommandExecuted));
    }

    /// <summary>Initializes a new instance of the <see cref="FileDropZone"/> class.</summary>
    public FileDropZone()
    {
        AllowDrop = true;
        Files = new ObservableCollection<string>();
        Files.CollectionChanged += OnFilesCollectionChanged;
    }

    /// <summary>Gets the observable collection of selected file paths.</summary>
    public ObservableCollection<string> Files { get; }

    /// <summary>Gets or sets whether multiple files can be selected.</summary>
    public bool AllowMultiple
    {
        get => (bool)GetValue(AllowMultipleProperty);
        set => SetValue(AllowMultipleProperty, value);
    }

    /// <summary>
    /// Gets or sets a comma- or semicolon-separated list of allowed extensions (for example <c>".png,.jpg,.pdf"</c>).
    /// Leave empty or <see langword="null"/> to accept any file type.
    /// </summary>
    public string? AcceptExtensions
    {
        get => (string?)GetValue(AcceptExtensionsProperty);
        set => SetValue(AcceptExtensionsProperty, value);
    }

    /// <summary>Gets or sets the maximum number of files permitted (<c>0</c> means unlimited).</summary>
    public int MaxFileCount
    {
        get => (int)GetValue(MaxFileCountProperty);
        set => SetValue(MaxFileCountProperty, value);
    }

    /// <summary>Gets or sets the primary prompt heading inside the drop zone.</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Gets or sets the secondary helper text below <see cref="Title"/>.</summary>
    public string? Description
    {
        get => (string?)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>Gets or sets whether the selected file list is rendered below the drop zone.</summary>
    public bool ShowFileList
    {
        get => (bool)GetValue(ShowFileListProperty);
        set => SetValue(ShowFileListProperty, value);
    }

    /// <summary>Gets or sets the corner radius of the drop zone border.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Gets whether a file drag operation is currently hovering over the drop zone.</summary>
    public bool IsDragOver
    {
        get => (bool)GetValue(IsDragOverProperty);
        private set => SetValue(IsDragOverPropertyKey, value);
    }

    /// <summary>Gets whether at least one file is currently present in <see cref="Files"/>.</summary>
    public bool HasFiles
    {
        get => (bool)GetValue(HasFilesProperty);
        private set => SetValue(HasFilesPropertyKey, value);
    }

    /// <summary>Occurs when files are added or removed.</summary>
    public event RoutedEventHandler FilesChanged
    {
        add => AddHandler(FilesChangedEvent, value);
        remove => RemoveHandler(FilesChangedEvent, value);
    }

    /// <summary>
    /// Filters candidate file paths according to <paramref name="acceptExtensions"/>, duplicates, and <paramref name="maxFileCount"/>.
    /// </summary>
    public static IReadOnlyList<string> FilterAcceptedFiles(
        IEnumerable<string> candidates,
        string? acceptExtensions,
        bool allowMultiple,
        int maxFileCount,
        IEnumerable<string>? existing = null)
    {
        var existingSet = new HashSet<string>(existing ?? [], StringComparer.OrdinalIgnoreCase);
        HashSet<string>? allowedExts = ParseExtensions(acceptExtensions);
        var accepted = new List<string>();

        int remaining = maxFileCount > 0
            ? Math.Max(0, maxFileCount - (allowMultiple ? existingSet.Count : 0))
            : int.MaxValue;

        if (!allowMultiple)
        {
            remaining = Math.Min(remaining, 1);
        }

        foreach (string raw in candidates)
        {
            if (accepted.Count >= remaining)
            {
                break;
            }

            if (string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }

            if (allowMultiple && existingSet.Contains(raw))
            {
                continue;
            }

            if (allowedExts is not null)
            {
                string ext = Path.GetExtension(raw);
                if (string.IsNullOrEmpty(ext) || !allowedExts.Contains(ext))
                {
                    continue;
                }
            }

            existingSet.Add(raw);
            accepted.Add(raw);
        }

        return accepted;
    }

    /// <summary>Builds a Win32 <see cref="FileDialog.Filter"/> string from <paramref name="acceptExtensions"/>.</summary>
    public static string BuildDialogFilter(string? acceptExtensions)
    {
        HashSet<string>? exts = ParseExtensions(acceptExtensions);
        if (exts is null || exts.Count == 0)
        {
            return "All Files (*.*)|*.*";
        }

        string patterns = string.Join(";", exts.Select(static e => $"*{e}"));
        return $"Supported Files ({patterns})|{patterns}|All Files (*.*)|*.*";
    }

    /// <summary>Adds the provided paths after applying extension, duplicate, and count rules.</summary>
    public int AddFiles(IEnumerable<string> paths)
    {
        IReadOnlyList<string> accepted = FilterAcceptedFiles(
            paths,
            AcceptExtensions,
            AllowMultiple,
            MaxFileCount,
            AllowMultiple ? Files : null);

        if (accepted.Count == 0)
        {
            return 0;
        }

        if (!AllowMultiple)
        {
            Files.Clear();
        }

        foreach (string path in accepted)
        {
            Files.Add(path);
        }

        return accepted.Count;
    }

    /// <summary>Opens the native Windows file picker dialog to select files.</summary>
    public void BrowseFiles()
    {
        var dialog = new OpenFileDialog
        {
            Multiselect = AllowMultiple,
            Filter = BuildDialogFilter(AcceptExtensions),
            Title = Title
        };

        if (dialog.ShowDialog() == true && dialog.FileNames.Length > 0)
        {
            AddFiles(dialog.FileNames);
        }
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_dropArea is not null)
        {
            _dropArea.MouseLeftButtonUp -= OnDropAreaClick;
        }

        base.OnApplyTemplate();

        _dropArea = GetTemplateChild(PartDropArea) as UIElement;
        if (_dropArea is not null)
        {
            _dropArea.MouseLeftButtonUp += OnDropAreaClick;
        }
    }

    /// <inheritdoc />
    protected override void OnPreviewDragEnter(DragEventArgs e)
    {
        base.OnPreviewDragEnter(e);
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            IsDragOver = true;
            e.Effects = DragDropEffects.Copy;
            e.Handled = true;
        }
    }

    /// <inheritdoc />
    protected override void OnPreviewDragOver(DragEventArgs e)
    {
        base.OnPreviewDragOver(e);
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            IsDragOver = true;
            e.Effects = DragDropEffects.Copy;
            e.Handled = true;
        }
    }

    /// <inheritdoc />
    protected override void OnPreviewDragLeave(DragEventArgs e)
    {
        base.OnPreviewDragLeave(e);
        IsDragOver = false;
    }

    /// <inheritdoc />
    protected override void OnDrop(DragEventArgs e)
    {
        base.OnDrop(e);
        IsDragOver = false;
        if (e.Data.GetData(DataFormats.FileDrop) is string[] dropped && dropped.Length > 0)
        {
            AddFiles(dropped);
            e.Handled = true;
        }
    }

    private void OnDropAreaClick(object sender, MouseButtonEventArgs e)
    {
        if (IsEnabled)
        {
            BrowseFiles();
        }
    }

    private void OnFilesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        HasFiles = Files.Count > 0;
        RaiseEvent(new RoutedEventArgs(FilesChangedEvent, this));
    }

    private static void OnRemoveFileCommandExecuted(object sender, ExecutedRoutedEventArgs e)
    {
        if (sender is FileDropZone zone && e.Parameter is string path)
        {
            zone.Files.Remove(path);
        }
    }

    private static HashSet<string>? ParseExtensions(string? acceptExtensions)
    {
        if (string.IsNullOrWhiteSpace(acceptExtensions))
        {
            return null;
        }

        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string token in acceptExtensions.Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string normalized = token.StartsWith('.') ? token : "." + token;
            set.Add(normalized);
        }

        return set.Count > 0 ? set : null;
    }
}
