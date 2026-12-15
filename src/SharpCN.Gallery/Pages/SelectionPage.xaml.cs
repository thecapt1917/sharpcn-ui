using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SharpCN.Gallery.Pages;

public partial class SelectionPage : UserControl
{
    public SelectionPage()
    {
        InitializeComponent();
    }

    private void OnRadioSelectionChanged(object sender, RoutedEventArgs e)
    {
        if (RadioSelectionBadge is not null)
        {
            RadioSelectionBadge.Content = $"Selected: {DensityRadioGroup.SelectedValue}";
        }
    }

    private void OnSingleSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (SingleSliderText is not null)
        {
            SingleSliderText.Text = $"{e.NewValue:0}%";
        }
    }

    private void OnRangeSliderChanged(object sender, RoutedEventArgs e)
    {
        if (RangeSliderText is not null)
        {
            RangeSliderText.Text = $"{RangeSlider.RangeStart:0} – {RangeSlider.RangeEnd:0}";
        }
    }

    private void OnDecreaseProgressClick(object sender, RoutedEventArgs e)
    {
        DemoProgress.Value = Math.Max(0, DemoProgress.Value - 15);
        UpdateProgressBadge();
    }

    private void OnIncreaseProgressClick(object sender, RoutedEventArgs e)
    {
        DemoProgress.Value = Math.Min(100, DemoProgress.Value + 15);
        UpdateProgressBadge();
    }

    private void OnIndeterminateChanged(object sender, RoutedEventArgs e)
    {
        bool indeterminate = IndeterminateSwitch.IsChecked == true;
        DemoProgress.IsIndeterminate = indeterminate;
        UpdateProgressBadge();
    }

    private void UpdateProgressBadge()
    {
        if (ProgressValueBadge is not null)
        {
            ProgressValueBadge.Content = DemoProgress.IsIndeterminate
                ? "Indeterminate"
                : $"{DemoProgress.Value:0}%";
        }
    }
}
