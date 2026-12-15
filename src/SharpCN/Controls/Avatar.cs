using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SharpCN.Controls;

/// <summary>
/// Shape variants for <see cref="Avatar"/>.
/// </summary>
public enum AvatarShape
{
    /// <summary>Circular avatar.</summary>
    Circle,
    /// <summary>Rounded-square avatar.</summary>
    Rounded
}

/// <summary>
/// Size presets for <see cref="Avatar"/>.
/// </summary>
public enum AvatarSize
{
    /// <summary>Extra-small (24px).</summary>
    Xs,
    /// <summary>Small (32px).</summary>
    Sm,
    /// <summary>Default (40px).</summary>
    Default,
    /// <summary>Large (48px).</summary>
    Lg,
    /// <summary>Extra-large (64px).</summary>
    Xl
}

/// <summary>
/// Displays a user profile image with automatic fallback initials or content when no image is available or loading fails.
/// </summary>
[TemplatePart(Name = PartImage, Type = typeof(Image))]
public class Avatar : Control
{
    private const string PartImage = "PART_Image";

    private Image? _image;

    private static readonly DependencyPropertyKey IsImageLoadedPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(IsImageLoaded),
            typeof(bool),
            typeof(Avatar),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="IsImageLoaded"/> read-only dependency property.</summary>
    public static readonly DependencyProperty IsImageLoadedProperty = IsImageLoadedPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey DiameterPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(Diameter),
            typeof(double),
            typeof(Avatar),
            new FrameworkPropertyMetadata(40.0));

    /// <summary>Identifies the <see cref="Diameter"/> read-only dependency property.</summary>
    public static readonly DependencyProperty DiameterProperty = DiameterPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey ResolvedCornerRadiusPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(ResolvedCornerRadius),
            typeof(CornerRadius),
            typeof(Avatar),
            new FrameworkPropertyMetadata(new CornerRadius(20)));

    /// <summary>Identifies the <see cref="ResolvedCornerRadius"/> read-only dependency property.</summary>
    public static readonly DependencyProperty ResolvedCornerRadiusProperty = ResolvedCornerRadiusPropertyKey.DependencyProperty;

    /// <summary>Identifies the <see cref="Source"/> dependency property.</summary>
    public static readonly DependencyProperty SourceProperty =
        DependencyProperty.Register(
            nameof(Source),
            typeof(ImageSource),
            typeof(Avatar),
            new FrameworkPropertyMetadata(null, OnSourceChanged));

    /// <summary>Identifies the <see cref="Fallback"/> dependency property.</summary>
    public static readonly DependencyProperty FallbackProperty =
        DependencyProperty.Register(
            nameof(Fallback),
            typeof(object),
            typeof(Avatar),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Shape"/> dependency property.</summary>
    public static readonly DependencyProperty ShapeProperty =
        DependencyProperty.Register(
            nameof(Shape),
            typeof(AvatarShape),
            typeof(Avatar),
            new FrameworkPropertyMetadata(AvatarShape.Circle, OnLayoutPropertyChanged));

    /// <summary>Identifies the <see cref="Size"/> dependency property.</summary>
    public static readonly DependencyProperty SizeProperty =
        DependencyProperty.Register(
            nameof(Size),
            typeof(AvatarSize),
            typeof(Avatar),
            new FrameworkPropertyMetadata(AvatarSize.Default, OnLayoutPropertyChanged));

    static Avatar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Avatar),
            new FrameworkPropertyMetadata(typeof(Avatar)));
        FocusableProperty.OverrideMetadata(
            typeof(Avatar),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Initializes a new instance of the <see cref="Avatar"/> class.</summary>
    public Avatar()
    {
        UpdateMetrics();
    }

    /// <summary>Gets whether the image <see cref="Source"/> is present and loaded without failure.</summary>
    public bool IsImageLoaded => (bool)GetValue(IsImageLoadedProperty);

    /// <summary>Gets the resolved width and height in DIPs for the current <see cref="Size"/>.</summary>
    public double Diameter => (double)GetValue(DiameterProperty);

    /// <summary>Gets the resolved corner radius for the current <see cref="Shape"/> and <see cref="Size"/>.</summary>
    public CornerRadius ResolvedCornerRadius => (CornerRadius)GetValue(ResolvedCornerRadiusProperty);

    /// <summary>Gets or sets the avatar image source.</summary>
    public ImageSource? Source
    {
        get => (ImageSource?)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <summary>Gets or sets fallback initials or content shown when <see cref="Source"/> is null or fails to load.</summary>
    public object? Fallback
    {
        get => GetValue(FallbackProperty);
        set => SetValue(FallbackProperty, value);
    }

    /// <summary>Gets or sets whether the avatar is circular or rounded-square.</summary>
    public AvatarShape Shape
    {
        get => (AvatarShape)GetValue(ShapeProperty);
        set => SetValue(ShapeProperty, value);
    }

    /// <summary>Gets or sets the size preset of the avatar.</summary>
    public AvatarSize Size
    {
        get => (AvatarSize)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>Returns the DIP diameter for the specified <see cref="AvatarSize"/>.</summary>
    public static double ResolveDiameter(AvatarSize size) => size switch
    {
        AvatarSize.Xs => 24.0,
        AvatarSize.Sm => 32.0,
        AvatarSize.Default => 40.0,
        AvatarSize.Lg => 48.0,
        AvatarSize.Xl => 64.0,
        _ => 40.0
    };

    /// <summary>Returns the appropriate <see cref="CornerRadius"/> for <paramref name="shape"/> and <paramref name="diameter"/>.</summary>
    public static CornerRadius ResolveCornerRadius(AvatarShape shape, double diameter) =>
        shape == AvatarShape.Circle
            ? new CornerRadius(diameter / 2.0)
            : new CornerRadius(Math.Round(Math.Max(6.0, diameter * 0.2), 2));

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_image is not null)
        {
            _image.ImageFailed -= OnImageFailed;
        }

        base.OnApplyTemplate();

        _image = GetTemplateChild(PartImage) as Image;
        if (_image is not null)
        {
            _image.ImageFailed += OnImageFailed;
        }
    }

    private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Avatar avatar)
        {
            avatar.SetValue(IsImageLoadedPropertyKey, e.NewValue is not null);
        }
    }

    private static void OnLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Avatar avatar)
        {
            avatar.UpdateMetrics();
        }
    }

    private void OnImageFailed(object? sender, ExceptionRoutedEventArgs e)
    {
        SetValue(IsImageLoadedPropertyKey, false);
    }

    private void UpdateMetrics()
    {
        double diameter = ResolveDiameter(Size);
        SetValue(DiameterPropertyKey, diameter);
        SetValue(ResolvedCornerRadiusPropertyKey, ResolveCornerRadius(Shape, diameter));
    }
}
