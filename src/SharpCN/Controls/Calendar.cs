using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using SharpCN.Theming;

namespace SharpCN.Controls;

/// <summary>
/// Selection mode for <see cref="Calendar"/> and <see cref="DatePicker"/>.
/// </summary>
public enum CalendarSelectionMode
{
    /// <summary>Select a single date (default).</summary>
    Single,
    /// <summary>Toggle multiple discrete dates.</summary>
    Multiple,
    /// <summary>Select a continuous start-to-end date range.</summary>
    Range
}

/// <summary>
/// A shadcn-style calendar built from scratch for .NET 10 WPF supporting Single, Multiple,
/// and Range selection, min/max bounds, disabled predicates, and culture localization.
/// </summary>
[TemplatePart(Name = PartMonthLabel, Type = typeof(TextBlock))]
[TemplatePart(Name = PartPrevButton, Type = typeof(ButtonBase))]
[TemplatePart(Name = PartNextButton, Type = typeof(ButtonBase))]
[TemplatePart(Name = PartWeekdayGrid, Type = typeof(UniformGrid))]
[TemplatePart(Name = PartDaysGrid, Type = typeof(UniformGrid))]
public class Calendar : Control
{
    private const string PartMonthLabel = "PART_MonthLabel";
    private const string PartPrevButton = "PART_PrevButton";
    private const string PartNextButton = "PART_NextButton";
    private const string PartWeekdayGrid = "PART_WeekdayGrid";
    private const string PartDaysGrid = "PART_DaysGrid";

    private TextBlock? _monthLabel;
    private ButtonBase? _prevButton;
    private ButtonBase? _nextButton;
    private UniformGrid? _weekdayGrid;
    private UniformGrid? _daysGrid;

    /// <summary>Identifies the <see cref="SelectionChanged"/> routed event.</summary>
    public static readonly RoutedEvent SelectionChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(SelectionChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(Calendar));

    /// <summary>Identifies the <see cref="SelectionMode"/> dependency property.</summary>
    public static readonly DependencyProperty SelectionModeProperty =
        DependencyProperty.Register(
            nameof(SelectionMode),
            typeof(CalendarSelectionMode),
            typeof(Calendar),
            new FrameworkPropertyMetadata(CalendarSelectionMode.Single, OnVisualStateChanged));

    /// <summary>Identifies the <see cref="DisplayMonth"/> dependency property.</summary>
    public static readonly DependencyProperty DisplayMonthProperty =
        DependencyProperty.Register(
            nameof(DisplayMonth),
            typeof(DateTime),
            typeof(Calendar),
            new FrameworkPropertyMetadata(new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1), OnVisualStateChanged));

    /// <summary>Identifies the <see cref="SelectedDate"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedDateProperty =
        DependencyProperty.Register(
            nameof(SelectedDate),
            typeof(DateTime?),
            typeof(Calendar),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnVisualStateChanged));

    /// <summary>Identifies the <see cref="SelectedRangeStart"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedRangeStartProperty =
        DependencyProperty.Register(
            nameof(SelectedRangeStart),
            typeof(DateTime?),
            typeof(Calendar),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnVisualStateChanged));

    /// <summary>Identifies the <see cref="SelectedRangeEnd"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedRangeEndProperty =
        DependencyProperty.Register(
            nameof(SelectedRangeEnd),
            typeof(DateTime?),
            typeof(Calendar),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnVisualStateChanged));

    /// <summary>Identifies the <see cref="MinDate"/> dependency property.</summary>
    public static readonly DependencyProperty MinDateProperty =
        DependencyProperty.Register(
            nameof(MinDate),
            typeof(DateTime?),
            typeof(Calendar),
            new FrameworkPropertyMetadata(null, OnVisualStateChanged));

    /// <summary>Identifies the <see cref="MaxDate"/> dependency property.</summary>
    public static readonly DependencyProperty MaxDateProperty =
        DependencyProperty.Register(
            nameof(MaxDate),
            typeof(DateTime?),
            typeof(Calendar),
            new FrameworkPropertyMetadata(null, OnVisualStateChanged));

    /// <summary>Identifies the <see cref="FirstDayOfWeek"/> dependency property.</summary>
    public static readonly DependencyProperty FirstDayOfWeekProperty =
        DependencyProperty.Register(
            nameof(FirstDayOfWeek),
            typeof(DayOfWeek),
            typeof(Calendar),
            new FrameworkPropertyMetadata(DayOfWeek.Sunday, OnVisualStateChanged));

    /// <summary>Identifies the <see cref="Culture"/> dependency property.</summary>
    public static readonly DependencyProperty CultureProperty =
        DependencyProperty.Register(
            nameof(Culture),
            typeof(CultureInfo),
            typeof(Calendar),
            new FrameworkPropertyMetadata(CultureInfo.CurrentCulture, OnVisualStateChanged));

    static Calendar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Calendar),
            new FrameworkPropertyMetadata(typeof(Calendar)));
        FocusableProperty.OverrideMetadata(
            typeof(Calendar),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Initializes a new instance of <see cref="Calendar"/>.</summary>
    public Calendar()
    {
        SelectedDates = [];
        SelectedDates.CollectionChanged += OnSelectedDatesChanged;
    }

    private void OnSelectedDatesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (SelectionMode == CalendarSelectionMode.Multiple)
        {
            RebuildDays();
            RaiseEvent(new RoutedEventArgs(SelectionChangedEvent, this));
        }
    }

    /// <summary>Occurs when the selected date, dates, or range changes.</summary>
    public event RoutedEventHandler SelectionChanged
    {
        add => AddHandler(SelectionChangedEvent, value);
        remove => RemoveHandler(SelectionChangedEvent, value);
    }

    /// <summary>Gets or sets Single, Multiple, or Range selection mode.</summary>
    public CalendarSelectionMode SelectionMode
    {
        get => (CalendarSelectionMode)GetValue(SelectionModeProperty);
        set => SetValue(SelectionModeProperty, value);
    }

    /// <summary>Gets or sets the month currently displayed by the calendar.</summary>
    public DateTime DisplayMonth
    {
        get => (DateTime)GetValue(DisplayMonthProperty);
        set => SetValue(DisplayMonthProperty, new DateTime(value.Year, value.Month, 1));
    }

    /// <summary>Gets or sets the selected date in Single mode.</summary>
    public DateTime? SelectedDate
    {
        get => (DateTime?)GetValue(SelectedDateProperty);
        set => SetValue(SelectedDateProperty, value?.Date);
    }

    /// <summary>Gets the collection of selected dates in Multiple mode.</summary>
    public ObservableCollection<DateTime> SelectedDates { get; }

    /// <summary>Gets or sets the start date in Range mode.</summary>
    public DateTime? SelectedRangeStart
    {
        get => (DateTime?)GetValue(SelectedRangeStartProperty);
        set => SetValue(SelectedRangeStartProperty, value?.Date);
    }

    /// <summary>Gets or sets the end date in Range mode.</summary>
    public DateTime? SelectedRangeEnd
    {
        get => (DateTime?)GetValue(SelectedRangeEndProperty);
        set => SetValue(SelectedRangeEndProperty, value?.Date);
    }

    /// <summary>Gets or sets the minimum selectable date.</summary>
    public DateTime? MinDate
    {
        get => (DateTime?)GetValue(MinDateProperty);
        set => SetValue(MinDateProperty, value?.Date);
    }

    /// <summary>Gets or sets the maximum selectable date.</summary>
    public DateTime? MaxDate
    {
        get => (DateTime?)GetValue(MaxDateProperty);
        set => SetValue(MaxDateProperty, value?.Date);
    }

    /// <summary>Gets or sets the first day of the week column (default Sunday).</summary>
    public DayOfWeek FirstDayOfWeek
    {
        get => (DayOfWeek)GetValue(FirstDayOfWeekProperty);
        set => SetValue(FirstDayOfWeekProperty, value);
    }

    /// <summary>Gets or sets the culture used for month and weekday names.</summary>
    public CultureInfo Culture
    {
        get => (CultureInfo)GetValue(CultureProperty);
        set => SetValue(CultureProperty, value ?? CultureInfo.CurrentCulture);
    }

    /// <summary>Optional custom predicate that returns true for dates that should be disabled.</summary>
    public Func<DateTime, bool>? DisabledDatePredicate { get; set; }

    /// <summary>
    /// Computes the 42 calendar grid dates (6 weeks × 7 days) for the given month and first day of week.
    /// </summary>
    public static IReadOnlyList<DateTime> BuildMonthGrid(DateTime month, DayOfWeek firstDayOfWeek = DayOfWeek.Sunday)
    {
        var firstOfMonth = new DateTime(month.Year, month.Month, 1);
        int offset = ((int)firstOfMonth.DayOfWeek - (int)firstDayOfWeek + 7) % 7;
        DateTime gridStart = firstOfMonth.AddDays(-offset);

        var dates = new DateTime[42];
        for (int i = 0; i < 42; i++)
        {
            dates[i] = gridStart.AddDays(i);
        }

        return dates;
    }

    /// <summary>Returns true if <paramref name="date"/> is disabled by min/max bounds or predicate.</summary>
    public bool IsDateDisabled(DateTime date)
    {
        DateTime d = date.Date;
        if (MinDate.HasValue && d < MinDate.Value.Date)
        {
            return true;
        }

        if (MaxDate.HasValue && d > MaxDate.Value.Date)
        {
            return true;
        }

        return DisabledDatePredicate?.Invoke(d) == true;
    }

    /// <summary>Handles selecting a date according to the active <see cref="SelectionMode"/>.</summary>
    public void SelectDate(DateTime date)
    {
        DateTime d = date.Date;
        if (IsDateDisabled(d))
        {
            return;
        }

        switch (SelectionMode)
        {
            case CalendarSelectionMode.Single:
                SelectedDate = d;
                break;

            case CalendarSelectionMode.Multiple:
                if (!SelectedDates.Remove(d))
                {
                    SelectedDates.Add(d);
                }
                break;

            // SelectionChanged is raised by OnSelectedDatesChanged for Multiple mode.

            case CalendarSelectionMode.Range:
                if (!SelectedRangeStart.HasValue || SelectedRangeEnd.HasValue)
                {
                    SelectedRangeStart = d;
                    SelectedRangeEnd = null;
                }
                else if (d < SelectedRangeStart.Value)
                {
                    SelectedRangeEnd = SelectedRangeStart;
                    SelectedRangeStart = d;
                }
                else
                {
                    SelectedRangeEnd = d;
                }
                break;
        }

        if (d.Year != DisplayMonth.Year || d.Month != DisplayMonth.Month)
        {
            DisplayMonth = new DateTime(d.Year, d.Month, 1);
        }

        if (SelectionMode == CalendarSelectionMode.Multiple)
        {
            // The SelectedDates handler already rebuilds the grid and raises SelectionChanged.
            return;
        }

        RebuildDays();
        RaiseEvent(new RoutedEventArgs(SelectionChangedEvent, this));
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_prevButton is not null)
        {
            _prevButton.Click -= OnPrevMonthClick;
        }

        if (_nextButton is not null)
        {
            _nextButton.Click -= OnNextMonthClick;
        }

        base.OnApplyTemplate();

        _monthLabel = GetTemplateChild(PartMonthLabel) as TextBlock;
        _prevButton = GetTemplateChild(PartPrevButton) as ButtonBase;
        _nextButton = GetTemplateChild(PartNextButton) as ButtonBase;
        _weekdayGrid = GetTemplateChild(PartWeekdayGrid) as UniformGrid;
        _daysGrid = GetTemplateChild(PartDaysGrid) as UniformGrid;

        if (_prevButton is not null)
        {
            _prevButton.Click += OnPrevMonthClick;
        }

        if (_nextButton is not null)
        {
            _nextButton.Click += OnNextMonthClick;
        }

        RebuildAll();
    }

    private void OnPrevMonthClick(object sender, RoutedEventArgs e)
    {
        DisplayMonth = DisplayMonth.AddMonths(-1);
    }

    private void OnNextMonthClick(object sender, RoutedEventArgs e)
    {
        DisplayMonth = DisplayMonth.AddMonths(1);
    }

    private void RebuildAll()
    {
        RebuildWeekdays();
        RebuildDays();
    }

    private void RebuildWeekdays()
    {
        if (_weekdayGrid is null)
        {
            return;
        }

        _weekdayGrid.Children.Clear();
        CultureInfo culture = Culture ?? CultureInfo.CurrentCulture;
        string[] shortest = culture.DateTimeFormat.ShortestDayNames;
        int start = (int)FirstDayOfWeek;

        for (int i = 0; i < 7; i++)
        {
            int idx = (start + i) % 7;
            var tb = new TextBlock
            {
                Text = shortest[idx],
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontSize = 11,
                FontWeight = FontWeights.Medium,
                Margin = new Thickness(0, 4, 0, 6)
            };
            tb.SetResourceReference(TextBlock.ForegroundProperty, ThemeResourceKeys.BrushMutedForeground);
            _weekdayGrid.Children.Add(tb);
        }
    }

    private void RebuildDays()
    {
        CultureInfo culture = Culture ?? CultureInfo.CurrentCulture;
        if (_monthLabel is not null)
        {
            _monthLabel.Text = DisplayMonth.ToString("MMMM yyyy", culture);
        }

        if (_daysGrid is null)
        {
            return;
        }

        _daysGrid.Children.Clear();
        IReadOnlyList<DateTime> cells = BuildMonthGrid(DisplayMonth, FirstDayOfWeek);
        DateTime today = DateTime.Today;

        foreach (DateTime cell in cells)
        {
            DateTime date = cell;
            bool isOutside = date.Month != DisplayMonth.Month;
            bool isDisabled = IsDateDisabled(date);
            bool isToday = date == today;
            bool isSelected = IsDateSelected(date);
            bool isInRange = IsDateInRange(date);

            var btn = new Button
            {
                Content = date.Day.ToString(culture),
                Size = ButtonSize.IconSm,
                Width = 32,
                Height = 32,
                Padding = new Thickness(0),
                Margin = new Thickness(1),
                IsEnabled = !isDisabled,
                Variant = isSelected
                    ? ButtonVariant.Default
                    : (isInRange || isToday ? ButtonVariant.Secondary : ButtonVariant.Ghost)
            };

            if (isOutside && !isSelected)
            {
                btn.Opacity = 0.45;
            }

            btn.Click += (_, _) => SelectDate(date);
            _daysGrid.Children.Add(btn);
        }
    }

    private bool IsDateSelected(DateTime date)
    {
        return SelectionMode switch
        {
            CalendarSelectionMode.Single => SelectedDate.HasValue && SelectedDate.Value.Date == date,
            CalendarSelectionMode.Multiple => SelectedDates.Contains(date),
            CalendarSelectionMode.Range =>
                (SelectedRangeStart.HasValue && SelectedRangeStart.Value.Date == date) ||
                (SelectedRangeEnd.HasValue && SelectedRangeEnd.Value.Date == date),
            _ => false
        };
    }

    private bool IsDateInRange(DateTime date)
    {
        if (SelectionMode != CalendarSelectionMode.Range || !SelectedRangeStart.HasValue || !SelectedRangeEnd.HasValue)
        {
            return false;
        }

        DateTime s = SelectedRangeStart.Value.Date;
        DateTime e = SelectedRangeEnd.Value.Date;
        return date > s && date < e;
    }

    private static void OnVisualStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Calendar cal)
        {
            cal.RebuildAll();
        }
    }
}
