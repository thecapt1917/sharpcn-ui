using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace SharpCN.Controls;

/// <summary>
/// A shadcn/ui styled single-line text input supporting placeholders, validation state,
/// leading/trailing slots, and optional password masking with a reveal toggle.
/// </summary>
[TemplatePart(Name = PartPasswordBox, Type = typeof(PasswordBox))]
[TemplatePart(Name = PartPasswordToggle, Type = typeof(ToggleButton))]
public class Input : TextBox
{
    private const string PartPasswordBox = "PART_PasswordBox";
    private const string PartPasswordToggle = "PART_PasswordToggle";

    private PasswordBox? _passwordBox;
    private bool _isSyncingPassword;

    /// <summary>Identifies the <see cref="Placeholder"/> dependency property.</summary>
    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(
            nameof(Placeholder),
            typeof(string),
            typeof(Input),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IsInvalid"/> dependency property.</summary>
    public static readonly DependencyProperty IsInvalidProperty =
        DependencyProperty.Register(
            nameof(IsInvalid),
            typeof(bool),
            typeof(Input),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="LeadingContent"/> dependency property.</summary>
    public static readonly DependencyProperty LeadingContentProperty =
        DependencyProperty.Register(
            nameof(LeadingContent),
            typeof(object),
            typeof(Input),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="TrailingContent"/> dependency property.</summary>
    public static readonly DependencyProperty TrailingContentProperty =
        DependencyProperty.Register(
            nameof(TrailingContent),
            typeof(object),
            typeof(Input),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IsPassword"/> dependency property.</summary>
    public static readonly DependencyProperty IsPasswordProperty =
        DependencyProperty.Register(
            nameof(IsPassword),
            typeof(bool),
            typeof(Input),
            new FrameworkPropertyMetadata(false, OnPasswordStateChanged));

    /// <summary>Identifies the <see cref="IsPasswordRevealed"/> dependency property.</summary>
    public static readonly DependencyProperty IsPasswordRevealedProperty =
        DependencyProperty.Register(
            nameof(IsPasswordRevealed),
            typeof(bool),
            typeof(Input),
            new FrameworkPropertyMetadata(false, OnPasswordStateChanged));

    /// <summary>Identifies the <see cref="ShowPasswordToggle"/> dependency property.</summary>
    public static readonly DependencyProperty ShowPasswordToggleProperty =
        DependencyProperty.Register(
            nameof(ShowPasswordToggle),
            typeof(bool),
            typeof(Input),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="ShowCapsLockIndicator"/> dependency property.</summary>
    public static readonly DependencyProperty ShowCapsLockIndicatorProperty =
        DependencyProperty.Register(
            nameof(ShowCapsLockIndicator),
            typeof(bool),
            typeof(Input),
            new FrameworkPropertyMetadata(true));

    private static readonly DependencyPropertyKey IsCapsLockActivePropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(IsCapsLockActive),
            typeof(bool),
            typeof(Input),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="IsCapsLockActive"/> dependency property.</summary>
    public static readonly DependencyProperty IsCapsLockActiveProperty = IsCapsLockActivePropertyKey.DependencyProperty;

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(Input),
            new FrameworkPropertyMetadata(new CornerRadius(8)));

    static Input()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Input),
            new FrameworkPropertyMetadata(typeof(Input)));
    }

    /// <summary>Gets or sets placeholder text shown when the input is empty.</summary>
    public string? Placeholder
    {
        get => (string?)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>Gets or sets whether the input displays an invalid/error border and focus ring.</summary>
    public bool IsInvalid
    {
        get => (bool)GetValue(IsInvalidProperty);
        set => SetValue(IsInvalidProperty, value);
    }

    /// <summary>Gets or sets optional leading content (icon or prefix) inside the input border.</summary>
    public object? LeadingContent
    {
        get => GetValue(LeadingContentProperty);
        set => SetValue(LeadingContentProperty, value);
    }

    /// <summary>Gets or sets optional trailing content (icon, badge, or suffix) inside the input border.</summary>
    public object? TrailingContent
    {
        get => GetValue(TrailingContentProperty);
        set => SetValue(TrailingContentProperty, value);
    }

    /// <summary>Gets or sets whether the input operates in masked password mode.</summary>
    public bool IsPassword
    {
        get => (bool)GetValue(IsPasswordProperty);
        set => SetValue(IsPasswordProperty, value);
    }

    /// <summary>Gets or sets whether the password text is temporarily revealed in plain text.</summary>
    public bool IsPasswordRevealed
    {
        get => (bool)GetValue(IsPasswordRevealedProperty);
        set => SetValue(IsPasswordRevealedProperty, value);
    }

    /// <summary>Gets or sets whether the eye reveal toggle button is shown when <see cref="IsPassword"/> is true.</summary>
    public bool ShowPasswordToggle
    {
        get => (bool)GetValue(ShowPasswordToggleProperty);
        set => SetValue(ShowPasswordToggleProperty, value);
    }

    /// <summary>Gets or sets whether a subtle Caps Lock warning badge is shown in password mode when Caps Lock is active.</summary>
    public bool ShowCapsLockIndicator
    {
        get => (bool)GetValue(ShowCapsLockIndicatorProperty);
        set => SetValue(ShowCapsLockIndicatorProperty, value);
    }

    /// <summary>Gets whether Caps Lock is currently active while this input has keyboard focus.</summary>
    public bool IsCapsLockActive
    {
        get => (bool)GetValue(IsCapsLockActiveProperty);
        private set => SetValue(IsCapsLockActivePropertyKey, value);
    }

    /// <summary>Gets or sets the corner radius of the input border.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_passwordBox is not null)
        {
            _passwordBox.PasswordChanged -= OnPasswordBoxPasswordChanged;
        }

        base.OnApplyTemplate();

        _passwordBox = GetTemplateChild(PartPasswordBox) as PasswordBox;
        if (_passwordBox is not null)
        {
            _passwordBox.PasswordChanged += OnPasswordBoxPasswordChanged;
            SyncTextToPasswordBox();
        }
    }

    /// <inheritdoc />
    protected override void OnTextChanged(TextChangedEventArgs e)
    {
        base.OnTextChanged(e);
        SyncTextToPasswordBox();
    }

    /// <inheritdoc />
    protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsKeyboardFocusWithinChanged(e);
        UpdateCapsLockState();
    }

    /// <inheritdoc />
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        UpdateCapsLockState();
    }

    /// <inheritdoc />
    protected override void OnPreviewKeyUp(KeyEventArgs e)
    {
        base.OnPreviewKeyUp(e);
        UpdateCapsLockState();
    }

    private void UpdateCapsLockState()
    {
        IsCapsLockActive = IsPassword &&
                           ShowCapsLockIndicator &&
                           IsKeyboardFocusWithin &&
                           Keyboard.IsKeyToggled(Key.CapsLock);
    }

    private static void OnPasswordStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Input input)
        {
            input.SyncTextToPasswordBox();
            input.UpdateCapsLockState();
        }
    }

    private void OnPasswordBoxPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (_isSyncingPassword || _passwordBox is null)
        {
            return;
        }

        _isSyncingPassword = true;
        try
        {
            if (Text != _passwordBox.Password)
            {
                Text = _passwordBox.Password;
            }
        }
        finally
        {
            _isSyncingPassword = false;
        }
    }

    private void SyncTextToPasswordBox()
    {
        if (_isSyncingPassword || _passwordBox is null)
        {
            return;
        }

        _isSyncingPassword = true;
        try
        {
            string current = Text ?? string.Empty;
            if (_passwordBox.Password != current)
            {
                _passwordBox.Password = current;
            }
        }
        finally
        {
            _isSyncingPassword = false;
        }
    }
}
