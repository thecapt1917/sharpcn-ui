using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using SharpCN.Icons;
using SharpCN.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// A composite desktop button pairing a primary action button with an attached dropdown arrow
/// that opens a <see cref="SharpPopup"/> menu of secondary actions (for example, Save / Save As).
/// </summary>
[TemplatePart(Name = PartPrimaryButton, Type = typeof(ButtonBase))]
[TemplatePart(Name = PartDropDownButton, Type = typeof(ToggleButton))]
public class SplitButton : ItemsControl
{
    private const string PartPrimaryButton = "PART_PrimaryButton";
    private const string PartDropDownButton = "PART_DropDownButton";

    private ButtonBase? _primaryButton;

    /// <summary>Identifies the <see cref="Content"/> dependency property.</summary>
    public static readonly DependencyProperty ContentProperty =
        DependencyProperty.Register(
            nameof(Content),
            typeof(object),
            typeof(SplitButton),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IconKind"/> dependency property.</summary>
    public static readonly DependencyProperty IconKindProperty =
        DependencyProperty.Register(
            nameof(IconKind),
            typeof(SharpIconKind),
            typeof(SplitButton),
            new FrameworkPropertyMetadata(SharpIconKind.None));

    /// <summary>Identifies the <see cref="Variant"/> dependency property.</summary>
    public static readonly DependencyProperty VariantProperty =
        DependencyProperty.Register(
            nameof(Variant),
            typeof(ButtonVariant),
            typeof(SplitButton),
            new FrameworkPropertyMetadata(ButtonVariant.Default));

    /// <summary>Identifies the <see cref="Size"/> dependency property.</summary>
    public static readonly DependencyProperty SizeProperty =
        DependencyProperty.Register(
            nameof(Size),
            typeof(ButtonSize),
            typeof(SplitButton),
            new FrameworkPropertyMetadata(ButtonSize.Default));

    /// <summary>Identifies the <see cref="Command"/> dependency property.</summary>
    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(
            nameof(Command),
            typeof(ICommand),
            typeof(SplitButton),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="CommandParameter"/> dependency property.</summary>
    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(
            nameof(CommandParameter),
            typeof(object),
            typeof(SplitButton),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IsDropDownOpen"/> dependency property.</summary>
    public static readonly DependencyProperty IsDropDownOpenProperty =
        DependencyProperty.Register(
            nameof(IsDropDownOpen),
            typeof(bool),
            typeof(SplitButton),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>Identifies the <see cref="Placement"/> dependency property.</summary>
    public static readonly DependencyProperty PlacementProperty =
        DependencyProperty.Register(
            nameof(Placement),
            typeof(SharpPopupPlacement),
            typeof(SplitButton),
            new FrameworkPropertyMetadata(SharpPopupPlacement.BottomEnd));

    /// <summary>Identifies the <see cref="MinMenuWidth"/> dependency property.</summary>
    public static readonly DependencyProperty MinMenuWidthProperty =
        DependencyProperty.Register(
            nameof(MinMenuWidth),
            typeof(double),
            typeof(SplitButton),
            new FrameworkPropertyMetadata(180.0));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(SplitButton),
            new FrameworkPropertyMetadata(new CornerRadius(8)));

    /// <summary>Identifies the <see cref="Click"/> routed event.</summary>
    public static readonly RoutedEvent ClickEvent =
        EventManager.RegisterRoutedEvent(
            nameof(Click),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(SplitButton));

    static SplitButton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(SplitButton),
            new FrameworkPropertyMetadata(typeof(SplitButton)));
        FocusableProperty.OverrideMetadata(
            typeof(SplitButton),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Initializes a new instance of the <see cref="SplitButton"/> class.</summary>
    public SplitButton()
    {
        AddHandler(DropdownMenuItem.ClickEvent, new RoutedEventHandler(OnMenuItemClicked));
    }

    /// <summary>Gets or sets the primary button label or content.</summary>
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>Gets or sets the optional leading Lucide icon on the primary button.</summary>
    public SharpIconKind IconKind
    {
        get => (SharpIconKind)GetValue(IconKindProperty);
        set => SetValue(IconKindProperty, value);
    }

    /// <summary>Gets or sets the visual variant matching <see cref="ButtonVariant"/>.</summary>
    public ButtonVariant Variant
    {
        get => (ButtonVariant)GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    /// <summary>Gets or sets the height/density size matching <see cref="ButtonSize"/>.</summary>
    public ButtonSize Size
    {
        get => (ButtonSize)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>Gets or sets the command invoked by the primary action segment.</summary>
    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>Gets or sets the parameter passed to <see cref="Command"/>.</summary>
    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    /// <summary>Gets or sets whether the secondary dropdown menu is currently open.</summary>
    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <summary>Gets or sets the popup placement of the secondary dropdown menu.</summary>
    public SharpPopupPlacement Placement
    {
        get => (SharpPopupPlacement)GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    /// <summary>Gets or sets the minimum width of the dropdown menu popup.</summary>
    public double MinMenuWidth
    {
        get => (double)GetValue(MinMenuWidthProperty);
        set => SetValue(MinMenuWidthProperty, value);
    }

    /// <summary>Gets or sets the outer corner radius of the split button.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Occurs when the primary action segment is clicked.</summary>
    public event RoutedEventHandler Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_primaryButton is not null)
        {
            _primaryButton.Click -= OnPrimaryButtonClick;
        }

        base.OnApplyTemplate();

        _primaryButton = GetTemplateChild(PartPrimaryButton) as ButtonBase;
        if (_primaryButton is not null)
        {
            _primaryButton.Click += OnPrimaryButtonClick;
        }
    }

    private void OnPrimaryButtonClick(object sender, RoutedEventArgs e)
    {
        IsDropDownOpen = false;
        RaiseEvent(new RoutedEventArgs(ClickEvent, this));
        if (Command?.CanExecute(CommandParameter) == true)
        {
            Command.Execute(CommandParameter);
        }
    }

    private void OnMenuItemClicked(object sender, RoutedEventArgs e)
    {
        IsDropDownOpen = false;
    }
}
