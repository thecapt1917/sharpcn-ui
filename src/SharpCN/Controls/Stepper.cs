using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SharpCN.Icons;

namespace SharpCN.Controls;

/// <summary>
/// Completion state of a single step inside a <see cref="Stepper"/>.
/// </summary>
public enum StepperItemStatus
{
    /// <summary>Upcoming step not yet reached.</summary>
    Pending,
    /// <summary>Currently active step.</summary>
    Active,
    /// <summary>Completed step.</summary>
    Completed,
    /// <summary>Step containing a validation or execution error.</summary>
    Error
}

/// <summary>
/// A multi-step wizard progress indicator and navigator supporting horizontal and vertical layouts,
/// automatic step numbering, completion status synchronization, and optional clickable steps.
/// </summary>
public class Stepper : ItemsControl
{
    /// <summary>Identifies the <see cref="ActiveStepIndex"/> dependency property.</summary>
    public static readonly DependencyProperty ActiveStepIndexProperty =
        DependencyProperty.Register(
            nameof(ActiveStepIndex),
            typeof(int),
            typeof(Stepper),
            new FrameworkPropertyMetadata(
                0,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnActiveStepIndexChanged));

    /// <summary>Identifies the <see cref="Orientation"/> dependency property.</summary>
    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(
            nameof(Orientation),
            typeof(Orientation),
            typeof(Stepper),
            new FrameworkPropertyMetadata(Orientation.Horizontal, OnOrientationChanged));

    /// <summary>Identifies the <see cref="AllowStepClick"/> dependency property.</summary>
    public static readonly DependencyProperty AllowStepClickProperty =
        DependencyProperty.Register(
            nameof(AllowStepClick),
            typeof(bool),
            typeof(Stepper),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="ActiveStepChanged"/> routed event.</summary>
    public static readonly RoutedEvent ActiveStepChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(ActiveStepChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<int>),
            typeof(Stepper));

    static Stepper()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Stepper),
            new FrameworkPropertyMetadata(typeof(Stepper)));
        FocusableProperty.OverrideMetadata(
            typeof(Stepper),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Gets or sets the zero-based index of the currently active step.</summary>
    public int ActiveStepIndex
    {
        get => (int)GetValue(ActiveStepIndexProperty);
        set => SetValue(ActiveStepIndexProperty, value);
    }

    /// <summary>Gets or sets whether steps are laid out horizontally or vertically.</summary>
    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>Gets or sets whether users can click step headers to jump directly to a step.</summary>
    public bool AllowStepClick
    {
        get => (bool)GetValue(AllowStepClickProperty);
        set => SetValue(AllowStepClickProperty, value);
    }

    /// <summary>Occurs when <see cref="ActiveStepIndex"/> changes.</summary>
    public event RoutedPropertyChangedEventHandler<int> ActiveStepChanged
    {
        add => AddHandler(ActiveStepChangedEvent, value);
        remove => RemoveHandler(ActiveStepChangedEvent, value);
    }

    /// <summary>Advances to the next step if not already at the final step.</summary>
    public bool NextStep()
    {
        if (Items.Count == 0 || ActiveStepIndex >= Items.Count - 1)
        {
            return false;
        }

        ActiveStepIndex++;
        return true;
    }

    /// <summary>Moves back to the previous step if not already at the first step.</summary>
    public bool PreviousStep()
    {
        if (ActiveStepIndex <= 0)
        {
            return false;
        }

        ActiveStepIndex--;
        return true;
    }

    /// <inheritdoc />
    protected override DependencyObject GetContainerForItemOverride() => new StepperItem();

    /// <inheritdoc />
    protected override bool IsItemItsOwnContainerOverride(object item) => item is StepperItem;

    /// <inheritdoc />
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is StepperItem step && !ReferenceEquals(step, item))
        {
            step.Title = item?.ToString() ?? string.Empty;
        }
    }

    /// <inheritdoc />
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        SyncStepItems();
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        ItemContainerGenerator.StatusChanged -= OnItemContainerStatusChanged;
        ItemContainerGenerator.StatusChanged += OnItemContainerStatusChanged;
        SyncStepItems();
    }

    private void OnItemContainerStatusChanged(object? sender, EventArgs e)
    {
        if (ItemContainerGenerator.Status == System.Windows.Controls.Primitives.GeneratorStatus.ContainersGenerated)
        {
            SyncStepItems();
        }
    }

    internal void HandleStepClicked(StepperItem item)
    {
        if (!AllowStepClick)
        {
            return;
        }

        int idx = Items.IndexOf(item);
        if (idx < 0)
        {
            idx = ItemContainerGenerator.IndexFromContainer(item);
        }

        if (idx >= 0 && idx < Items.Count)
        {
            ActiveStepIndex = idx;
        }
    }

    private static void OnActiveStepIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Stepper stepper)
        {
            stepper.SyncStepItems();
            stepper.RaiseEvent(new RoutedPropertyChangedEventArgs<int>(
                (int)e.OldValue,
                (int)e.NewValue,
                ActiveStepChangedEvent));
        }
    }

    private static void OnOrientationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Stepper stepper)
        {
            stepper.SyncStepItems();
        }
    }

    /// <summary>Synchronizes step numbers, orientation, last-item flag, and computed status across child items.</summary>
    public void SyncStepItems()
    {
        int count = Items.Count;
        for (int i = 0; i < count; i++)
        {
            StepperItem? step = Items[i] as StepperItem
                ?? ItemContainerGenerator.ContainerFromIndex(i) as StepperItem;
            if (step is null)
            {
                continue;
            }

            step.StepNumber = i + 1;
            step.IsLastStep = i == count - 1;
            step.Orientation = Orientation;

            if (!step.HasError)
            {
                step.Status = i < ActiveStepIndex
                    ? StepperItemStatus.Completed
                    : i == ActiveStepIndex
                        ? StepperItemStatus.Active
                        : StepperItemStatus.Pending;
            }
            else
            {
                step.Status = StepperItemStatus.Error;
            }
        }
    }
}

/// <summary>
/// An individual step inside a <see cref="Stepper"/> displaying its step number or icon,
/// title, optional description, and connector line.
/// </summary>
public class StepperItem : Control
{
    /// <summary>Identifies the <see cref="Title"/> dependency property.</summary>
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(
            nameof(Title),
            typeof(string),
            typeof(StepperItem),
            new FrameworkPropertyMetadata(string.Empty));

    /// <summary>Identifies the <see cref="Description"/> dependency property.</summary>
    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(
            nameof(Description),
            typeof(string),
            typeof(StepperItem),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IconKind"/> dependency property.</summary>
    public static readonly DependencyProperty IconKindProperty =
        DependencyProperty.Register(
            nameof(IconKind),
            typeof(SharpIconKind),
            typeof(StepperItem),
            new FrameworkPropertyMetadata(SharpIconKind.None));

    /// <summary>Identifies the <see cref="Status"/> dependency property.</summary>
    public static readonly DependencyProperty StatusProperty =
        DependencyProperty.Register(
            nameof(Status),
            typeof(StepperItemStatus),
            typeof(StepperItem),
            new FrameworkPropertyMetadata(StepperItemStatus.Pending));

    /// <summary>Identifies the <see cref="HasError"/> dependency property.</summary>
    public static readonly DependencyProperty HasErrorProperty =
        DependencyProperty.Register(
            nameof(HasError),
            typeof(bool),
            typeof(StepperItem),
            new FrameworkPropertyMetadata(false, OnHasErrorChanged));

    /// <summary>Identifies the <see cref="StepNumber"/> dependency property.</summary>
    public static readonly DependencyProperty StepNumberProperty =
        DependencyProperty.Register(
            nameof(StepNumber),
            typeof(int),
            typeof(StepperItem),
            new FrameworkPropertyMetadata(1));

    /// <summary>Identifies the <see cref="IsLastStep"/> dependency property.</summary>
    public static readonly DependencyProperty IsLastStepProperty =
        DependencyProperty.Register(
            nameof(IsLastStep),
            typeof(bool),
            typeof(StepperItem),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="Orientation"/> dependency property.</summary>
    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(
            nameof(Orientation),
            typeof(Orientation),
            typeof(StepperItem),
            new FrameworkPropertyMetadata(Orientation.Horizontal));

    static StepperItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(StepperItem),
            new FrameworkPropertyMetadata(typeof(StepperItem)));
    }

    /// <summary>Gets or sets the step title.</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Gets or sets optional secondary description text for the step.</summary>
    public string? Description
    {
        get => (string?)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>Gets or sets an optional Lucide icon displayed instead of the numeric step badge.</summary>
    public SharpIconKind IconKind
    {
        get => (SharpIconKind)GetValue(IconKindProperty);
        set => SetValue(IconKindProperty, value);
    }

    /// <summary>Gets or sets the current visual state of the step.</summary>
    public StepperItemStatus Status
    {
        get => (StepperItemStatus)GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    /// <summary>Gets or sets whether this step is flagged in an error state.</summary>
    public bool HasError
    {
        get => (bool)GetValue(HasErrorProperty);
        set => SetValue(HasErrorProperty, value);
    }

    /// <summary>Gets or sets the 1-based step number assigned by the parent <see cref="Stepper"/>.</summary>
    public int StepNumber
    {
        get => (int)GetValue(StepNumberProperty);
        set => SetValue(StepNumberProperty, value);
    }

    /// <summary>Gets or sets whether this step is the final step (hides the trailing connector line).</summary>
    public bool IsLastStep
    {
        get => (bool)GetValue(IsLastStepProperty);
        set => SetValue(IsLastStepProperty, value);
    }

    /// <summary>Gets or sets the layout orientation inherited from the parent <see cref="Stepper"/>.</summary>
    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <inheritdoc />
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (!IsEnabled)
        {
            return;
        }

        FindParentStepper()?.HandleStepClicked(this);
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!IsEnabled || e.Key is not (Key.Enter or Key.Space))
        {
            return;
        }

        FindParentStepper()?.HandleStepClicked(this);
        e.Handled = true;
    }

    private static void OnHasErrorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is StepperItem item)
        {
            if ((bool)e.NewValue)
            {
                item.Status = StepperItemStatus.Error;
            }
            else
            {
                item.FindParentStepper()?.SyncStepItems();
            }
        }
    }

    private Stepper? FindParentStepper()
    {
        DependencyObject? current = VisualTreeHelper.GetParent(this);
        while (current is not null)
        {
            if (current is Stepper stepper)
            {
                return stepper;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return ItemsControl.ItemsControlFromItemContainer(this) as Stepper;
    }
}
