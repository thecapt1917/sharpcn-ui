using System.Windows;
using System.Windows.Controls;

namespace SharpCN.Gallery.Pages;

public partial class CompositePage : UserControl
{
    public CompositePage()
    {
        InitializeComponent();
        PopulateScrollArea();
    }

    private void PopulateScrollArea()
    {
        for (int i = 1; i <= 15; i++)
        {
            ScrollItemsHost.Children.Add(new TextBlock
            {
                Text = $"v1.0.{i} — SharpCN Release Tag",
                FontSize = 13,
                Margin = new Thickness(0, 0, 0, 6)
            });
            if (i < 15)
            {
                ScrollItemsHost.Children.Add(new SharpCN.Controls.Separator
                {
                    Margin = new Thickness(0, 0, 0, 6)
                });
            }
        }
    }

    private void OnTimezoneSelectionChanged(object sender, RoutedEventArgs e)
    {
        if (SelectValueBadge is not null)
        {
            SelectValueBadge.Content = $"Selected: {TimezoneSelect.SelectedValue}";
        }
    }
}
