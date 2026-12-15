using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace SharpCN.Controls;

/// <summary>
/// A desktop keyboard shortcut / hotkey recorder control for Settings screens.
/// Captures key combinations (such as <c>Ctrl+Shift+K</c>), supports Escape to cancel,
/// Backspace/Delete or button click to clear, and displays optional conflict warnings.
/// </summary>
[TemplatePart(Name = PartClearButton, Type = typeof(ButtonBase))]
public class ShortcutInput : Control
{
    private const string PartClearButton = "PART_ClearButton";
    private ButtonBase? _clearButton;

    /// <summary>Identifies the <see cref="Key"/> dependency property.</summary>
    public static readonly DependencyProperty KeyProperty =
        DependencyProperty.Register(
            nameof(Key),
            typeof(Key),
            typeof(ShortcutInput),
            new FrameworkPropertyMetadata(
                Key.None,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnShortcutPropertyChanged));

    /// <summary>Identifies the <see cref="Modifiers"/> dependency property.</summary>
    public static readonly DependencyProperty ModifiersProperty =
        DependencyProperty.Register(
            nameof(Modifiers),
            typeof(ModifierKeys),
            typeof(ShortcutInput),
            new FrameworkPropertyMetadata(
                ModifierKeys.None,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnShortcutPropertyChanged));

    /// <summary>Identifies the <see cref="Placeholder"/> dependency property.</summary>
    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(
            nameof(Placeholder),
            typeof(string),
            typeof(ShortcutInput),
            new FrameworkPropertyMetadata("Click to record shortcut..."));

    /// <summary>Identifies the <see cref="RequireModifier"/> dependency property.</summary>
    public static readonly DependencyProperty RequireModifierProperty =
        DependencyProperty.Register(
            nameof(RequireModifier),
            typeof(bool),
            typeof(ShortcutInput),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="AllowClear"/> dependency property.</summary>
    public static readonly DependencyProperty AllowClearProperty =
        DependencyProperty.Register(
            nameof(AllowClear),
            typeof(bool),
            typeof(ShortcutInput),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="ConflictWarning"/> dependency property.</summary>
    public static readonly DependencyProperty ConflictWarningProperty =
        DependencyProperty.Register(
            nameof(ConflictWarning),
            typeof(string),
            typeof(ShortcutInput),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ShortcutInput),
            new FrameworkPropertyMetadata(new CornerRadius(8)));

    private static readonly DependencyPropertyKey IsRecordingPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(IsRecording),
            typeof(bool),
            typeof(ShortcutInput),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="IsRecording"/> dependency property.</summary>
    public static readonly DependencyProperty IsRecordingProperty = IsRecordingPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey ShortcutTextPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(ShortcutText),
            typeof(string),
            typeof(ShortcutInput),
            new FrameworkPropertyMetadata(string.Empty));

    /// <summary>Identifies the <see cref="ShortcutText"/> dependency property.</summary>
    public static readonly DependencyProperty ShortcutTextProperty = ShortcutTextPropertyKey.DependencyProperty;

    /// <summary>Identifies the <see cref="ShortcutChanged"/> routed event.</summary>
    public static readonly RoutedEvent ShortcutChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(ShortcutChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(ShortcutInput));

    static ShortcutInput()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ShortcutInput),
            new FrameworkPropertyMetadata(typeof(ShortcutInput)));
        FocusableProperty.OverrideMetadata(
            typeof(ShortcutInput),
            new FrameworkPropertyMetadata(true));
    }

    /// <summary>Gets or sets the recorded primary key.</summary>
    public Key Key
    {
        get => (Key)GetValue(KeyProperty);
        set => SetValue(KeyProperty, value);
    }

    /// <summary>Gets or sets the recorded modifier keys.</summary>
    public ModifierKeys Modifiers
    {
        get => (ModifierKeys)GetValue(ModifiersProperty);
        set => SetValue(ModifiersProperty, value);
    }

    /// <summary>Gets or sets the placeholder text shown when no shortcut is recorded.</summary>
    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>Gets or sets whether a modifier key (Ctrl/Alt/Shift/Win) is required for non-function keys.</summary>
    public bool RequireModifier
    {
        get => (bool)GetValue(RequireModifierProperty);
        set => SetValue(RequireModifierProperty, value);
    }

    /// <summary>Gets or sets whether the trailing clear ('×') button is shown when a shortcut is set.</summary>
    public bool AllowClear
    {
        get => (bool)GetValue(AllowClearProperty);
        set => SetValue(AllowClearProperty, value);
    }

    /// <summary>Gets or sets an optional conflict warning message displayed beneath the recorder.</summary>
    public string? ConflictWarning
    {
        get => (string?)GetValue(ConflictWarningProperty);
        set => SetValue(ConflictWarningProperty, value);
    }

    /// <summary>Gets or sets the corner radius of the recorder border.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Gets whether the control is currently focused and listening for a keystroke.</summary>
    public bool IsRecording
    {
        get => (bool)GetValue(IsRecordingProperty);
        private set => SetValue(IsRecordingPropertyKey, value);
    }

    /// <summary>Gets the human-readable formatted shortcut string (for example <c>"Ctrl+Shift+K"</c>).</summary>
    public string ShortcutText
    {
        get => (string)GetValue(ShortcutTextProperty);
        private set => SetValue(ShortcutTextPropertyKey, value);
    }

    /// <summary>Occurs when <see cref="Key"/> or <see cref="Modifiers"/> changes.</summary>
    public event RoutedEventHandler ShortcutChanged
    {
        add => AddHandler(ShortcutChangedEvent, value);
        remove => RemoveHandler(ShortcutChangedEvent, value);
    }

    /// <summary>Returns <see langword="true"/> when <paramref name="key"/> is a standalone modifier key.</summary>
    public static bool IsModifierOnlyKey(Key key) =>
        key is Key.LeftCtrl or Key.RightCtrl
            or Key.LeftShift or Key.RightShift
            or Key.LeftAlt or Key.RightAlt
            or Key.LWin or Key.RWin
            or Key.System;

    /// <summary>Formats a <see cref="Key"/> and <see cref="ModifierKeys"/> combination into a crisp display label.</summary>
    public static string FormatShortcut(Key key, ModifierKeys modifiers)
    {
        if (key == Key.None)
        {
            return string.Empty;
        }

        var parts = new List<string>(4);
        if ((modifiers & ModifierKeys.Control) != 0) parts.Add("Ctrl");
        if ((modifiers & ModifierKeys.Alt) != 0) parts.Add("Alt");
        if ((modifiers & ModifierKeys.Shift) != 0) parts.Add("Shift");
        if ((modifiers & ModifierKeys.Windows) != 0) parts.Add("Win");
        parts.Add(FormatKeyName(key));
        return string.Join("+", parts);
    }

    /// <summary>Clears the recorded shortcut.</summary>
    public void ClearShortcut()
    {
        Modifiers = ModifierKeys.None;
        Key = Key.None;
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_clearButton is not null)
        {
            _clearButton.Click -= OnClearClick;
        }

        base.OnApplyTemplate();

        _clearButton = GetTemplateChild(PartClearButton) as ButtonBase;
        if (_clearButton is not null)
        {
            _clearButton.Click += OnClearClick;
        }

        ShortcutText = FormatShortcut(Key, Modifiers);
    }

    /// <inheritdoc />
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        Focus();
        IsRecording = true;
    }

    /// <inheritdoc />
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        IsRecording = true;
    }

    /// <inheritdoc />
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        IsRecording = false;
    }

    /// <inheritdoc />
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (!IsRecording)
        {
            return;
        }

        Key actualKey = e.Key == Key.System ? e.SystemKey : e.Key;
        if (IsModifierOnlyKey(actualKey))
        {
            e.Handled = true;
            return;
        }

        ModifierKeys mods = Keyboard.Modifiers;
        if (actualKey == Key.Escape && mods == ModifierKeys.None)
        {
            IsRecording = false;
            e.Handled = true;
            return;
        }

        if ((actualKey == Key.Back || actualKey == Key.Delete) && mods == ModifierKeys.None && AllowClear)
        {
            ClearShortcut();
            e.Handled = true;
            return;
        }

        bool isFunctionKey = actualKey >= Key.F1 && actualKey <= Key.F24;
        if (RequireModifier && mods == ModifierKeys.None && !isFunctionKey)
        {
            e.Handled = true;
            return;
        }

        Modifiers = mods;
        Key = actualKey;
        IsRecording = false;
        e.Handled = true;
    }

    private void OnClearClick(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        ClearShortcut();
    }

    private static void OnShortcutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ShortcutInput input)
        {
            input.ShortcutText = FormatShortcut(input.Key, input.Modifiers);
            input.RaiseEvent(new RoutedEventArgs(ShortcutChangedEvent, input));
        }
    }

    private static string FormatKeyName(Key key) => key switch
    {
        >= Key.D0 and <= Key.D9 => ((char)('0' + (key - Key.D0))).ToString(),
        >= Key.NumPad0 and <= Key.NumPad9 => $"Num{key - Key.NumPad0}",
        Key.OemPlus => "+",
        Key.OemMinus => "-",
        Key.OemComma => ",",
        Key.OemPeriod => ".",
        Key.OemQuestion => "/",
        Key.OemOpenBrackets => "[",
        Key.OemCloseBrackets => "]",
        Key.OemSemicolon => ";",
        Key.OemQuotes => "'",
        Key.OemTilde => "`",
        Key.Return => "Enter",
        Key.Back => "Backspace",
        Key.Capital => "CapsLock",
        _ => key.ToString()
    };
}
