using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using SharpCN.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// A modal dialog displayed inside the nearest <see cref="OverlayHost"/>.
/// Supports both declarative XAML (<see cref="IsOpen"/>) and imperative <see cref="ShowAsync(Dialog, DependencyObject?)"/> usage.
/// </summary>
public class Dialog : ContentControl
{
    private OverlayEntry? _activeEntry;
    private DialogSurface? _activeSurface;
    private bool _syncingIsOpen;

    /// <summary>Identifies the <see cref="Title"/> dependency property.</summary>
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(
            nameof(Title),
            typeof(string),
            typeof(Dialog),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Description"/> dependency property.</summary>
    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(
            nameof(Description),
            typeof(string),
            typeof(Dialog),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Footer"/> dependency property.</summary>
    public static readonly DependencyProperty FooterProperty =
        DependencyProperty.Register(
            nameof(Footer),
            typeof(object),
            typeof(Dialog),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="ShowCloseButton"/> dependency property.</summary>
    public static readonly DependencyProperty ShowCloseButtonProperty =
        DependencyProperty.Register(
            nameof(ShowCloseButton),
            typeof(bool),
            typeof(Dialog),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="CloseOnBackdropClick"/> dependency property.</summary>
    public static readonly DependencyProperty CloseOnBackdropClickProperty =
        DependencyProperty.Register(
            nameof(CloseOnBackdropClick),
            typeof(bool),
            typeof(Dialog),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="CloseOnEscape"/> dependency property.</summary>
    public static readonly DependencyProperty CloseOnEscapeProperty =
        DependencyProperty.Register(
            nameof(CloseOnEscape),
            typeof(bool),
            typeof(Dialog),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="IsOpen"/> dependency property.</summary>
    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(
            nameof(IsOpen),
            typeof(bool),
            typeof(Dialog),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOpenChanged));

    /// <summary>Identifies the <see cref="DialogWidth"/> dependency property.</summary>
    public static readonly DependencyProperty DialogWidthProperty =
        DependencyProperty.Register(
            nameof(DialogWidth),
            typeof(double),
            typeof(Dialog),
            new FrameworkPropertyMetadata(440.0));

    static Dialog()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Dialog),
            new FrameworkPropertyMetadata(typeof(Dialog)));
        FocusableProperty.OverrideMetadata(
            typeof(Dialog),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Initializes a new instance of the <see cref="Dialog"/> class.</summary>
    public Dialog()
    {
        Unloaded += OnUnloaded;
    }

    /// <summary>Occurs when the dialog is closed.</summary>
    public event EventHandler<object?>? Closed;

    /// <summary>Gets or sets the dialog header title.</summary>
    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Gets or sets the optional subtitle or description below the title.</summary>
    public string? Description
    {
        get => (string?)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>Gets or sets the footer content (typically action buttons).</summary>
    public object? Footer
    {
        get => GetValue(FooterProperty);
        set => SetValue(FooterProperty, value);
    }

    /// <summary>Gets or sets whether the top-right close (X) button is visible.</summary>
    public bool ShowCloseButton
    {
        get => (bool)GetValue(ShowCloseButtonProperty);
        set => SetValue(ShowCloseButtonProperty, value);
    }

    /// <summary>Gets or sets whether clicking the dimmed backdrop dismisses the dialog.</summary>
    public bool CloseOnBackdropClick
    {
        get => (bool)GetValue(CloseOnBackdropClickProperty);
        set => SetValue(CloseOnBackdropClickProperty, value);
    }

    /// <summary>Gets or sets whether pressing Escape dismisses the dialog.</summary>
    public bool CloseOnEscape
    {
        get => (bool)GetValue(CloseOnEscapeProperty);
        set => SetValue(CloseOnEscapeProperty, value);
    }

    /// <summary>Gets or sets whether the dialog is currently open in the nearest <see cref="OverlayHost"/>.</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>Gets or sets the preferred width of the dialog surface in DIPs (default 440).</summary>
    public double DialogWidth
    {
        get => (double)GetValue(DialogWidthProperty);
        set => SetValue(DialogWidthProperty, value);
    }

    /// <summary>Gets the result value passed to the most recent <see cref="Close(object?)"/> call.</summary>
    public object? DialogResult { get; private set; }

    /// <summary>Closes the dialog with an optional result value.</summary>
    public void Close(object? result = null)
    {
        DialogResult = result;
        if (_activeEntry is not null)
        {
            _activeEntry.Close(result);
        }
        else if (IsOpen)
        {
            SetIsOpenInternal(false);
        }
    }

    /// <summary>
    /// Opens this dialog in the nearest <see cref="OverlayHost"/> and awaits its result.
    /// </summary>
    public async Task<object?> ShowAsync(DependencyObject? owner = null)
    {
        if (_activeEntry is not null)
        {
            return await _activeEntry.ClosedTask;
        }

        OverlayHost? host = OverlayHost.GetFor(owner ?? this);
        if (host is null)
        {
            return null;
        }

        var surface = new DialogSurface(this);
        var entry = new OverlayEntry(surface)
        {
            CloseOnBackdropClick = CloseOnBackdropClick,
            CloseOnEscape = CloseOnEscape,
            AnimationStyle = OverlayAnimationStyle.FadeScale,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        _activeSurface = surface;
        _activeEntry = entry;
        SetIsOpenInternal(true);

        try
        {
            object? result = await host.ShowAsync(entry);
            DialogResult = result;
            return result;
        }
        finally
        {
            void Cleanup()
            {
                if (ReferenceEquals(_activeEntry, entry))
                {
                    _activeEntry = null;
                }

                if (ReferenceEquals(_activeSurface, surface))
                {
                    surface.Detach();
                    _activeSurface = null;
                }

                SetIsOpenInternal(false);
                Closed?.Invoke(this, DialogResult);
            }

            if (CheckAccess())
            {
                Cleanup();
            }
            else
            {
                Dispatcher.Invoke(Cleanup);
            }
        }
    }

    /// <summary>
    /// Displays a <see cref="Dialog"/> instance inside the nearest <see cref="OverlayHost"/>.
    /// </summary>
    public static Task<object?> ShowAsync(Dialog dialog, DependencyObject? owner = null)
    {
        ArgumentNullException.ThrowIfNull(dialog);
        return dialog.ShowAsync(owner);
    }

    /// <summary>
    /// Creates and displays a modal dialog with the specified title, content, and optional description/footer.
    /// </summary>
    public static Task<object?> ShowAsync(
        string title,
        object? content,
        string? description = null,
        object? footer = null,
        DependencyObject? owner = null)
    {
        var dialog = new Dialog
        {
            Title = title,
            Description = description,
            Content = content,
            Footer = footer
        };
        return dialog.ShowAsync(owner);
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Dialog dialog || dialog._syncingIsOpen)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            _ = dialog.ShowAsync();
        }
        else
        {
            dialog.Close();
        }
    }

    private void SetIsOpenInternal(bool value)
    {
        _syncingIsOpen = true;
        try
        {
            SetCurrentValue(IsOpenProperty, value);
        }
        finally
        {
            _syncingIsOpen = false;
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_activeEntry is not null)
        {
            _activeEntry.Close();
        }
    }
}

/// <summary>
/// Visual surface hosted inside <see cref="OverlayHost"/> for a <see cref="Dialog"/>.
/// </summary>
[TemplatePart(Name = PartCloseButton, Type = typeof(ButtonBase))]
public class DialogSurface : Control
{
    private const string PartCloseButton = "PART_CloseButton";

    private ButtonBase? _closeButton;

    /// <summary>Identifies the <see cref="OwnerDialog"/> dependency property.</summary>
    public static readonly DependencyProperty OwnerDialogProperty =
        DependencyProperty.Register(
            nameof(OwnerDialog),
            typeof(Dialog),
            typeof(DialogSurface),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="BodyContent"/> dependency property.</summary>
    public static readonly DependencyProperty BodyContentProperty =
        DependencyProperty.Register(
            nameof(BodyContent),
            typeof(object),
            typeof(DialogSurface),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="FooterContent"/> dependency property.</summary>
    public static readonly DependencyProperty FooterContentProperty =
        DependencyProperty.Register(
            nameof(FooterContent),
            typeof(object),
            typeof(DialogSurface),
            new FrameworkPropertyMetadata(null));

    static DialogSurface()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(DialogSurface),
            new FrameworkPropertyMetadata(typeof(DialogSurface)));
    }

    /// <summary>Initializes a new instance of the <see cref="DialogSurface"/> class.</summary>
    public DialogSurface()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DialogSurface"/> class bound to <paramref name="owner"/>.</summary>
    public DialogSurface(Dialog owner)
    {
        OwnerDialog = owner;
        BodyContent = owner.Content;
        FooterContent = owner.Footer;
        Width = owner.DialogWidth;
        MaxWidth = double.IsNaN(owner.MaxWidth) || double.IsPositiveInfinity(owner.MaxWidth) ? 640 : owner.MaxWidth;
    }

    /// <summary>Gets or sets the owning <see cref="Dialog"/>.</summary>
    public Dialog? OwnerDialog
    {
        get => (Dialog?)GetValue(OwnerDialogProperty);
        set => SetValue(OwnerDialogProperty, value);
    }

    /// <summary>Gets or sets the hosted dialog body content.</summary>
    public object? BodyContent
    {
        get => GetValue(BodyContentProperty);
        set => SetValue(BodyContentProperty, value);
    }

    /// <summary>Gets or sets the hosted dialog footer content.</summary>
    public object? FooterContent
    {
        get => GetValue(FooterContentProperty);
        set => SetValue(FooterContentProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_closeButton is not null)
        {
            _closeButton.Click -= OnCloseClick;
        }

        base.OnApplyTemplate();

        _closeButton = GetTemplateChild(PartCloseButton) as ButtonBase;
        if (_closeButton is not null)
        {
            _closeButton.Click += OnCloseClick;
        }
    }

    internal void Detach()
    {
        if (_closeButton is not null)
        {
            _closeButton.Click -= OnCloseClick;
        }

        BodyContent = null;
        FooterContent = null;
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        OwnerDialog?.Close(null);
    }
}
