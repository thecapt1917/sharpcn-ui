using System.Windows;
using System.Windows.Media;

namespace SharpCN.Primitives;

/// <summary>
/// Specifies the entrance animation style for an overlay presented in <see cref="OverlayHost"/>.
/// </summary>
public enum OverlayAnimationStyle
{
    /// <summary>No entrance animation.</summary>
    None,
    /// <summary>Fade in with subtle 0.96 -> 1.0 scale (default for dialogs).</summary>
    FadeScale,
    /// <summary>Slide in from the right edge (sheets).</summary>
    SlideRight,
    /// <summary>Slide in from the left edge (sheets).</summary>
    SlideLeft,
    /// <summary>Slide in from the top edge (sheets).</summary>
    SlideTop,
    /// <summary>Slide in from the bottom edge (drawers/sheets).</summary>
    SlideBottom
}

/// <summary>
/// Represents a single modal overlay layer managed by <see cref="OverlayHost"/>.
/// </summary>
public sealed class OverlayEntry
{
    /// <summary>
    /// Initializes a new instance of the <see cref="OverlayEntry"/> class.
    /// </summary>
    /// <param name="content">The visual or data content to display in the overlay.</param>
    public OverlayEntry(object content)
    {
        ArgumentNullException.ThrowIfNull(content);
        Content = content;
    }

    /// <summary>Gets the content rendered inside the overlay.</summary>
    public object Content { get; }

    /// <summary>Gets or sets an optional deduplication key. Opening an entry with a key that is already active toggles (closes) the existing overlay instead of stacking a duplicate.</summary>
    public string? Key { get; set; }

    /// <summary>Gets or sets whether clicking the dimmed backdrop closes this overlay.</summary>
    public bool CloseOnBackdropClick { get; set; } = true;

    /// <summary>Gets or sets whether pressing Escape closes this overlay when it is topmost.</summary>
    public bool CloseOnEscape { get; set; } = true;

    /// <summary>Gets or sets an optional custom backdrop brush. Uses <c>Sh.Brush.Backdrop</c> when null.</summary>
    public Brush? BackdropBrush { get; set; }

    /// <summary>Gets or sets the entrance animation style.</summary>
    public OverlayAnimationStyle AnimationStyle { get; set; } = OverlayAnimationStyle.FadeScale;

    /// <summary>Gets or sets the horizontal alignment of the overlay content within the host.</summary>
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Center;

    /// <summary>Gets or sets the vertical alignment of the overlay content within the host.</summary>
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Center;

    /// <summary>Gets a task that completes when this overlay is closed, yielding the optional result.</summary>
    public Task<object?> ClosedTask => Completion.Task;

    internal TaskCompletionSource<object?> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    internal IInputElement? PreviousFocus { get; set; }

    internal OverlayHost? Host { get; set; }

    internal FrameworkElement? ContainerElement { get; set; }

    internal System.Windows.Controls.Border? BackdropElement { get; set; }

    /// <summary>
    /// Closes this overlay entry with an optional result value.
    /// </summary>
    public void Close(object? result = null)
    {
        if (Host is not null)
        {
            Host.Close(this, result);
        }
        else
        {
            Completion.TrySetResult(result);
        }
    }
}
