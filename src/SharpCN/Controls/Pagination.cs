using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using SharpCN.Icons;

namespace SharpCN.Controls;

/// <summary>
/// A shadcn-style pagination control with Previous/Next buttons and automatic ellipsis windowing.
/// </summary>
[TemplatePart(Name = PartItemsPanel, Type = typeof(Panel))]
public class Pagination : Control
{
    private const string PartItemsPanel = "PART_ItemsPanel";
    private Panel? _itemsPanel;

    /// <summary>Identifies the <see cref="PageChanged"/> routed event.</summary>
    public static readonly RoutedEvent PageChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(PageChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(Pagination));

    /// <summary>Identifies the <see cref="CurrentPage"/> dependency property.</summary>
    public static readonly DependencyProperty CurrentPageProperty =
        DependencyProperty.Register(
            nameof(CurrentPage),
            typeof(int),
            typeof(Pagination),
            new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnPaginationPropertyChanged, CoerceCurrentPage));

    /// <summary>Identifies the <see cref="TotalPages"/> dependency property.</summary>
    public static readonly DependencyProperty TotalPagesProperty =
        DependencyProperty.Register(
            nameof(TotalPages),
            typeof(int),
            typeof(Pagination),
            new FrameworkPropertyMetadata(1, OnPaginationPropertyChanged));

    /// <summary>Identifies the <see cref="SiblingCount"/> dependency property.</summary>
    public static readonly DependencyProperty SiblingCountProperty =
        DependencyProperty.Register(
            nameof(SiblingCount),
            typeof(int),
            typeof(Pagination),
            new FrameworkPropertyMetadata(1, OnPaginationPropertyChanged));

    static Pagination()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Pagination),
            new FrameworkPropertyMetadata(typeof(Pagination)));
        FocusableProperty.OverrideMetadata(
            typeof(Pagination),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Occurs when <see cref="CurrentPage"/> changes.</summary>
    public event RoutedEventHandler PageChanged
    {
        add => AddHandler(PageChangedEvent, value);
        remove => RemoveHandler(PageChangedEvent, value);
    }

    /// <summary>Gets or sets the 1-based active page number.</summary>
    public int CurrentPage
    {
        get => (int)GetValue(CurrentPageProperty);
        set => SetValue(CurrentPageProperty, value);
    }

    /// <summary>Gets or sets the total number of pages (minimum 1).</summary>
    public int TotalPages
    {
        get => (int)GetValue(TotalPagesProperty);
        set => SetValue(TotalPagesProperty, value);
    }

    /// <summary>Gets or sets how many sibling pages appear on each side of <see cref="CurrentPage"/> (default 1).</summary>
    public int SiblingCount
    {
        get => (int)GetValue(SiblingCountProperty);
        set => SetValue(SiblingCountProperty, value);
    }

    /// <summary>
    /// Computes the sequence of 1-based page numbers and <c>null</c> ellipsis placeholders for the given pagination window.
    /// </summary>
    public static IReadOnlyList<int?> ComputePages(int currentPage, int totalPages, int siblingCount = 1)
    {
        totalPages = Math.Max(1, totalPages);
        siblingCount = Math.Max(0, siblingCount);
        currentPage = Math.Clamp(currentPage, 1, totalPages);

        // Total slots without ellipses: first + last + current + 2*siblings + 2 possible ellipsis slots
        int totalVisibleWithoutEllipsis = 2 * siblingCount + 5;
        if (totalPages <= totalVisibleWithoutEllipsis)
        {
            var all = new List<int?>(totalPages);
            for (int p = 1; p <= totalPages; p++)
            {
                all.Add(p);
            }

            return all;
        }

        int leftSibling = Math.Max(currentPage - siblingCount, 1);
        int rightSibling = Math.Min(currentPage + siblingCount, totalPages);

        bool showLeftEllipsis = leftSibling > 2;
        bool showRightEllipsis = rightSibling < totalPages - 1;

        var result = new List<int?>();

        if (!showLeftEllipsis && showRightEllipsis)
        {
            int leftCount = 3 + 2 * siblingCount;
            for (int p = 1; p <= leftCount; p++)
            {
                result.Add(p);
            }

            result.Add(null);
            result.Add(totalPages);
            return result;
        }

        if (showLeftEllipsis && !showRightEllipsis)
        {
            result.Add(1);
            result.Add(null);
            int rightCount = 3 + 2 * siblingCount;
            for (int p = totalPages - rightCount + 1; p <= totalPages; p++)
            {
                result.Add(p);
            }

            return result;
        }

        result.Add(1);
        result.Add(null);
        for (int p = leftSibling; p <= rightSibling; p++)
        {
            result.Add(p);
        }

        result.Add(null);
        result.Add(totalPages);
        return result;
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _itemsPanel = GetTemplateChild(PartItemsPanel) as Panel;
        RebuildItems();
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1859:Use concrete types when possible for improved performance", Justification = "Signature required by WPF CoerceValueCallback delegate.")]
    private static object CoerceCurrentPage(DependencyObject d, object baseValue)
    {
        if (d is Pagination pagination && baseValue is int page)
        {
            return Math.Clamp(page, 1, Math.Max(1, pagination.TotalPages));
        }

        return 1;
    }

    private static void OnPaginationPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Pagination pagination)
        {
            return;
        }

        if (e.Property == TotalPagesProperty)
        {
            pagination.CoerceValue(CurrentPageProperty);
        }

        pagination.RebuildItems();

        if (e.Property == CurrentPageProperty && !Equals(e.OldValue, e.NewValue))
        {
            pagination.RaiseEvent(new RoutedEventArgs(PageChangedEvent, pagination));
        }
    }

    private void RebuildItems()
    {
        if (_itemsPanel is null)
        {
            return;
        }

        _itemsPanel.Children.Clear();

        int total = Math.Max(1, TotalPages);
        int current = Math.Clamp(CurrentPage, 1, total);

        // Previous button
        var prevContent = new StackPanel { Orientation = Orientation.Horizontal };
        prevContent.Children.Add(new Icon { Kind = SharpIconKind.ChevronLeft, Size = 14, Margin = new Thickness(0, 0, 4, 0) });
        prevContent.Children.Add(new TextBlock { Text = "Previous" });

        var prevBtn = new Button
        {
            Variant = ButtonVariant.Ghost,
            Size = ButtonSize.Sm,
            Content = prevContent,
            IsEnabled = current > 1,
            Margin = new Thickness(0, 0, 4, 0)
        };
        prevBtn.Click += (_, _) => CurrentPage = Math.Max(1, CurrentPage - 1);
        _itemsPanel.Children.Add(prevBtn);

        // Page buttons & ellipses
        IReadOnlyList<int?> pages = ComputePages(current, total, SiblingCount);
        foreach (int? page in pages)
        {
            if (page is null)
            {
                var ellipsis = new Border
                {
                    Width = 32,
                    Height = 32,
                    Margin = new Thickness(2, 0, 2, 0),
                    Child = new Icon
                    {
                        Kind = SharpIconKind.MoreHorizontal,
                        Size = 14,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                };
                ellipsis.SetResourceReference(TextElement.ForegroundProperty, Theming.ThemeResourceKeys.BrushMutedForeground);
                _itemsPanel.Children.Add(ellipsis);
            }
            else
            {
                int pageNum = page.Value;
                bool isActive = pageNum == current;
                var pageBtn = new Button
                {
                    Variant = isActive ? ButtonVariant.Outline : ButtonVariant.Ghost,
                    Size = ButtonSize.IconSm,
                    Content = pageNum.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    Margin = new Thickness(2, 0, 2, 0)
                };
                pageBtn.Click += (_, _) => CurrentPage = pageNum;
                _itemsPanel.Children.Add(pageBtn);
            }
        }

        // Next button
        var nextContent = new StackPanel { Orientation = Orientation.Horizontal };
        nextContent.Children.Add(new TextBlock { Text = "Next" });
        nextContent.Children.Add(new Icon { Kind = SharpIconKind.ChevronRight, Size = 14, Margin = new Thickness(4, 0, 0, 0) });

        var nextBtn = new Button
        {
            Variant = ButtonVariant.Ghost,
            Size = ButtonSize.Sm,
            Content = nextContent,
            IsEnabled = current < total,
            Margin = new Thickness(4, 0, 0, 0)
        };
        nextBtn.Click += (_, _) => CurrentPage = Math.Min(Math.Max(1, TotalPages), CurrentPage + 1);
        _itemsPanel.Children.Add(nextBtn);
    }
}
