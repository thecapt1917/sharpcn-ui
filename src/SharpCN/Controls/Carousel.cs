using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using SharpCN.Theming;

namespace SharpCN.Controls;

/// <summary>
/// A slide carousel control with Previous/Next navigation, optional looping, horizontal/vertical
/// orientation, and interactive dot indicators.
/// </summary>
[ContentProperty(nameof(Items))]
[TemplatePart(Name = PartSlideHost, Type = typeof(ContentPresenter))]
[TemplatePart(Name = PartPrevButton, Type = typeof(ButtonBase))]
[TemplatePart(Name = PartNextButton, Type = typeof(ButtonBase))]
[TemplatePart(Name = PartIndicatorsPanel, Type = typeof(Panel))]
public class Carousel : Control
{
    private const string PartSlideHost = "PART_SlideHost";
    private const string PartPrevButton = "PART_PrevButton";
    private const string PartNextButton = "PART_NextButton";
    private const string PartIndicatorsPanel = "PART_IndicatorsPanel";

    private ContentPresenter? _slideHost;
    private ButtonBase? _prevButton;
    private ButtonBase? _nextButton;
    private Panel? _indicatorsPanel;

    /// <summary>Identifies the <see cref="SlideChanged"/> routed event.</summary>
    public static readonly RoutedEvent SlideChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(SlideChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(Carousel));

    /// <summary>Identifies the <see cref="SelectedIndex"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedIndexProperty =
        DependencyProperty.Register(
            nameof(SelectedIndex),
            typeof(int),
            typeof(Carousel),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedIndexChanged));

    /// <summary>Identifies the <see cref="Loop"/> dependency property.</summary>
    public static readonly DependencyProperty LoopProperty =
        DependencyProperty.Register(
            nameof(Loop),
            typeof(bool),
            typeof(Carousel),
            new FrameworkPropertyMetadata(false, OnVisualPropertyChanged));

    /// <summary>Identifies the <see cref="Orientation"/> dependency property.</summary>
    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(
            nameof(Orientation),
            typeof(Orientation),
            typeof(Carousel),
            new FrameworkPropertyMetadata(Orientation.Horizontal));

    /// <summary>Identifies the <see cref="ShowIndicators"/> dependency property.</summary>
    public static readonly DependencyProperty ShowIndicatorsProperty =
        DependencyProperty.Register(
            nameof(ShowIndicators),
            typeof(bool),
            typeof(Carousel),
            new FrameworkPropertyMetadata(true));

    static Carousel()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Carousel),
            new FrameworkPropertyMetadata(typeof(Carousel)));
        FocusableProperty.OverrideMetadata(
            typeof(Carousel),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Initializes a new instance of <see cref="Carousel"/>.</summary>
    public Carousel()
    {
        Items = [];
        Items.CollectionChanged += (_, _) =>
        {
            if (Items.Count > 0 && SelectedIndex >= Items.Count)
            {
                SelectedIndex = Items.Count - 1;
            }

            RefreshSlide();
        };
    }

    /// <summary>Gets the collection of slides in this carousel.</summary>
    public ObservableCollection<object> Items { get; }

    /// <summary>Occurs when <see cref="SelectedIndex"/> changes.</summary>
    public event RoutedEventHandler SlideChanged
    {
        add => AddHandler(SlideChangedEvent, value);
        remove => RemoveHandler(SlideChangedEvent, value);
    }

    /// <summary>Gets or sets the active 0-based slide index.</summary>
    public int SelectedIndex
    {
        get => (int)GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    /// <summary>Gets or sets whether navigation wraps around from the last slide to the first and vice versa.</summary>
    public bool Loop
    {
        get => (bool)GetValue(LoopProperty);
        set => SetValue(LoopProperty, value);
    }

    /// <summary>Gets or sets Horizontal or Vertical navigation arrow styling.</summary>
    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>Gets or sets whether slide indicator dots are displayed.</summary>
    public bool ShowIndicators
    {
        get => (bool)GetValue(ShowIndicatorsProperty);
        set => SetValue(ShowIndicatorsProperty, value);
    }

    /// <summary>Gets whether navigating backward is currently allowed.</summary>
    public bool CanGoPrevious => Items.Count > 1 && (Loop || SelectedIndex > 0);

    /// <summary>Gets whether navigating forward is currently allowed.</summary>
    public bool CanGoNext => Items.Count > 1 && (Loop || SelectedIndex < Items.Count - 1);

    /// <summary>Advances to the next slide if allowed.</summary>
    public void Next()
    {
        if (!CanGoNext)
        {
            return;
        }

        SelectedIndex = (SelectedIndex + 1) % Items.Count;
    }

    /// <summary>Moves to the previous slide if allowed.</summary>
    public void Previous()
    {
        if (!CanGoPrevious)
        {
            return;
        }

        SelectedIndex = (SelectedIndex - 1 + Items.Count) % Items.Count;
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_prevButton is not null)
        {
            _prevButton.Click -= OnPrevClick;
        }

        if (_nextButton is not null)
        {
            _nextButton.Click -= OnNextClick;
        }

        base.OnApplyTemplate();

        _slideHost = GetTemplateChild(PartSlideHost) as ContentPresenter;
        _prevButton = GetTemplateChild(PartPrevButton) as ButtonBase;
        _nextButton = GetTemplateChild(PartNextButton) as ButtonBase;
        _indicatorsPanel = GetTemplateChild(PartIndicatorsPanel) as Panel;

        if (_prevButton is not null)
        {
            _prevButton.Click += OnPrevClick;
        }

        if (_nextButton is not null)
        {
            _nextButton.Click += OnNextClick;
        }

        RefreshSlide();
    }

    private void OnPrevClick(object sender, RoutedEventArgs e) => Previous();

    private void OnNextClick(object sender, RoutedEventArgs e) => Next();

    private void RefreshSlide(int direction = 0)
    {
        int count = Items.Count;
        int idx = count == 0 ? -1 : Math.Clamp(SelectedIndex, 0, count - 1);

        if (_slideHost is not null)
        {
            _slideHost.Content = idx >= 0 ? Items[idx] : null;
            if (direction != 0 && idx >= 0 && !Primitives.MotionHelper.IsReducedMotionEnabled)
            {
                double fromX = direction > 0 ? 20.0 : -20.0;
                Duration duration = Primitives.MotionHelper.EffectiveDuration(Primitives.MotionHelper.DurationNormal);
                var translate = new System.Windows.Media.TranslateTransform(fromX, 0);
                _slideHost.RenderTransform = translate;

                var opacityAnim = new System.Windows.Media.Animation.DoubleAnimation(0.35, 1.0, duration)
                {
                    EasingFunction = Primitives.MotionHelper.EaseDecel
                };
                Primitives.MotionHelper.AttachTransientCache(_slideHost, opacityAnim);
                _slideHost.BeginAnimation(OpacityProperty, opacityAnim);
                translate.BeginAnimation(
                    System.Windows.Media.TranslateTransform.XProperty,
                    new System.Windows.Media.Animation.DoubleAnimation(fromX, 0.0, duration)
                    {
                        EasingFunction = Primitives.MotionHelper.EaseDecel
                    });
            }
        }

        if (_prevButton is not null)
        {
            _prevButton.IsEnabled = CanGoPrevious;
        }

        if (_nextButton is not null)
        {
            _nextButton.IsEnabled = CanGoNext;
        }

        if (_indicatorsPanel is not null)
        {
            _indicatorsPanel.Children.Clear();
            for (int i = 0; i < count; i++)
            {
                int target = i;
                bool active = i == idx;
                var dot = new Border
                {
                    Width = active ? 20 : 7,
                    Height = 7,
                    CornerRadius = new CornerRadius(3.5),
                    Margin = new Thickness(3, 0, 3, 0),
                    SnapsToDevicePixels = true,
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                dot.SetResourceReference(
                    Border.BackgroundProperty,
                    active ? ThemeResourceKeys.BrushPrimary : ThemeResourceKeys.BrushBorder);
                dot.MouseLeftButtonUp += (_, _) => SelectedIndex = target;
                _indicatorsPanel.Children.Add(dot);
            }
        }
    }

    private static void OnSelectedIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Carousel carousel)
        {
            int oldIdx = (int)e.OldValue;
            int newIdx = (int)e.NewValue;
            int direction = newIdx >= oldIdx ? 1 : -1;
            carousel.RefreshSlide(direction);
            carousel.RaiseEvent(new RoutedEventArgs(SlideChangedEvent, carousel));
        }
    }

    private static void OnVisualPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Carousel carousel)
        {
            carousel.RefreshSlide();
        }
    }
}

/// <summary>
/// A single slide item hosted inside a <see cref="Carousel"/>.
/// </summary>
public class CarouselItem : ContentControl
{
    static CarouselItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(CarouselItem),
            new FrameworkPropertyMetadata(typeof(CarouselItem)));
        FocusableProperty.OverrideMetadata(
            typeof(CarouselItem),
            new FrameworkPropertyMetadata(false));
    }
}
