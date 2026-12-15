using System.Windows;
using System.Windows.Controls;
using SharpCN.Icons;

namespace SharpCN.Gallery.Pages;

public partial class IconsPage : UserControl
{
    public IconsPage()
    {
        InitializeComponent();
        RefreshIcons();
    }

    private void RefreshIcons()
    {
        if (IconGrid is null)
        {
            return;
        }

        string filter = SearchBox?.Text?.Trim() ?? string.Empty;
        IconGrid.ItemsSource = string.IsNullOrEmpty(filter)
            ? SharpIconData.AllKinds
            : SharpIconData.AllKinds.Where(k => k.ToString().Contains(filter, StringComparison.OrdinalIgnoreCase)).ToArray();
    }

    private void OnSearchChanged(object sender, TextChangedEventArgs e) => RefreshIcons();

    private void OnSettingChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        // Bindings update icons live.
    }

    private void OnSpinChanged(object sender, RoutedEventArgs e)
    {
        // Binding updates icons live.
    }

    private void OnIconClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: SharpIconKind kind })
        {
            string snippet = $"<sh:Icon Kind=\"{kind}\" Size=\"{SizeSlider.Value:0}\" />";
            try
            {
                Clipboard.SetText(snippet);
                CopyStatus.Text = $"Copied: {snippet}";
            }
            catch
            {
                CopyStatus.Text = snippet;
            }
        }
    }
}
