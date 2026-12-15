using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using SharpCN.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// A date picker combining a trigger button, <see cref="SharpPopup"/>, embedded <see cref="Calendar"/>,
/// and quick date presets (Today, Tomorrow, In 7 days, Clear).
/// </summary>
[TemplatePart(Name = PartTriggerButton, Type = typeof(ButtonBase))]
[TemplatePart(Name = PartPopup, Type = typeof(SharpPopup))]
[TemplatePart(Name = PartCalendar, Type = typeof(Calendar))]
[TemplatePart(Name = PartPresetToday, Type = typeof(ButtonBase))]
[TemplatePart(Name = PartPresetWeek, Type = typeof(ButtonBase))]
[TemplatePart(Name = PartPresetClear, Type = typeof(ButtonBase))]
public class DatePicker : Control
{
    private const string PartTriggerButton = "PART_TriggerButton";
    private const string PartPopup = "PART_Popup";
    private const string PartCalendar = "PART_Calendar";
    private const string PartPresetToday = "PART_PresetToday";
    private const string PartPresetWeek = "PART_PresetWeek";
    private const string PartPresetClear = "PART_PresetClear";

    private ButtonBase? _triggerButton;
    private SharpPopup? _popup;
    private Calendar? _calendar;
    private ButtonBase? _presetToday;
    private ButtonBase? _presetWeek;
    private ButtonBase? _presetClear;
    private DateTime _lastClosedUtc;

    /// <summary>Identifies the <see cref="DateChanged"/> routed event.</summary>
    public static readonly RoutedEvent DateChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(DateChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(DatePicker));

    /// <summary>Identifies the <see cref="IsOpen"/> dependency property.</summary>
    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(
            nameof(IsOpen),
            typeof(bool),
            typeof(DatePicker),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>Identifies the <see cref="SelectionMode"/> dependency property.</summary>
    public static readonly DependencyProperty SelectionModeProperty =
        DependencyProperty.Register(
            nameof(SelectionMode),
            typeof(CalendarSelectionMode),
            typeof(DatePicker),
            new FrameworkPropertyMetadata(CalendarSelectionMode.Single, OnDatePropertyChanged));

    /// <summary>Identifies the <see cref="SelectedDate"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedDateProperty =
        DependencyProperty.Register(
            nameof(SelectedDate),
            typeof(DateTime?),
            typeof(DatePicker),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnDatePropertyChanged));

    /// <summary>Identifies the <see cref="SelectedRangeStart"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedRangeStartProperty =
        DependencyProperty.Register(
            nameof(SelectedRangeStart),
            typeof(DateTime?),
            typeof(DatePicker),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnDatePropertyChanged));

    /// <summary>Identifies the <see cref="SelectedRangeEnd"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedRangeEndProperty =
        DependencyProperty.Register(
            nameof(SelectedRangeEnd),
            typeof(DateTime?),
            typeof(DatePicker),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnDatePropertyChanged));

    /// <summary>Identifies the <see cref="Placeholder"/> dependency property.</summary>
    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(
            nameof(Placeholder),
            typeof(string),
            typeof(DatePicker),
            new FrameworkPropertyMetadata("Pick a date"));

    /// <summary>Identifies the <see cref="DateFormat"/> dependency property.</summary>
    public static readonly DependencyProperty DateFormatProperty =
        DependencyProperty.Register(
            nameof(DateFormat),
            typeof(string),
            typeof(DatePicker),
            new FrameworkPropertyMetadata("MMM dd, yyyy", OnDatePropertyChanged));

    /// <summary>Identifies the <see cref="ShowPresets"/> dependency property.</summary>
    public static readonly DependencyProperty ShowPresetsProperty =
        DependencyProperty.Register(
            nameof(ShowPresets),
            typeof(bool),
            typeof(DatePicker),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="DisplayText"/> dependency property.</summary>
    public static readonly DependencyProperty DisplayTextProperty =
        DependencyProperty.Register(
            nameof(DisplayText),
            typeof(string),
            typeof(DatePicker),
            new FrameworkPropertyMetadata(null));

    static DatePicker()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(DatePicker),
            new FrameworkPropertyMetadata(typeof(DatePicker)));
        FocusableProperty.OverrideMetadata(
            typeof(DatePicker),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Occurs when the picked date or range changes.</summary>
    public event RoutedEventHandler DateChanged
    {
        add => AddHandler(DateChangedEvent, value);
        remove => RemoveHandler(DateChangedEvent, value);
    }

    /// <summary>Gets or sets whether the calendar popup is open.</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>Gets or sets Single or Range selection mode.</summary>
    public CalendarSelectionMode SelectionMode
    {
        get => (CalendarSelectionMode)GetValue(SelectionModeProperty);
        set => SetValue(SelectionModeProperty, value);
    }

    /// <summary>Gets or sets the selected date in Single mode.</summary>
    public DateTime? SelectedDate
    {
        get => (DateTime?)GetValue(SelectedDateProperty);
        set => SetValue(SelectedDateProperty, value);
    }

    /// <summary>Gets or sets the range start date in Range mode.</summary>
    public DateTime? SelectedRangeStart
    {
        get => (DateTime?)GetValue(SelectedRangeStartProperty);
        set => SetValue(SelectedRangeStartProperty, value);
    }

    /// <summary>Gets or sets the range end date in Range mode.</summary>
    public DateTime? SelectedRangeEnd
    {
        get => (DateTime?)GetValue(SelectedRangeEndProperty);
        set => SetValue(SelectedRangeEndProperty, value);
    }

    /// <summary>Gets or sets the placeholder text when no date is picked.</summary>
    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>Gets or sets the display date format string (default "MMM dd, yyyy").</summary>
    public string DateFormat
    {
        get => (string)GetValue(DateFormatProperty);
        set => SetValue(DateFormatProperty, value);
    }

    /// <summary>Gets or sets whether the quick preset bar (Today / +7d / Clear) is shown.</summary>
    public bool ShowPresets
    {
        get => (bool)GetValue(ShowPresetsProperty);
        set => SetValue(ShowPresetsProperty, value);
    }

    /// <summary>Gets the formatted date label displayed on the trigger button.</summary>
    public string? DisplayText
    {
        get => (string?)GetValue(DisplayTextProperty);
        private set => SetValue(DisplayTextProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_triggerButton is not null)
        {
            _triggerButton.Click -= OnTriggerClick;
        }

        if (_popup is not null)
        {
            _popup.Closed -= OnPopupClosed;
        }

        if (_calendar is not null)
        {
            _calendar.SelectionChanged -= OnCalendarSelectionChanged;
        }

        if (_presetToday is not null)
        {
            _presetToday.Click -= OnPresetTodayClick;
        }

        if (_presetWeek is not null)
        {
            _presetWeek.Click -= OnPresetWeekClick;
        }

        if (_presetClear is not null)
        {
            _presetClear.Click -= OnPresetClearClick;
        }

        base.OnApplyTemplate();

        _triggerButton = GetTemplateChild(PartTriggerButton) as ButtonBase;
        _popup = GetTemplateChild(PartPopup) as SharpPopup;
        _calendar = GetTemplateChild(PartCalendar) as Calendar;
        _presetToday = GetTemplateChild(PartPresetToday) as ButtonBase;
        _presetWeek = GetTemplateChild(PartPresetWeek) as ButtonBase;
        _presetClear = GetTemplateChild(PartPresetClear) as ButtonBase;

        if (_triggerButton is not null)
        {
            _triggerButton.Click += OnTriggerClick;
        }

        if (_popup is not null)
        {
            _popup.Closed += OnPopupClosed;
        }

        if (_calendar is not null)
        {
            _calendar.SelectionChanged += OnCalendarSelectionChanged;
        }

        if (_presetToday is not null)
        {
            _presetToday.Click += OnPresetTodayClick;
        }

        if (_presetWeek is not null)
        {
            _presetWeek.Click += OnPresetWeekClick;
        }

        if (_presetClear is not null)
        {
            _presetClear.Click += OnPresetClearClick;
        }

        UpdateDisplayText();
    }

    private void OnTriggerClick(object sender, RoutedEventArgs e)
    {
        if (!IsOpen && (DateTime.UtcNow - _lastClosedUtc).TotalMilliseconds < 180)
        {
            return;
        }

        IsOpen = !IsOpen;
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        _lastClosedUtc = DateTime.UtcNow;
    }

    private void OnCalendarSelectionChanged(object sender, RoutedEventArgs e)
    {
        UpdateDisplayText();
        RaiseEvent(new RoutedEventArgs(DateChangedEvent, this));

        if (SelectionMode == CalendarSelectionMode.Single ||
            (SelectionMode == CalendarSelectionMode.Range && SelectedRangeStart.HasValue && SelectedRangeEnd.HasValue))
        {
            IsOpen = false;
        }
    }

    private void OnPresetTodayClick(object sender, RoutedEventArgs e)
    {
        DateTime today = DateTime.Today;
        if (SelectionMode == CalendarSelectionMode.Range)
        {
            SelectedRangeStart = today;
            SelectedRangeEnd = today;
        }
        else
        {
            SelectedDate = today;
        }

        if (_calendar is not null)
        {
            _calendar.DisplayMonth = new DateTime(today.Year, today.Month, 1);
        }

        UpdateDisplayText();
        RaiseEvent(new RoutedEventArgs(DateChangedEvent, this));
        IsOpen = false;
    }

    private void OnPresetWeekClick(object sender, RoutedEventArgs e)
    {
        DateTime today = DateTime.Today;
        DateTime nextWeek = today.AddDays(7);
        if (SelectionMode == CalendarSelectionMode.Range)
        {
            SelectedRangeStart = today;
            SelectedRangeEnd = nextWeek;
        }
        else
        {
            SelectedDate = nextWeek;
        }

        if (_calendar is not null)
        {
            _calendar.DisplayMonth = new DateTime(nextWeek.Year, nextWeek.Month, 1);
        }

        UpdateDisplayText();
        RaiseEvent(new RoutedEventArgs(DateChangedEvent, this));
        IsOpen = false;
    }

    private void OnPresetClearClick(object sender, RoutedEventArgs e)
    {
        SelectedDate = null;
        SelectedRangeStart = null;
        SelectedRangeEnd = null;
        UpdateDisplayText();
        RaiseEvent(new RoutedEventArgs(DateChangedEvent, this));
        IsOpen = false;
    }

    private void UpdateDisplayText()
    {
        string fmt = string.IsNullOrWhiteSpace(DateFormat) ? "MMM dd, yyyy" : DateFormat;
        CultureInfo culture = CultureInfo.CurrentCulture;

        if (SelectionMode == CalendarSelectionMode.Range)
        {
            if (SelectedRangeStart.HasValue && SelectedRangeEnd.HasValue)
            {
                DisplayText = $"{SelectedRangeStart.Value.ToString(fmt, culture)} – {SelectedRangeEnd.Value.ToString(fmt, culture)}";
            }
            else if (SelectedRangeStart.HasValue)
            {
                DisplayText = $"{SelectedRangeStart.Value.ToString(fmt, culture)} – ...";
            }
            else
            {
                DisplayText = null;
            }
        }
        else
        {
            DisplayText = SelectedDate?.ToString(fmt, culture);
        }
    }

    private static void OnDatePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DatePicker picker)
        {
            picker.UpdateDisplayText();
        }
    }
}
