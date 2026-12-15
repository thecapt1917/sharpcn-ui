using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SharpCN.Icons;

namespace SharpCN.Controls;

/// <summary>
/// A segmented one-time-passcode (OTP) input control with per-slot display, auto-advance,
/// backspace navigation, and clipboard paste sanitization.
/// </summary>
[TemplatePart(Name = PartSlotsPanel, Type = typeof(Panel))]
public class InputOTP : Control
{
    private const string PartSlotsPanel = "PART_SlotsPanel";
    private Panel? _slotsPanel;
    private readonly List<TextBox> _slotBoxes = [];
    private bool _syncing;

    /// <summary>Identifies the <see cref="Completed"/> routed event.</summary>
    public static readonly RoutedEvent CompletedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(Completed),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(InputOTP));

    /// <summary>Identifies the <see cref="Value"/> dependency property.</summary>
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            nameof(Value),
            typeof(string),
            typeof(InputOTP),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

    /// <summary>Identifies the <see cref="MaxLength"/> dependency property.</summary>
    public static readonly DependencyProperty MaxLengthProperty =
        DependencyProperty.Register(
            nameof(MaxLength),
            typeof(int),
            typeof(InputOTP),
            new FrameworkPropertyMetadata(6, OnStructureChanged));

    /// <summary>Identifies the <see cref="GroupSize"/> dependency property.</summary>
    public static readonly DependencyProperty GroupSizeProperty =
        DependencyProperty.Register(
            nameof(GroupSize),
            typeof(int),
            typeof(InputOTP),
            new FrameworkPropertyMetadata(3, OnStructureChanged));

    /// <summary>Identifies the <see cref="DigitsOnly"/> dependency property.</summary>
    public static readonly DependencyProperty DigitsOnlyProperty =
        DependencyProperty.Register(
            nameof(DigitsOnly),
            typeof(bool),
            typeof(InputOTP),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="SlotStyle"/> dependency property.</summary>
    public static readonly DependencyProperty SlotStyleProperty =
        DependencyProperty.Register(
            nameof(SlotStyle),
            typeof(Style),
            typeof(InputOTP),
            new FrameworkPropertyMetadata(null, OnStructureChanged));

    static InputOTP()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(InputOTP),
            new FrameworkPropertyMetadata(typeof(InputOTP)));
        FocusableProperty.OverrideMetadata(
            typeof(InputOTP),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Occurs when all OTP slots are filled.</summary>
    public event RoutedEventHandler Completed
    {
        add => AddHandler(CompletedEvent, value);
        remove => RemoveHandler(CompletedEvent, value);
    }

    /// <summary>Gets or sets the current OTP string value.</summary>
    public string Value
    {
        get => (string)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>Gets or sets the total number of character slots (default 6).</summary>
    public int MaxLength
    {
        get => (int)GetValue(MaxLengthProperty);
        set => SetValue(MaxLengthProperty, value);
    }

    /// <summary>Gets or sets how many slots appear before a visual dash separator (0 = no separator, default 3).</summary>
    public int GroupSize
    {
        get => (int)GetValue(GroupSizeProperty);
        set => SetValue(GroupSizeProperty, value);
    }

    /// <summary>Gets or sets whether only ASCII digits 0-9 are accepted (default true).</summary>
    public bool DigitsOnly
    {
        get => (bool)GetValue(DigitsOnlyProperty);
        set => SetValue(DigitsOnlyProperty, value);
    }

    /// <summary>Gets or sets the <see cref="Style"/> applied to each individual OTP slot <see cref="TextBox"/>.</summary>
    public Style? SlotStyle
    {
        get => (Style?)GetValue(SlotStyleProperty);
        set => SetValue(SlotStyleProperty, value);
    }

    /// <summary>
    /// Sanitizes raw input or pasted text according to <paramref name="digitsOnly"/> and <paramref name="maxLength"/>.
    /// </summary>
    public static string SanitizeInput(string? raw, int maxLength, bool digitsOnly)
    {
        if (string.IsNullOrEmpty(raw) || maxLength <= 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder(Math.Min(raw.Length, maxLength));
        foreach (char c in raw)
        {
            if (sb.Length >= maxLength)
            {
                break;
            }

            if (digitsOnly ? char.IsAsciiDigit(c) : char.IsLetterOrDigit(c))
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    /// <summary>Applies a pasted string starting at <paramref name="startIndex"/>.</summary>
    public void ApplyPaste(string? pastedText, int startIndex = 0)
    {
        int len = Math.Max(1, MaxLength);
        string clean = SanitizeInput(pastedText, len, DigitsOnly);
        if (string.IsNullOrEmpty(clean))
        {
            return;
        }

        char[] chars = new char[len];
        string current = Value ?? string.Empty;
        for (int i = 0; i < Math.Min(current.Length, len); i++)
        {
            chars[i] = current[i];
        }

        int pos = Math.Clamp(startIndex, 0, len - 1);
        for (int i = 0; i < clean.Length && pos + i < len; i++)
        {
            chars[pos + i] = clean[i];
        }

        var sb = new StringBuilder(len);
        for (int i = 0; i < len; i++)
        {
            if (chars[i] != '\0')
            {
                sb.Append(chars[i]);
            }
        }

        Value = sb.ToString();
        int nextFocus = Math.Min(pos + clean.Length, len - 1);
        if (nextFocus >= 0 && nextFocus < _slotBoxes.Count)
        {
            _slotBoxes[nextFocus].Focus();
            _slotBoxes[nextFocus].SelectAll();
        }
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _slotsPanel = GetTemplateChild(PartSlotsPanel) as Panel;
        RebuildSlots();
    }

    private void RebuildSlots()
    {
        if (_slotsPanel is null)
        {
            return;
        }

        _slotsPanel.Children.Clear();
        _slotBoxes.Clear();

        int count = Math.Clamp(MaxLength, 1, 12);
        int group = GroupSize;

        for (int i = 0; i < count; i++)
        {
            if (group > 0 && i > 0 && i % group == 0)
            {
                var sep = new Icon
                {
                    Kind = SharpIconKind.Minus,
                    Size = 14,
                    Margin = new Thickness(6, 0, 6, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                sep.SetResourceReference(ForegroundProperty, Theming.ThemeResourceKeys.BrushMutedForeground);
                _slotsPanel.Children.Add(sep);
            }

            int slotIndex = i;
            var box = new TextBox
            {
                Width = 38,
                Height = 40,
                MaxLength = 1,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(2, 0, 2, 0)
            };
            if (SlotStyle is not null)
            {
                box.Style = SlotStyle;
            }
            box.PreviewTextInput += (_, args) => OnSlotPreviewTextInput(slotIndex, args);
            box.PreviewKeyDown += (_, args) => OnSlotPreviewKeyDown(slotIndex, args);
            box.GotKeyboardFocus += (_, _) => box.SelectAll();
            DataObject.AddPastingHandler(box, (_, args) =>
            {
                if (args.DataObject.GetDataPresent(typeof(string)))
                {
                    string? text = args.DataObject.GetData(typeof(string)) as string;
                    ApplyPaste(text, slotIndex);
                }

                args.CancelCommand();
            });

            _slotBoxes.Add(box);
            _slotsPanel.Children.Add(box);
        }

        SyncBoxesFromValue();
    }

    private void OnSlotPreviewTextInput(int index, TextCompositionEventArgs e)
    {
        string clean = SanitizeInput(e.Text, 1, DigitsOnly);
        e.Handled = true;
        if (clean.Length == 0)
        {
            return;
        }

        _slotBoxes[index].Text = clean;
        UpdateValueFromBoxes();

        if (index + 1 < _slotBoxes.Count)
        {
            _slotBoxes[index + 1].Focus();
            _slotBoxes[index + 1].SelectAll();
        }
    }

    private void OnSlotPreviewKeyDown(int index, KeyEventArgs e)
    {
        if (e.Key == Key.Back)
        {
            e.Handled = true;
            if (!string.IsNullOrEmpty(_slotBoxes[index].Text))
            {
                _slotBoxes[index].Text = string.Empty;
                UpdateValueFromBoxes();
            }
            else if (index > 0)
            {
                _slotBoxes[index - 1].Text = string.Empty;
                _slotBoxes[index - 1].Focus();
                UpdateValueFromBoxes();
            }
        }
        else if (e.Key == Key.Left && index > 0)
        {
            e.Handled = true;
            _slotBoxes[index - 1].Focus();
            _slotBoxes[index - 1].SelectAll();
        }
        else if (e.Key == Key.Right && index + 1 < _slotBoxes.Count)
        {
            e.Handled = true;
            _slotBoxes[index + 1].Focus();
            _slotBoxes[index + 1].SelectAll();
        }
        else if (e.Key == Key.Delete)
        {
            e.Handled = true;
            if (!string.IsNullOrEmpty(_slotBoxes[index].Text))
            {
                _slotBoxes[index].Text = string.Empty;
                UpdateValueFromBoxes();
            }
        }
        else if (e.Key == Key.Space)
        {
            e.Handled = true;
        }
    }

    private void UpdateValueFromBoxes()
    {
        if (_syncing)
        {
            return;
        }

        _syncing = true;
        try
        {
            var sb = new StringBuilder(_slotBoxes.Count);
            foreach (TextBox box in _slotBoxes)
            {
                if (!string.IsNullOrEmpty(box.Text))
                {
                    sb.Append(box.Text[0]);
                }
            }

            string next = sb.ToString();
            Value = next;
            if (next.Length == Math.Clamp(MaxLength, 1, 12))
            {
                RaiseEvent(new RoutedEventArgs(CompletedEvent, this));
            }
        }
        finally
        {
            _syncing = false;
        }
    }

    private void SyncBoxesFromValue()
    {
        if (_syncing)
        {
            return;
        }

        _syncing = true;
        try
        {
            string val = SanitizeInput(Value, Math.Clamp(MaxLength, 1, 12), DigitsOnly);
            for (int i = 0; i < _slotBoxes.Count; i++)
            {
                _slotBoxes[i].Text = i < val.Length ? val[i].ToString() : string.Empty;
            }
        }
        finally
        {
            _syncing = false;
        }
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is InputOTP otp && !otp._syncing)
        {
            otp.SyncBoxesFromValue();
            string val = e.NewValue as string ?? string.Empty;
            if (val.Length == Math.Clamp(otp.MaxLength, 1, 12))
            {
                otp.RaiseEvent(new RoutedEventArgs(CompletedEvent, otp));
            }
        }
    }

    private static void OnStructureChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is InputOTP otp)
        {
            otp.RebuildSlots();
        }
    }
}
