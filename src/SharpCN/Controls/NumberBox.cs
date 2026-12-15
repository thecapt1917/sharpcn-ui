using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace SharpCN.Controls;

/// <summary>
/// A shadcn/ui styled numeric input (NumericUpDown) with increment/decrement steppers,
/// min/max clamping, decimal rounding, optional prefix/suffix, keyboard Up/Down, and mouse wheel stepping.
/// </summary>
[TemplatePart(Name = PartTextBox, Type = typeof(TextBox))]
[TemplatePart(Name = PartIncrementButton, Type = typeof(ButtonBase))]
[TemplatePart(Name = PartDecrementButton, Type = typeof(ButtonBase))]
public class NumberBox : Control
{
    private const string PartTextBox = "PART_TextBox";
    private const string PartIncrementButton = "PART_IncrementButton";
    private const string PartDecrementButton = "PART_DecrementButton";

    private TextBox? _textBox;
    private ButtonBase? _incrementButton;
    private ButtonBase? _decrementButton;
    private bool _isSyncingText;

    /// <summary>Identifies the <see cref="Value"/> dependency property.</summary>
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            nameof(Value),
            typeof(double),
            typeof(NumberBox),
            new FrameworkPropertyMetadata(
                0.0,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnValueChanged,
                CoerceValueCallback));

    /// <summary>Identifies the <see cref="Minimum"/> dependency property.</summary>
    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(
            nameof(Minimum),
            typeof(double),
            typeof(NumberBox),
            new FrameworkPropertyMetadata(double.MinValue, OnRangeChanged));

    /// <summary>Identifies the <see cref="Maximum"/> dependency property.</summary>
    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(
            nameof(Maximum),
            typeof(double),
            typeof(NumberBox),
            new FrameworkPropertyMetadata(double.MaxValue, OnRangeChanged));

    /// <summary>Identifies the <see cref="Step"/> dependency property.</summary>
    public static readonly DependencyProperty StepProperty =
        DependencyProperty.Register(
            nameof(Step),
            typeof(double),
            typeof(NumberBox),
            new FrameworkPropertyMetadata(1.0));

    /// <summary>Identifies the <see cref="LargeStep"/> dependency property.</summary>
    public static readonly DependencyProperty LargeStepProperty =
        DependencyProperty.Register(
            nameof(LargeStep),
            typeof(double),
            typeof(NumberBox),
            new FrameworkPropertyMetadata(10.0));

    /// <summary>Identifies the <see cref="DecimalPlaces"/> dependency property.</summary>
    public static readonly DependencyProperty DecimalPlacesProperty =
        DependencyProperty.Register(
            nameof(DecimalPlaces),
            typeof(int),
            typeof(NumberBox),
            new FrameworkPropertyMetadata(0, OnFormatChanged));

    /// <summary>Identifies the <see cref="Prefix"/> dependency property.</summary>
    public static readonly DependencyProperty PrefixProperty =
        DependencyProperty.Register(
            nameof(Prefix),
            typeof(string),
            typeof(NumberBox),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Suffix"/> dependency property.</summary>
    public static readonly DependencyProperty SuffixProperty =
        DependencyProperty.Register(
            nameof(Suffix),
            typeof(string),
            typeof(NumberBox),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Placeholder"/> dependency property.</summary>
    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(
            nameof(Placeholder),
            typeof(string),
            typeof(NumberBox),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="ShowSteppers"/> dependency property.</summary>
    public static readonly DependencyProperty ShowSteppersProperty =
        DependencyProperty.Register(
            nameof(ShowSteppers),
            typeof(bool),
            typeof(NumberBox),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="IsInvalid"/> dependency property.</summary>
    public static readonly DependencyProperty IsInvalidProperty =
        DependencyProperty.Register(
            nameof(IsInvalid),
            typeof(bool),
            typeof(NumberBox),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(NumberBox),
            new FrameworkPropertyMetadata(new CornerRadius(8)));

    /// <summary>Identifies the <see cref="ValueChanged"/> routed event.</summary>
    public static readonly RoutedEvent ValueChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(ValueChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<double>),
            typeof(NumberBox));

    static NumberBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(NumberBox),
            new FrameworkPropertyMetadata(typeof(NumberBox)));
    }

    /// <summary>Gets or sets the current numeric value.</summary>
    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>Gets or sets the inclusive minimum allowed value.</summary>
    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    /// <summary>Gets or sets the inclusive maximum allowed value.</summary>
    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>Gets or sets the increment/decrement step size.</summary>
    public double Step
    {
        get => (double)GetValue(StepProperty);
        set => SetValue(StepProperty, value);
    }

    /// <summary>Gets or sets the step size used when Shift is held or PageUp/PageDown is pressed.</summary>
    public double LargeStep
    {
        get => (double)GetValue(LargeStepProperty);
        set => SetValue(LargeStepProperty, value);
    }

    /// <summary>Gets or sets the number of decimal digits to round to (<c>-1</c> disables rounding).</summary>
    public int DecimalPlaces
    {
        get => (int)GetValue(DecimalPlacesProperty);
        set => SetValue(DecimalPlacesProperty, value);
    }

    /// <summary>Gets or sets optional prefix text (such as <c>"$"</c>).</summary>
    public string? Prefix
    {
        get => (string?)GetValue(PrefixProperty);
        set => SetValue(PrefixProperty, value);
    }

    /// <summary>Gets or sets optional suffix unit text (such as <c>"px"</c> or <c>"%"</c>).</summary>
    public string? Suffix
    {
        get => (string?)GetValue(SuffixProperty);
        set => SetValue(SuffixProperty, value);
    }

    /// <summary>Gets or sets placeholder text shown when the text field is empty.</summary>
    public string? Placeholder
    {
        get => (string?)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>Gets or sets whether the increment/decrement stepper buttons are visible.</summary>
    public bool ShowSteppers
    {
        get => (bool)GetValue(ShowSteppersProperty);
        set => SetValue(ShowSteppersProperty, value);
    }

    /// <summary>Gets or sets whether the input displays an invalid/error border.</summary>
    public bool IsInvalid
    {
        get => (bool)GetValue(IsInvalidProperty);
        set => SetValue(IsInvalidProperty, value);
    }

    /// <summary>Gets or sets the corner radius of the number box border.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Occurs when <see cref="Value"/> changes.</summary>
    public event RoutedPropertyChangedEventHandler<double> ValueChanged
    {
        add => AddHandler(ValueChangedEvent, value);
        remove => RemoveHandler(ValueChangedEvent, value);
    }

    /// <summary>
    /// Clamps <paramref name="value"/> within [<paramref name="minimum"/>, <paramref name="maximum"/>]
    /// and rounds to <paramref name="decimalPlaces"/> when non-negative.
    /// </summary>
    public static double ClampAndRound(double value, double minimum, double maximum, int decimalPlaces)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            value = 0.0;
        }

        double lo = Math.Min(minimum, maximum);
        double hi = Math.Max(minimum, maximum);
        double clamped = Math.Clamp(value, lo, hi);
        if (decimalPlaces >= 0)
        {
            clamped = Math.Round(clamped, Math.Min(decimalPlaces, 15), MidpointRounding.AwayFromZero);
            clamped = Math.Clamp(clamped, lo, hi);
        }

        return clamped;
    }

    /// <summary>Increments <see cref="Value"/> by <see cref="Step"/> (or <see cref="LargeStep"/>).</summary>
    public void Increment(bool large = false)
    {
        double delta = large ? LargeStep : Step;
        if (delta <= 0)
        {
            delta = 1.0;
        }

        Value = ClampAndRound(Value + delta, Minimum, Maximum, DecimalPlaces);
    }

    /// <summary>Decrements <see cref="Value"/> by <see cref="Step"/> (or <see cref="LargeStep"/>).</summary>
    public void Decrement(bool large = false)
    {
        double delta = large ? LargeStep : Step;
        if (delta <= 0)
        {
            delta = 1.0;
        }

        Value = ClampAndRound(Value - delta, Minimum, Maximum, DecimalPlaces);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_textBox is not null)
        {
            _textBox.LostKeyboardFocus -= OnTextBoxLostFocus;
            _textBox.PreviewKeyDown -= OnTextBoxPreviewKeyDown;
        }

        if (_incrementButton is not null)
        {
            _incrementButton.Click -= OnIncrementClick;
        }

        if (_decrementButton is not null)
        {
            _decrementButton.Click -= OnDecrementClick;
        }

        base.OnApplyTemplate();

        _textBox = GetTemplateChild(PartTextBox) as TextBox;
        _incrementButton = GetTemplateChild(PartIncrementButton) as ButtonBase;
        _decrementButton = GetTemplateChild(PartDecrementButton) as ButtonBase;

        if (_textBox is not null)
        {
            _textBox.LostKeyboardFocus += OnTextBoxLostFocus;
            _textBox.PreviewKeyDown += OnTextBoxPreviewKeyDown;
            SyncTextFromValue();
        }

        if (_incrementButton is not null)
        {
            _incrementButton.Click += OnIncrementClick;
        }

        if (_decrementButton is not null)
        {
            _decrementButton.Click += OnDecrementClick;
        }
    }

    /// <inheritdoc />
    protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
    {
        base.OnPreviewMouseWheel(e);
        if (!IsKeyboardFocusWithin || !IsEnabled)
        {
            return;
        }

        bool large = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;
        if (e.Delta > 0)
        {
            Increment(large);
        }
        else if (e.Delta < 0)
        {
            Decrement(large);
        }

        e.Handled = true;
    }

    private static object CoerceValueCallback(DependencyObject d, object baseValue)
    {
        if (d is NumberBox box && baseValue is double v)
        {
            return ClampAndRound(v, box.Minimum, box.Maximum, box.DecimalPlaces);
        }

        return baseValue;
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumberBox box)
        {
            box.SyncTextFromValue();
            box.RaiseEvent(new RoutedPropertyChangedEventArgs<double>((double)e.OldValue, (double)e.NewValue, ValueChangedEvent));
        }
    }

    private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumberBox box)
        {
            box.CoerceValue(ValueProperty);
        }
    }

    private static void OnFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumberBox box)
        {
            box.CoerceValue(ValueProperty);
            box.SyncTextFromValue();
        }
    }

    private void OnIncrementClick(object sender, RoutedEventArgs e)
    {
        CommitTextInput();
        Increment((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift);
    }

    private void OnDecrementClick(object sender, RoutedEventArgs e)
    {
        CommitTextInput();
        Decrement((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift);
    }

    private void OnTextBoxLostFocus(object sender, KeyboardFocusChangedEventArgs e) => CommitTextInput();

    private void OnTextBoxPreviewKeyDown(object sender, KeyEventArgs e)
    {
        bool large = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;
        if (e.Key == Key.Up)
        {
            CommitTextInput();
            Increment(large);
            e.Handled = true;
        }
        else if (e.Key == Key.Down)
        {
            CommitTextInput();
            Decrement(large);
            e.Handled = true;
        }
        else if (e.Key == Key.PageUp)
        {
            CommitTextInput();
            Increment(large: true);
            e.Handled = true;
        }
        else if (e.Key == Key.PageDown)
        {
            CommitTextInput();
            Decrement(large: true);
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            CommitTextInput();
            e.Handled = true;
        }
    }

    private void CommitTextInput()
    {
        if (_textBox is null || _isSyncingText)
        {
            return;
        }

        string raw = _textBox.Text.Trim();
        if (double.TryParse(raw, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out double parsed) ||
            double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
        {
            Value = ClampAndRound(parsed, Minimum, Maximum, DecimalPlaces);
        }

        SyncTextFromValue();
    }

    private void SyncTextFromValue()
    {
        if (_textBox is null)
        {
            return;
        }

        _isSyncingText = true;
        try
        {
            string formatted = DecimalPlaces >= 0
                ? Value.ToString($"F{DecimalPlaces}", CultureInfo.CurrentCulture)
                : Value.ToString("G", CultureInfo.CurrentCulture);
            if (_textBox.Text != formatted)
            {
                _textBox.Text = formatted;
                _textBox.CaretIndex = formatted.Length;
            }
        }
        finally
        {
            _isSyncingText = false;
        }
    }
}
