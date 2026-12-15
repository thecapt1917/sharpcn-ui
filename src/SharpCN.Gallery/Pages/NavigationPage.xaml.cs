using System.Windows;
using System.Windows.Controls;
using SharpCN.Controls;

namespace SharpCN.Gallery.Pages;

public partial class NavigationPage : UserControl
{
    public NavigationPage()
    {
        InitializeComponent();
    }

    private void OnNavMenuLinkClick(object sender, RoutedEventArgs e)
    {
        if (sender is NavigationMenuLink link)
        {
            NavMenuStatusText.Text = $"Navigated to: {link.Title}";
        }
    }

    private void OnNavMenuDirectClick(object sender, RoutedEventArgs e)
    {
        if (sender is NavigationMenuItem item)
        {
            NavMenuStatusText.Text = $"Opened direct item: {item.Header}";
        }
    }

    private void OnToggleGroupChanged(object sender, RoutedEventArgs e)
    {
        if (ToggleGroupStatusText is null || SingleToggleGroup is null || MultiToggleGroup is null)
        {
            return;
        }

        string singleVal = SingleToggleGroup.SelectedValue?.ToString() ?? "none";
        var multiVals = MultiToggleGroup.GetSelectedValues();
        string multiStr = multiVals.Count == 0 ? "none" : string.Join(", ", multiVals);
        ToggleGroupStatusText.Text = $"Single: {singleVal} · Multiple: {multiStr}";
    }

    private void OnBreadcrumbClick(object sender, RoutedEventArgs e)
    {
        if (sender is BreadcrumbItem item)
        {
            BreadcrumbStatusText.Text = $"Navigated back to: {item.Content}";
        }
    }

    private void OnPaginationChanged(object sender, RoutedEventArgs e)
    {
        if (PaginationStatusText is not null && DemoPagination is not null)
        {
            PaginationStatusText.Text = $"Showing page {DemoPagination.CurrentPage} of {DemoPagination.TotalPages}";
        }
    }
}
