using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using SharpCN.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// Edge direction from which a <see cref="Drawer"/> opens.
/// </summary>
public enum DrawerDirection
{
    /// <summary>Opens from the bottom edge (default).</summary>
    Bottom,
    /// <summary>Opens from the top edge.</summary>
    Top,
    /// <summary>Opens from the left edge.</summary>
    Left,
    /// <summary>Opens from the right edge.</summary>
    Right
}

/// <summary>
/// A slide-in drawer panel with a visual grip handle and drag-to-dismiss gesture support.
/// </summary>
public class Drawer : ContentControl
{
    private OverlayEntry? _activeEntry;
    private DrawerSurface? _activeSurface;
    private bool _syncingIsOpen;

    /// <summary>Identifies the <see cref="Direction"/> dependency property.</summary>
    public static readonly DependencyProperty DirectionProperty =
        DependencyProperty.Register(
            nameof(Direction),
            typeof(DrawerDirection),
            typeof(Drawer),
            new FrameworkPropertyMetadata(DrawerDirection.Bottom));

    /// <summary>Identifies the <see cref="Title"/> dependency property.</summary>
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(
            nameof(Title),
            typeof(string),
            typeof(Drawer),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Description"/> dependency property.</summary>
    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(
            nameof(Description),
            typeof(string),
            typeof(Drawer),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Footer"/> dependency property.</summary>
    public static readonly DependencyProperty FooterProperty =
        DependencyProperty.Register(
            nameof(Footer),
            typeof(object),
            typeof(Drawer),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="ShowHandle"/> dependency property.</summary>
    public static readonly DependencyProperty ShowHandleProperty =
        DependencyProperty.Register(
            nameof(ShowHandle),
            typeof(bool),
            typeof(Drawer),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="DismissThreshold"/> dependency property.</summary>
    public static readonly DependencyProperty DismissThresholdProperty =
        DependencyProperty.Register(
            nameof(DismissThreshold),
            typeof(double),
            typeof(Drawer),
            new FrameworkPropertyMetadata(80.0));

    /// <summary>Identifies the <see cref="CloseOnBackdropClick"/> dependency property.</summary>
    public static readonly DependencyProperty CloseOnBackdropClickProperty =
        DependencyProperty.Register(
            nameof(CloseOnBackdropClick),
            typeof(bool),
            typeof(Drawer),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="CloseOnEscape"/> dependency property.</summary>
    public static readonly DependencyProperty CloseOnEscapeProperty =
        DependencyProperty.Register(
            nameof(CloseOnEscape),
            typeof(bool),
            typeof(Drawer),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="IsOpen"/> dependency property.</summary>
    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(
            nameof(IsOpen),
            typeof(bool),
            typeof(Drawer),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOpenChanged));

    static Drawer()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Drawer),
            new FrameworkPropertyMetadata(typeof(Drawer)));
        FocusableProperty.OverrideMetadata(
            typeof(Drawer),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Initializes a new instance of the <see cref="Drawer"/> class.</summary>
    public Drawer()
    {
        Unloaded += OnUnloaded;
    }

    /// <summary>Occurs when the drawer closes.</summary>
    public event EventHandler<object?>? Closed;

    /// <summary>Gets or sets the edge direction of the drawer (default Bottom).</summary>
    public DrawerDirection Direction
    {
        get => (DrawerDirection)GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }

    /// <summary>Gets or sets the drawer title.</summary>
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

    /// <summary>Gets or sets the drawer footer content.</summary>
    public object? Footer
    {
        get => GetValue(FooterProperty);
        set => SetValue(FooterProperty, value);
    }

    /// <summary>Gets or sets whether the drag handle grip is visible.</summary>
    public bool ShowHandle
    {
        get => (bool)GetValue(ShowHandleProperty);
        set => SetValue(ShowHandleProperty, value);
    }

    /// <summary>Gets or sets the drag distance in DIPs required to dismiss the drawer (default 80).</summary>
    public double DismissThreshold
    {
        get => (double)GetValue(DismissThresholdProperty);
        set => SetValue(DismissThresholdProperty, value);
    }

    /// <summary>Gets or sets whether clicking the backdrop closes the drawer.</summary>
    public bool CloseOnBackdropClick
    {
        get => (bool)GetValue(CloseOnBackdropClickProperty);
        set => SetValue(CloseOnBackdropClickProperty, value);
    }

    /// <summary>Gets or sets whether pressing Escape closes the drawer.</summary>
    public bool CloseOnEscape
    {
        get => (bool)GetValue(CloseOnEscapeProperty);
        set => SetValue(CloseOnEscapeProperty, value);
    }

    /// <summary>Gets or sets whether the drawer is currently open.</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>Closes the drawer with an optional result.</summary>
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

    /// <summary>Computes whether a drag vector exceeds <see cref="DismissThreshold"/> in the dismiss direction.</summary>
    public static bool ShouldDismissOnDrag(DrawerDirection direction, Vector delta, double threshold) => direction switch
    {
        DrawerDirection.Bottom => delta.Y >= threshold,
        DrawerDirection.Top => -delta.Y >= threshold,
        DrawerDirection.Right => delta.X >= threshold,
        DrawerDirection.Left => -delta.X >= threshold,
        _ => false
    };

    /// <summary>Opens this drawer inside the nearest <see cref="OverlayHost"/> and awaits closure.</summary>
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

        var surface = new DrawerSurface(this);
        var entry = new OverlayEntry(surface)
        {
            CloseOnBackdropClick = CloseOnBackdropClick,
            CloseOnEscape = CloseOnEscape,
            AnimationStyle = Direction switch
            {
                DrawerDirection.Top => OverlayAnimationStyle.SlideTop,
                DrawerDirection.Left => OverlayAnimationStyle.SlideLeft,
                DrawerDirection.Right => OverlayAnimationStyle.SlideRight,
                _ => OverlayAnimationStyle.SlideBottom
            },
            HorizontalAlignment = Direction switch
            {
                DrawerDirection.Left => HorizontalAlignment.Left,
                DrawerDirection.Right => HorizontalAlignment.Right,
                _ => HorizontalAlignment.Stretch
            },
            VerticalAlignment = Direction switch
            {
                DrawerDirection.Top => VerticalAlignment.Top,
                DrawerDirection.Bottom => VerticalAlignment.Bottom,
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
        if (d is not Drawer drawer || drawer._syncingIsOpen)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            _ = drawer.ShowAsync();
        }
        else
        {
            drawer.Close();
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
/// Visual surface hosted inside <see cref="OverlayHost"/> for a <see cref="Drawer"/> with drag-to-dismiss handle interaction.
/// </summary>
[TemplatePart(Name = PartHandle, Type = typeof(UIElement))]
public class DrawerSurface : Control
{
    private const string PartHandle = "PART_Handle";

    private UIElement? _handle;
    private TranslateTransform? _dragTransform;
    private Window? _dragReferenceWindow;
    private Point _dragStart;
    private bool _isDragging;

    /// <summary>Identifies the <see cref="OwnerDrawer"/> dependency property.</summary>
    public static readonly DependencyProperty OwnerDrawerProperty =
        DependencyProperty.Register(nameof(OwnerDrawer), typeof(Drawer), typeof(DrawerSurface), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="BodyContent"/> dependency property.</summary>
    public static readonly DependencyProperty BodyContentProperty =
        DependencyProperty.Register(nameof(BodyContent), typeof(object), typeof(DrawerSurface), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="FooterContent"/> dependency property.</summary>
    public static readonly DependencyProperty FooterContentProperty =
        DependencyProperty.Register(nameof(FooterContent), typeof(object), typeof(DrawerSurface), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="ResolvedCornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty ResolvedCornerRadiusProperty =
        DependencyProperty.Register(nameof(ResolvedCornerRadius), typeof(CornerRadius), typeof(DrawerSurface), new FrameworkPropertyMetadata(new CornerRadius(14, 14, 0, 0)));

    static DrawerSurface()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DrawerSurface), new FrameworkPropertyMetadata(typeof(DrawerSurface)));
    }

    /// <summary>Initializes a new instance of the <see cref="DrawerSurface"/> class.</summary>
    public DrawerSurface()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DrawerSurface"/> class bound to <paramref name="owner"/>.</summary>
    public DrawerSurface(Drawer owner)
    {
        OwnerDrawer = owner;
        BodyContent = owner.Content;
        FooterContent = owner.Footer;
        _dragTransform = new TranslateTransform();
        RenderTransform = _dragTransform;

        switch (owner.Direction)
        {
            case DrawerDirection.Top:
                ResolvedCornerRadius = new CornerRadius(0, 0, 14, 14);
                BorderThickness = new Thickness(0, 0, 0, 1);
                MaxHeight = 460;
                break;
            case DrawerDirection.Left:
                ResolvedCornerRadius = new CornerRadius(0, 14, 14, 0);
                BorderThickness = new Thickness(0, 0, 1, 0);
                Width = 360;
                break;
            case DrawerDirection.Right:
                ResolvedCornerRadius = new CornerRadius(14, 0, 0, 14);
                BorderThickness = new Thickness(1, 0, 0, 0);
                Width = 360;
                break;
            default:
                ResolvedCornerRadius = new CornerRadius(14, 14, 0, 0);
                BorderThickness = new Thickness(0, 1, 0, 0);
                MaxHeight = 460;
                break;
        }
    }

    /// <summary>Gets or sets the owning <see cref="Drawer"/>.</summary>
    public Drawer? OwnerDrawer
    {
        get => (Drawer?)GetValue(OwnerDrawerProperty);
        set => SetValue(OwnerDrawerProperty, value);
    }

    /// <summary>Gets or sets the hosted drawer body content.</summary>
    public object? BodyContent
    {
        get => GetValue(BodyContentProperty);
        set => SetValue(BodyContentProperty, value);
    }

    /// <summary>Gets or sets the hosted drawer footer content.</summary>
    public object? FooterContent
    {
        get => GetValue(FooterContentProperty);
        set => SetValue(FooterContentProperty, value);
    }

    /// <summary>Gets or sets the resolved corner radius based on <see cref="Drawer.Direction"/>.</summary>
    public CornerRadius ResolvedCornerRadius
    {
        get => (CornerRadius)GetValue(ResolvedCornerRadiusProperty);
        set => SetValue(ResolvedCornerRadiusProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        UnsubscribeHandle();
        base.OnApplyTemplate();

        _handle = GetTemplateChild(PartHandle) as UIElement;
        if (_handle is not null)
        {
            _handle.MouseLeftButtonDown += OnHandleMouseDown;
            _handle.MouseMove += OnHandleMouseMove;
            _handle.MouseLeftButtonUp += OnHandleMouseUp;
            _handle.LostMouseCapture += OnHandleLostCapture;
        }
    }

    internal void Detach()
    {
        UnsubscribeHandle();
        _dragReferenceWindow = null;
        BodyContent = null;
        FooterContent = null;
    }

    private void UnsubscribeHandle()
    {
        if (_handle is not null)
        {
            _handle.MouseLeftButtonDown -= OnHandleMouseDown;
            _handle.MouseMove -= OnHandleMouseMove;
            _handle.MouseLeftButtonUp -= OnHandleMouseUp;
            _handle.LostMouseCapture -= OnHandleLostCapture;
        }
    }

    private void OnHandleMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_handle is null)
        {
            return;
        }

        _dragReferenceWindow = Window.GetWindow(this);
        _isDragging = true;
        _dragStart = e.GetPosition(_dragReferenceWindow);
        _handle.CaptureMouse();
        e.Handled = true;
    }

    private void OnHandleMouseMove(object sender, MouseEventArgs e)
    {
        if (!_isDragging || OwnerDrawer is null || _dragTransform is null)
        {
            return;
        }

        Point current = e.GetPosition(_dragReferenceWindow);
        Vector delta = current - _dragStart;

        switch (OwnerDrawer.Direction)
        {
            case DrawerDirection.Bottom:
                _dragTransform.Y = Math.Max(0, delta.Y);
                break;
            case DrawerDirection.Top:
                _dragTransform.Y = Math.Min(0, delta.Y);
                break;
            case DrawerDirection.Right:
                _dragTransform.X = Math.Max(0, delta.X);
                break;
            case DrawerDirection.Left:
                _dragTransform.X = Math.Min(0, delta.X);
                break;
        }
    }

    private void OnHandleMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDragging)
        {
            return;
        }

        _isDragging = false;
        _dragReferenceWindow = null;
        _handle?.ReleaseMouseCapture();

        if (OwnerDrawer is not null && _dragTransform is not null)
        {
            var delta = new Vector(_dragTransform.X, _dragTransform.Y);
            if (Drawer.ShouldDismissOnDrag(OwnerDrawer.Direction, delta, OwnerDrawer.DismissThreshold))
            {
                OwnerDrawer.Close(null);
                return;
            }

            SnapBack();
        }
    }

    private void OnHandleLostCapture(object sender, MouseEventArgs e)
    {
        if (_isDragging)
        {
            _isDragging = false;
            _dragReferenceWindow = null;
            SnapBack();
        }
    }

    private void SnapBack()
    {
        if (_dragTransform is null)
        {
            return;
        }

        if (MotionHelper.IsReducedMotionEnabled)
        {
            _dragTransform.X = 0;
            _dragTransform.Y = 0;
            return;
        }

        Duration duration = MotionHelper.EffectiveDuration(MotionHelper.DurationFast);
        _dragTransform.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, duration) { EasingFunction = MotionHelper.EaseOut });
        _dragTransform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, duration) { EasingFunction = MotionHelper.EaseOut });
    }
}
