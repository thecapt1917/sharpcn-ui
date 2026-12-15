using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SharpCN.Controls;

/// <summary>
/// A shadcn/ui styled multi-tag / chip input control supporting Enter or separator commit,
/// Backspace removal of the last tag, duplicate prevention, and max-tag limits.
/// </summary>
[TemplatePart(Name = PartInputBox, Type = typeof(TextBox))]
public class TagInput : Control
{
    private const string PartInputBox = "PART_InputBox";
    private TextBox? _inputBox;

    /// <summary>Identifies the <see cref="Placeholder"/> dependency property.</summary>
    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(
            nameof(Placeholder),
            typeof(string),
            typeof(TagInput),
            new FrameworkPropertyMetadata("Add tag..."));

    /// <summary>Identifies the <see cref="AllowDuplicates"/> dependency property.</summary>
    public static readonly DependencyProperty AllowDuplicatesProperty =
        DependencyProperty.Register(
            nameof(AllowDuplicates),
            typeof(bool),
            typeof(TagInput),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="MaxTags"/> dependency property.</summary>
    public static readonly DependencyProperty MaxTagsProperty =
        DependencyProperty.Register(
            nameof(MaxTags),
            typeof(int),
            typeof(TagInput),
            new FrameworkPropertyMetadata(0));

    /// <summary>Identifies the <see cref="Separators"/> dependency property.</summary>
    public static readonly DependencyProperty SeparatorsProperty =
        DependencyProperty.Register(
            nameof(Separators),
            typeof(string),
            typeof(TagInput),
            new FrameworkPropertyMetadata(","));

    /// <summary>Identifies the <see cref="IsInvalid"/> dependency property.</summary>
    public static readonly DependencyProperty IsInvalidProperty =
        DependencyProperty.Register(
            nameof(IsInvalid),
            typeof(bool),
            typeof(TagInput),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(TagInput),
            new FrameworkPropertyMetadata(new CornerRadius(8)));

    /// <summary>Identifies the <see cref="TagAdded"/> routed event.</summary>
    public static readonly RoutedEvent TagAddedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(TagAdded),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(TagInput));

    /// <summary>Identifies the <see cref="TagRemoved"/> routed event.</summary>
    public static readonly RoutedEvent TagRemovedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(TagRemoved),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(TagInput));

    /// <summary>Command used by tag chip close buttons to remove a tag.</summary>
    public static readonly RoutedCommand RemoveTagCommand = new(nameof(RemoveTagCommand), typeof(TagInput));

    static TagInput()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(TagInput),
            new FrameworkPropertyMetadata(typeof(TagInput)));
        CommandManager.RegisterClassCommandBinding(
            typeof(TagInput),
            new CommandBinding(RemoveTagCommand, OnRemoveTagCommandExecuted));
    }

    /// <summary>Initializes a new instance of the <see cref="TagInput"/> class.</summary>
    public TagInput()
    {
        Tags = new ObservableCollection<string>();
    }

    /// <summary>Gets the observable collection of active tags.</summary>
    public ObservableCollection<string> Tags { get; }

    /// <summary>Gets or sets the placeholder text shown in the inline text field.</summary>
    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>Gets or sets whether duplicate tags (case-insensitive) are permitted.</summary>
    public bool AllowDuplicates
    {
        get => (bool)GetValue(AllowDuplicatesProperty);
        set => SetValue(AllowDuplicatesProperty, value);
    }

    /// <summary>Gets or sets the maximum number of tags allowed (<c>0</c> means unlimited).</summary>
    public int MaxTags
    {
        get => (int)GetValue(MaxTagsProperty);
        set => SetValue(MaxTagsProperty, value);
    }

    /// <summary>Gets or sets the characters that commit a tag while typing (default <c>","</c>).</summary>
    public string Separators
    {
        get => (string)GetValue(SeparatorsProperty);
        set => SetValue(SeparatorsProperty, value);
    }

    /// <summary>Gets or sets whether the input displays an invalid/error border.</summary>
    public bool IsInvalid
    {
        get => (bool)GetValue(IsInvalidProperty);
        set => SetValue(IsInvalidProperty, value);
    }

    /// <summary>Gets or sets the outer corner radius of the tag input surface.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Occurs after a tag is added.</summary>
    public event RoutedEventHandler TagAdded
    {
        add => AddHandler(TagAddedEvent, value);
        remove => RemoveHandler(TagAddedEvent, value);
    }

    /// <summary>Occurs after a tag is removed.</summary>
    public event RoutedEventHandler TagRemoved
    {
        add => AddHandler(TagRemovedEvent, value);
        remove => RemoveHandler(TagRemovedEvent, value);
    }

    /// <summary>
    /// Attempts to add a trimmed tag subject to <see cref="AllowDuplicates"/> and <see cref="MaxTags"/>.
    /// </summary>
    /// <returns><see langword="true"/> if the tag was added; otherwise <see langword="false"/>.</returns>
    public bool TryAddTag(string? rawTag)
    {
        if (string.IsNullOrWhiteSpace(rawTag))
        {
            return false;
        }

        string tag = rawTag.Trim();
        if (MaxTags > 0 && Tags.Count >= MaxTags)
        {
            return false;
        }

        if (!AllowDuplicates && Tags.Any(t => string.Equals(t, tag, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        Tags.Add(tag);
        RaiseEvent(new RoutedEventArgs(TagAddedEvent, this));
        return true;
    }

    /// <summary>Removes the specified tag if present.</summary>
    public bool RemoveTag(string tag)
    {
        if (!Tags.Remove(tag))
        {
            return false;
        }

        RaiseEvent(new RoutedEventArgs(TagRemovedEvent, this));
        return true;
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_inputBox is not null)
        {
            _inputBox.PreviewKeyDown -= OnInputBoxPreviewKeyDown;
            _inputBox.TextChanged -= OnInputBoxTextChanged;
            _inputBox.LostKeyboardFocus -= OnInputBoxLostFocus;
        }

        base.OnApplyTemplate();

        _inputBox = GetTemplateChild(PartInputBox) as TextBox;
        if (_inputBox is not null)
        {
            _inputBox.PreviewKeyDown += OnInputBoxPreviewKeyDown;
            _inputBox.TextChanged += OnInputBoxTextChanged;
            _inputBox.LostKeyboardFocus += OnInputBoxLostFocus;
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        _inputBox?.Focus();
    }

    private void OnInputBoxPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_inputBox is null)
        {
            return;
        }

        if (e.Key == Key.Enter || (e.Key == Key.Tab && !string.IsNullOrWhiteSpace(_inputBox.Text)))
        {
            if (TryAddTag(_inputBox.Text))
            {
                _inputBox.Clear();
                e.Handled = true;
            }
            else if (e.Key == Key.Enter)
            {
                _inputBox.Clear();
                e.Handled = true;
            }
        }
        else if (e.Key == Key.Back && string.IsNullOrEmpty(_inputBox.Text) && Tags.Count > 0)
        {
            RemoveTag(Tags[^1]);
            e.Handled = true;
        }
    }

    private void OnInputBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_inputBox is null || string.IsNullOrEmpty(Separators) || string.IsNullOrEmpty(_inputBox.Text))
        {
            return;
        }

        char[] seps = Separators.ToCharArray();
        if (_inputBox.Text.IndexOfAny(seps) < 0)
        {
            return;
        }

        string[] parts = _inputBox.Text.Split(seps, StringSplitOptions.RemoveEmptyEntries);
        foreach (string part in parts)
        {
            TryAddTag(part);
        }

        _inputBox.Clear();
    }

    private void OnInputBoxLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (_inputBox is not null && !string.IsNullOrWhiteSpace(_inputBox.Text))
        {
            TryAddTag(_inputBox.Text);
            _inputBox.Clear();
        }
    }

    private static void OnRemoveTagCommandExecuted(object sender, ExecutedRoutedEventArgs e)
    {
        if (sender is TagInput input && e.Parameter is string tag)
        {
            input.RemoveTag(tag);
        }
    }
}
