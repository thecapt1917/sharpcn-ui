using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// A shadcn/ui styled time picker using <see cref="Primitives.SharpPopup"/> with hour, minute,
/// optional second, and 12h/24h AM/PM steppers plus quick Now/Clear actions.
/// </summary>
[TemplatePart(Name = PartHourUp, Type = typeof(ButtonBase))]
[TemplatePart(Name = PartHourDown, Type = typeof(ButtonBase))]
[TemplatePart(Name = PartMinuteUp, Type = typeof(ButtonBase))]
[TemplatePart(Name = PartMinuteDown, Type = typeof(ButtonBase))]
[TemplatePart(Name = PartSecondUp, Type = typeof(ButtonBase))]
[TemplatePart(Name = PartSecondDown, Type = typeof(ButtonBase))]
[TemplatePart(Name = PartAmPmButton, Type = typeof(ButtonBase))]
[TemplatePart(Name = PartNowButton, Type = typeof(ButtonBase))]
[TemplatePart(Name = PartClearButton, Type = typeof(ButtonBase))]
public class TimePicker : Control
{
    private const string PartHourUp = "PART_HourUp";
    private const string PartHourDown = "PART_HourDown";
    private const string PartMinuteUp = "PART_MinuteUp";
    private const string PartMinuteDown = "PART_MinuteDown";
    private const string PartSecondUp = "PART_SecondUp";
    private const string PartSecondDown = "PART_SecondDown";
    private const string PartAmPmButton = "PART_AmPmButton";
    private const string PartNowButton = "PART_NowButton";
    private const string PartClearButton = "PART_ClearButton";

    private ButtonBase? _hourUp;
    private ButtonBase? _hourDown;
    private ButtonBase? _minuteUp;
    private ButtonBase? _minuteDown;
    private ButtonBase? _secondUp;
    private ButtonBase? _secondDown;
    private ButtonBase? _amPmButton;
    private ButtonBase? _nowButton;
    private ButtonBase? _clearButton;

    /// <summary>Identifies the <see cref="SelectedTime"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedTimeProperty =
        DependencyProperty.Register(
            nameof(SelectedTime),
            typeof(TimeSpan?),
            typeof(TimePicker),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedTimeChanged,
                CoerceSelectedTime));

    /// <summary>Identifies the <see cref="Is24Hour"/> dependency property.</summary>
    public static readonly DependencyProperty Is24HourProperty =
        DependencyProperty.Register(
            nameof(Is24Hour),
            typeof(bool),
            typeof(TimePicker),
            new FrameworkPropertyMetadata(true, OnDisplayPropertyChanged));

    /// <summary>Identifies the <see cref="ShowSeconds"/> dependency property.</summary>
    public static readonly DependencyProperty ShowSecondsProperty =
        DependencyProperty.Register(
            nameof(ShowSeconds),
            typeof(bool),
            typeof(TimePicker),
            new FrameworkPropertyMetadata(false, OnDisplayPropertyChanged));

    /// <summary>Identifies the <see cref="MinuteStep"/> dependency property.</summary>
    public static readonly DependencyProperty MinuteStepProperty =
        DependencyProperty.Register(
            nameof(MinuteStep),
            typeof(int),
            typeof(TimePicker),
            new FrameworkPropertyMetadata(1));

    /// <summary>Identifies the <see cref="Placeholder"/> dependency property.</summary>
    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(
            nameof(Placeholder),
            typeof(string),
            typeof(TimePicker),
            new FrameworkPropertyMetadata("Pick a time", OnDisplayPropertyChanged));

    /// <summary>Identifies the <see cref="IsOpen"/> dependency property.</summary>
    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(
            nameof(IsOpen),
            typeof(bool),
            typeof(TimePicker),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>Identifies the <see cref="IsInvalid"/> dependency property.</summary>
    public static readonly DependencyProperty IsInvalidProperty =
        DependencyProperty.Register(
            nameof(IsInvalid),
            typeof(bool),
            typeof(TimePicker),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(TimePicker),
            new FrameworkPropertyMetadata(new CornerRadius(8)));

    private static readonly DependencyPropertyKey DisplayTextPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(DisplayText),
            typeof(string),
            typeof(TimePicker),
            new FrameworkPropertyMetadata("Pick a time"));

    /// <summary>Identifies the <see cref="DisplayText"/> dependency property.</summary>
    public static readonly DependencyProperty DisplayTextProperty = DisplayTextPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey HourTextPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(HourText), typeof(string), typeof(TimePicker), new FrameworkPropertyMetadata("00"));

    /// <summary>Identifies the <see cref="HourText"/> dependency property.</summary>
    public static readonly DependencyProperty HourTextProperty = HourTextPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey MinuteTextPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(MinuteText), typeof(string), typeof(TimePicker), new FrameworkPropertyMetadata("00"));

    /// <summary>Identifies the <see cref="MinuteText"/> dependency property.</summary>
    public static readonly DependencyProperty MinuteTextProperty = MinuteTextPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey SecondTextPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(SecondText), typeof(string), typeof(TimePicker), new FrameworkPropertyMetadata("00"));

    /// <summary>Identifies the <see cref="SecondText"/> dependency property.</summary>
    public static readonly DependencyProperty SecondTextProperty = SecondTextPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey MeridiemTextPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(MeridiemText), typeof(string), typeof(TimePicker), new FrameworkPropertyMetadata("AM"));

    /// <summary>Identifies the <see cref="MeridiemText"/> dependency property.</summary>
    public static readonly DependencyProperty MeridiemTextProperty = MeridiemTextPropertyKey.DependencyProperty;

    /// <summary>Identifies the <see cref="SelectedTimeChanged"/> routed event.</summary>
    public static readonly RoutedEvent SelectedTimeChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(SelectedTimeChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<TimeSpan?>),
            typeof(TimePicker));

    static TimePicker()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(TimePicker),
            new FrameworkPropertyMetadata(typeof(TimePicker)));
    }

    /// <summary>Gets or sets the selected time of day (<c>00:00:00</c> to <c>23:59:59</c>).</summary>
    public TimeSpan? SelectedTime
    {
        get => (TimeSpan?)GetValue(SelectedTimeProperty);
        set => SetValue(SelectedTimeProperty, value);
    }

    /// <summary>Gets or sets whether time is displayed in 24-hour format (otherwise 12-hour AM/PM).</summary>
    public bool Is24Hour
    {
        get => (bool)GetValue(Is24HourProperty);
        set => SetValue(Is24HourProperty, value);
    }

    /// <summary>Gets or sets whether seconds are shown and editable.</summary>
    public bool ShowSeconds
    {
        get => (bool)GetValue(ShowSecondsProperty);
        set => SetValue(ShowSecondsProperty, value);
    }

    /// <summary>Gets or sets the minute increment step size.</summary>
    public int MinuteStep
    {
        get => (int)GetValue(MinuteStepProperty);
        set => SetValue(MinuteStepProperty, value);
    }

    /// <summary>Gets or sets the placeholder text displayed when <see cref="SelectedTime"/> is <see langword="null"/>.</summary>
    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>Gets or sets whether the time picker popup is currently open.</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>Gets or sets whether the trigger displays an invalid/error border.</summary>
    public bool IsInvalid
    {
        get => (bool)GetValue(IsInvalidProperty);
        set => SetValue(IsInvalidProperty, value);
    }

    /// <summary>Gets or sets the corner radius of the trigger button.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Gets the formatted display text for the trigger button.</summary>
    public string DisplayText
    {
        get => (string)GetValue(DisplayTextProperty);
        private set => SetValue(DisplayTextPropertyKey, value);
    }

    /// <summary>Gets the formatted two-digit hour text inside the popup.</summary>
    public string HourText
    {
        get => (string)GetValue(HourTextProperty);
        private set => SetValue(HourTextPropertyKey, value);
    }

    /// <summary>Gets the formatted two-digit minute text inside the popup.</summary>
    public string MinuteText
    {
        get => (string)GetValue(MinuteTextProperty);
        private set => SetValue(MinuteTextPropertyKey, value);
    }

    /// <summary>Gets the formatted two-digit second text inside the popup.</summary>
    public string SecondText
    {
        get => (string)GetValue(SecondTextProperty);
        private set => SetValue(SecondTextPropertyKey, value);
    }

    /// <summary>Gets the current AM/PM indicator text for 12-hour mode.</summary>
    public string MeridiemText
    {
        get => (string)GetValue(MeridiemTextProperty);
        private set => SetValue(MeridiemTextPropertyKey, value);
    }

    /// <summary>Occurs when <see cref="SelectedTime"/> changes.</summary>
    public event RoutedPropertyChangedEventHandler<TimeSpan?> SelectedTimeChanged
    {
        add => AddHandler(SelectedTimeChangedEvent, value);
        remove => RemoveHandler(SelectedTimeChangedEvent, value);
    }

    /// <summary>
    /// Formats a nullable <see cref="TimeSpan"/> in 24-hour or 12-hour format with optional seconds.
    /// </summary>
    public static string FormatTime(TimeSpan? time, bool is24Hour, bool showSeconds, string placeholder = "Pick a time")
    {
        if (time is null)
        {
            return placeholder;
        }

        TimeSpan normalized = NormalizeTime(time.Value);
        DateTime dt = DateTime.Today.Add(normalized);
        string fmt = is24Hour
            ? (showSeconds ? "HH:mm:ss" : "HH:mm")
            : (showSeconds ? "hh:mm:ss tt" : "hh:mm tt");
        return dt.ToString(fmt, CultureInfo.InvariantCulture);
    }

    /// <summary>Normalizes any <see cref="TimeSpan"/> into the valid 24-hour range [00:00:00, 23:59:59].</summary>
    public static TimeSpan NormalizeTime(TimeSpan time)
    {
        int totalSeconds = (int)Math.Floor(time.TotalSeconds) % 86400;
        if (totalSeconds < 0)
        {
            totalSeconds += 86400;
        }

        return TimeSpan.FromSeconds(totalSeconds);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        DetachPartHandlers();
        base.OnApplyTemplate();

        _hourUp = GetTemplateChild(PartHourUp) as ButtonBase;
        _hourDown = GetTemplateChild(PartHourDown) as ButtonBase;
        _minuteUp = GetTemplateChild(PartMinuteUp) as ButtonBase;
        _minuteDown = GetTemplateChild(PartMinuteDown) as ButtonBase;
        _secondUp = GetTemplateChild(PartSecondUp) as ButtonBase;
        _secondDown = GetTemplateChild(PartSecondDown) as ButtonBase;
        _amPmButton = GetTemplateChild(PartAmPmButton) as ButtonBase;
        _nowButton = GetTemplateChild(PartNowButton) as ButtonBase;
        _clearButton = GetTemplateChild(PartClearButton) as ButtonBase;

        if (_hourUp is not null) _hourUp.Click += OnHourUpClick;
        if (_hourDown is not null) _hourDown.Click += OnHourDownClick;
        if (_minuteUp is not null) _minuteUp.Click += OnMinuteUpClick;
        if (_minuteDown is not null) _minuteDown.Click += OnMinuteDownClick;
        if (_secondUp is not null) _secondUp.Click += OnSecondUpClick;
        if (_secondDown is not null) _secondDown.Click += OnSecondDownClick;
        if (_amPmButton is not null) _amPmButton.Click += OnAmPmClick;
        if (_nowButton is not null) _nowButton.Click += OnNowClick;
        if (_clearButton is not null) _clearButton.Click += OnClearClick;

        UpdateDisplayParts();
    }

    private void DetachPartHandlers()
    {
        if (_hourUp is not null) _hourUp.Click -= OnHourUpClick;
        if (_hourDown is not null) _hourDown.Click -= OnHourDownClick;
        if (_minuteUp is not null) _minuteUp.Click -= OnMinuteUpClick;
        if (_minuteDown is not null) _minuteDown.Click -= OnMinuteDownClick;
        if (_secondUp is not null) _secondUp.Click -= OnSecondUpClick;
        if (_secondDown is not null) _secondDown.Click -= OnSecondDownClick;
        if (_amPmButton is not null) _amPmButton.Click -= OnAmPmClick;
        if (_nowButton is not null) _nowButton.Click -= OnNowClick;
        if (_clearButton is not null) _clearButton.Click -= OnClearClick;
    }

    private TimeSpan CurrentOrZero() => SelectedTime ?? TimeSpan.Zero;

    private void StepTime(int hours, int minutes, int seconds)
    {
        TimeSpan t = CurrentOrZero();
        TimeSpan stepped = t.Add(TimeSpan.FromHours(hours))
            .Add(TimeSpan.FromMinutes(minutes))
            .Add(TimeSpan.FromSeconds(seconds));
        SelectedTime = NormalizeTime(stepped);
    }

    private void OnHourUpClick(object sender, RoutedEventArgs e) => StepTime(1, 0, 0);
    private void OnHourDownClick(object sender, RoutedEventArgs e) => StepTime(-1, 0, 0);
    private void OnMinuteUpClick(object sender, RoutedEventArgs e) => StepTime(0, Math.Clamp(MinuteStep, 1, 59), 0);
    private void OnMinuteDownClick(object sender, RoutedEventArgs e) => StepTime(0, -Math.Clamp(MinuteStep, 1, 59), 0);
    private void OnSecondUpClick(object sender, RoutedEventArgs e) => StepTime(0, 0, 1);
    private void OnSecondDownClick(object sender, RoutedEventArgs e) => StepTime(0, 0, -1);

    private void OnAmPmClick(object sender, RoutedEventArgs e)
    {
        TimeSpan t = CurrentOrZero();
        int h = t.Hours >= 12 ? t.Hours - 12 : t.Hours + 12;
        SelectedTime = new TimeSpan(h, t.Minutes, t.Seconds);
    }

    private void OnNowClick(object sender, RoutedEventArgs e)
    {
        TimeSpan now = DateTime.Now.TimeOfDay;
        SelectedTime = new TimeSpan(now.Hours, now.Minutes, ShowSeconds ? now.Seconds : 0);
    }

    private void OnClearClick(object sender, RoutedEventArgs e)
    {
        SelectedTime = null;
        IsOpen = false;
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1859:Use concrete types when possible for improved performance", Justification = "Signature required by WPF CoerceValueCallback delegate.")]
    private static object? CoerceSelectedTime(DependencyObject d, object? baseValue)
    {
        return baseValue is TimeSpan ts ? NormalizeTime(ts) : null;
    }

    private static void OnSelectedTimeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TimePicker picker)
        {
            picker.UpdateDisplayParts();
            picker.RaiseEvent(new RoutedPropertyChangedEventArgs<TimeSpan?>(
                (TimeSpan?)e.OldValue,
                (TimeSpan?)e.NewValue,
                SelectedTimeChangedEvent));
        }
    }

    private static void OnDisplayPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TimePicker picker)
        {
            picker.UpdateDisplayParts();
        }
    }

    private void UpdateDisplayParts()
    {
        DisplayText = FormatTime(SelectedTime, Is24Hour, ShowSeconds, Placeholder);
        TimeSpan t = SelectedTime ?? TimeSpan.Zero;
        int displayHour = Is24Hour ? t.Hours : (t.Hours % 12 == 0 ? 12 : t.Hours % 12);
        HourText = displayHour.ToString("00", CultureInfo.InvariantCulture);
        MinuteText = t.Minutes.ToString("00", CultureInfo.InvariantCulture);
        SecondText = t.Seconds.ToString("00", CultureInfo.InvariantCulture);
        MeridiemText = t.Hours >= 12 ? "PM" : "AM";
    }
}
