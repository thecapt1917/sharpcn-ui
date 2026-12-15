using System.Windows;
using System.Windows.Controls;

namespace SharpCN.Gallery.Pages;

public partial class SurfacesPage : UserControl
{
    public SurfacesPage()
    {
        InitializeComponent();
    }

    private void OnToggleTargetClick(object sender, RoutedEventArgs e)
    {
        SampleTargetInput.IsEnabled = !SampleTargetInput.IsEnabled;
    }
}
