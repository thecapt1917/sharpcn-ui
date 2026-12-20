using System.Windows;
using System.Windows.Controls;

namespace SharpCN.Controls;

/// <summary>
/// Size presets for <see cref="Kbd"/> keycap badges.
/// </summary>
public enum KbdSize
{
    /// <summary>Compact keycap for menus, tooltips, and dense bars.</summary>
    Sm,
    /// <summary>Standard keycap size.</summary>
    Default
}

/// <summary>
/// Displays one or more keyboard shortcut keycaps (for example <c>"Ctrl+K"</c> or <c>"Ctrl+Shift+P"</c>)
/// split automatically into tactile monospace badges.
/// </summary>
public class Kbd : Control
{
    private static readonly IReadOnlyList<string> EmptyTokens = [];

    /// <summary>Identifies the <see cref="Keys"/> dependency property.</summary>
    public static readonly DependencyProperty KeysProperty =
        DependencyProperty.Register(
            nameof(Keys),
            typeof(string),
            typeof(Kbd),
            new FrameworkPropertyMetadata(string.Empty, OnKeysOrSeparatorChanged));

    /// <summary>Identifies the <see cref="Separator"/> dependency property.</summary>
    public static readonly DependencyProperty SeparatorProperty =
        DependencyProperty.Register(
            nameof(Separator),
            typeof(string),
            typeof(Kbd),
            new FrameworkPropertyMetadata("+", OnKeysOrSeparatorChanged));

    /// <summary>Identifies the <see cref="Size"/> dependency property.</summary>
    public static readonly DependencyProperty SizeProperty =
        DependencyProperty.Register(
            nameof(Size),
            typeof(KbdSize),
            typeof(Kbd),
            new FrameworkPropertyMetadata(KbdSize.Default));

    private static readonly DependencyPropertyKey KeyTokensPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(KeyTokens),
            typeof(IReadOnlyList<string>),
            typeof(Kbd),
            new FrameworkPropertyMetadata(EmptyTokens));

    /// <summary>Identifies the <see cref="KeyTokens"/> read-only dependency property.</summary>
    public static readonly DependencyProperty KeyTokensProperty = KeyTokensPropertyKey.DependencyProperty;

    static Kbd()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Kbd),
            new FrameworkPropertyMetadata(typeof(Kbd)));
        FocusableProperty.OverrideMetadata(
            typeof(Kbd),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Gets or sets the shortcut string (e.g. <c>"Ctrl+K"</c>).</summary>
    public string Keys
    {
        get => (string)GetValue(KeysProperty);
        set => SetValue(KeysProperty, value);
    }

    /// <summary>Gets or sets the delimiter used to split <see cref="Keys"/> (default <c>"+"</c>).</summary>
    public string Separator
    {
        get => (string)GetValue(SeparatorProperty);
        set => SetValue(SeparatorProperty, value);
    }

    /// <summary>Gets or sets the visual size preset.</summary>
    public KbdSize Size
    {
        get => (KbdSize)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>Gets the parsed list of individual keycap labels.</summary>
    public IReadOnlyList<string> KeyTokens
    {
        get => (IReadOnlyList<string>)GetValue(KeyTokensProperty);
        private set => SetValue(KeyTokensPropertyKey, value);
    }

    private static void OnKeysOrSeparatorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Kbd kbd)
        {
            kbd.ParseTokens();
        }
    }

    private void ParseTokens()
    {
        string raw = Keys ?? string.Empty;
        if (string.IsNullOrWhiteSpace(raw))
        {
            KeyTokens = EmptyTokens;
            return;
        }

        string sep = Separator;
        if (string.IsNullOrEmpty(sep))
        {
            KeyTokens = [raw.Trim()];
            return;
        }

        string[] parts = raw.Split(sep, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        KeyTokens = parts.Length == 0 ? EmptyTokens : parts;
    }
}
