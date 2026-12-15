using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using SharpCN.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// Edge from which a <see cref="Sheet"/> slides into view.
/// </summary>
public enum SheetSide
{
    /// <summary>Slides in from the top edge.</summary>
    Top,
    /// <summary>Slides in from the right edge (default).</summary>
    Right,
    /// <summary>Slides in from the bottom edge.</summary>
    Bottom,
    /// <summary>Slides in from the left edge.</summary>
    Left
}

/// <summary>
/// A slide-over panel anchored to one of the four edges of the nearest <see cref="OverlayHost"/>.
/// </summary>
public class Sheet : ContentControl
{
    private OverlayEntry? _activeEntry;
    private SheetSurface? _activeSurface;
    private bool _syncingIsOpen;

    /// <summary>Identifies the <see cref="Side"/> dependency property.</summary>
    public static readonly DependencyProperty SideProperty =
        DependencyProperty.Register(
            nameof(Side),
            typeof(SheetSide),
            typeof(Sheet),
            new FrameworkPropertyMetadata(SheetSide.Right));

    /// <summary>Identifies the <see cref="Title"/> dependency property.</summary>
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(
            nameof(Title),
            typeof(string),
            typeof(Sheet),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Description"/> dependency property.</summary>
    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(
            nameof(Description),
            typeof(string),
            typeof(Sheet),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Footer"/> dependency property.</summary>
    public static readonly DependencyProperty FooterProperty =
        DependencyProperty.Register(
            nameof(Footer),
            typeof(object),
            typeof(Sheet),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="ShowCloseButton"/> dependency property.</summary>
    public static readonly DependencyProperty ShowCloseButtonProperty =
        DependencyProperty.Register(
            nameof(ShowCloseButton),
            typeof(bool),
            typeof(Sheet),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="CloseOnBackdropClick"/> dependency property.</summary>
    public static readonly DependencyProperty CloseOnBackdropClickProperty =
        DependencyProperty.Register(
            nameof(CloseOnBackdropClick),
            typeof(bool),
            typeof(Sheet),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="CloseOnEscape"/> dependency property.</summary>
    public static readonly DependencyProperty CloseOnEscapeProperty =
        DependencyProperty.Register(
            nameof(CloseOnEscape),
            typeof(bool),
            typeof(Sheet),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="IsOpen"/> dependency property.</summary>
    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(
            nameof(IsOpen),
            typeof(bool),
            typeof(Sheet),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOpenChanged));

    /// <summary>Identifies the <see cref="SheetWidth"/> dependency property.</summary>
    public static readonly DependencyProperty SheetWidthProperty =
        DependencyProperty.Register(
            nameof(SheetWidth),
            typeof(double),
            typeof(Sheet),
            new FrameworkPropertyMetadata(380.0));

    /// <summary>Identifies the <see cref="SheetHeight"/> dependency property.</summary>
    public static readonly DependencyProperty SheetHeightProperty =
        DependencyProperty.Register(
            nameof(SheetHeight),
            typeof(double),
            typeof(Sheet),
            new FrameworkPropertyMetadata(300.0));

    static Sheet()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Sheet),
            new FrameworkPropertyMetadata(typeof(Sheet)));
        FocusableProperty.OverrideMetadata(
            typeof(Sheet),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Initializes a new instance of the <see cref="Sheet"/> class.</summary>
    public Sheet()
    {
        Unloaded += OnUnloaded;
    }

    /// <summary>Occurs when the sheet closes.</summary>
    public event EventHandler<object?>? Closed;

    /// <summary>Gets or sets the edge from which the sheet slides in.</summary>
    public SheetSide Side
    {
        get => (SheetSide)GetValue(SideProperty);
        set => SetValue(SideProperty, value);
    }

    /// <summary>Gets or sets the sheet header title.</summary>
    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Gets or sets the optional description under the title.</summary>
    public string? Description
    {
        get => (string?)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>Gets or sets the footer content.</summary>
    public object? Footer
    {
        get => GetValue(FooterProperty);
        set => SetValue(FooterProperty, value);
    }

    /// <summary>Gets or sets whether the close (X) button is visible.</summary>
    public bool ShowCloseButton
    {
        get => (bool)GetValue(ShowCloseButtonProperty);
        set => SetValue(ShowCloseButtonProperty, value);
    }

    /// <summary>Gets or sets whether clicking the backdrop closes the sheet.</summary>
    public bool CloseOnBackdropClick
    {
        get => (bool)GetValue(CloseOnBackdropClickProperty);
        set => SetValue(CloseOnBackdropClickProperty, value);
    }

    /// <summary>Gets or sets whether pressing Escape closes the sheet.</summary>
    public bool CloseOnEscape
    {
        get => (bool)GetValue(CloseOnEscapeProperty);
        set => SetValue(CloseOnEscapeProperty, value);
    }

    /// <summary>Gets or sets whether the sheet is currently open.</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>Gets or sets the sheet width when <see cref="Side"/> is Left or Right (default 380).</summary>
    public double SheetWidth
    {
        get => (double)GetValue(SheetWidthProperty);
        set => SetValue(SheetWidthProperty, value);
    }

    /// <summary>Gets or sets the sheet height when <see cref="Side"/> is Top or Bottom (default 300).</summary>
    public double SheetHeight
    {
        get => (double)GetValue(SheetHeightProperty);
        set => SetValue(SheetHeightProperty, value);
    }

    /// <summary>Closes the sheet with an optional result.</summary>
    public void Close(object? result = null)
    {
        if (_activeEntry is not null)
        {
            _activeEntry.Close(result);
        }
        else if (IsOpen)
        {
            SetIsOpenInternal(false);
        }
    }

    /// <summary>Maps a <see cref="SheetSide"/> to its corresponding <see cref="OverlayAnimationStyle"/>.</summary>
    public static OverlayAnimationStyle ResolveAnimation(SheetSide side) => side switch
    {
        SheetSide.Top => OverlayAnimationStyle.SlideTop,
        SheetSide.Bottom => OverlayAnimationStyle.SlideBottom,
        SheetSide.Left => OverlayAnimationStyle.SlideLeft,
        _ => OverlayAnimationStyle.SlideRight
    };

    /// <summary>Opens this sheet in the nearest <see cref="OverlayHost"/> and awaits its closure.</summary>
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

        var surface = new SheetSurface(this);
        var entry = new OverlayEntry(surface)
        {
            CloseOnBackdropClick = CloseOnBackdropClick,
            CloseOnEscape = CloseOnEscape,
            AnimationStyle = ResolveAnimation(Side),
            HorizontalAlignment = Side switch
            {
                SheetSide.Left => HorizontalAlignment.Left,
                SheetSide.Right => HorizontalAlignment.Right,
                _ => HorizontalAlignment.Stretch
            },
            VerticalAlignment = Side switch
            {
                SheetSide.Top => VerticalAlignment.Top,
                SheetSide.Bottom => VerticalAlignment.Bottom,
                _ => VerticalAlignment.Stretch
            }
        };

        _activeSurface = surface;
        _activeEntry = entry;
        SetIsOpenInternal(true);

        object? result = null;
        try
        {
            result = await host.ShowAsync(entry);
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
                Closed?.Invoke(this, result);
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

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Sheet sheet || sheet._syncingIsOpen)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            _ = sheet.ShowAsync();
        }
        else
        {
            sheet.Close();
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
        _activeEntry?.Close();
    }
}

/// <summary>
/// Visual surface hosted inside <see cref="OverlayHost"/> for a <see cref="Sheet"/>.
/// </summary>
[TemplatePart(Name = PartCloseButton, Type = typeof(ButtonBase))]
public class SheetSurface : Control
{
    private const string PartCloseButton = "PART_CloseButton";
    private ButtonBase? _closeButton;

    /// <summary>Identifies the <see cref="OwnerSheet"/> dependency property.</summary>
    public static readonly DependencyProperty OwnerSheetProperty =
        DependencyProperty.Register(nameof(OwnerSheet), typeof(Sheet), typeof(SheetSurface), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="BodyContent"/> dependency property.</summary>
    public static readonly DependencyProperty BodyContentProperty =
        DependencyProperty.Register(nameof(BodyContent), typeof(object), typeof(SheetSurface), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="FooterContent"/> dependency property.</summary>
    public static readonly DependencyProperty FooterContentProperty =
        DependencyProperty.Register(nameof(FooterContent), typeof(object), typeof(SheetSurface), new FrameworkPropertyMetadata(null));

    static SheetSurface()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(SheetSurface), new FrameworkPropertyMetadata(typeof(SheetSurface)));
    }

    /// <summary>Initializes a new instance of the <see cref="SheetSurface"/> class.</summary>
    public SheetSurface()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SheetSurface"/> class bound to <paramref name="owner"/>.</summary>
    public SheetSurface(Sheet owner)
    {
        OwnerSheet = owner;
        BodyContent = owner.Content;
        FooterContent = owner.Footer;

        if (owner.Side is SheetSide.Left or SheetSide.Right)
        {
            Width = owner.SheetWidth;
            BorderThickness = owner.Side == SheetSide.Right ? new Thickness(1, 0, 0, 0) : new Thickness(0, 0, 1, 0);
        }
        else
        {
            Height = owner.SheetHeight;
            BorderThickness = owner.Side == SheetSide.Bottom ? new Thickness(0, 1, 0, 0) : new Thickness(0, 0, 0, 1);
        }
    }

    /// <summary>Gets or sets the owning <see cref="Sheet"/>.</summary>
    public Sheet? OwnerSheet
    {
        get => (Sheet?)GetValue(OwnerSheetProperty);
        set => SetValue(OwnerSheetProperty, value);
    }

    /// <summary>Gets or sets the hosted sheet body content.</summary>
    public object? BodyContent
    {
        get => GetValue(BodyContentProperty);
        set => SetValue(BodyContentProperty, value);
    }

    /// <summary>Gets or sets the hosted sheet footer content.</summary>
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
        OwnerSheet?.Close(null);
    }
}
