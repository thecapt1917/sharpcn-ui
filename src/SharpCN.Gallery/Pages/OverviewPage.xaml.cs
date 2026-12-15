using System.Windows;
using System.Windows.Controls;
using SharpCN.Primitives;
using SharpCN.Theming;

namespace SharpCN.Gallery.Pages;

public partial class OverviewPage : UserControl
{
    private readonly Action _openCustomizer;

    public OverviewPage(Action openCustomizer)
    {
        _openCustomizer = openCustomizer;
        InitializeComponent();
    }

    private void OnOpenCustomizerClick(object sender, RoutedEventArgs e) => _openCustomizer();

    private void OnToggleThemeClick(object sender, RoutedEventArgs e) => ThemeManager.ToggleMode();

    private void OnTestModalClick(object sender, RoutedEventArgs e)
    {
        var host = OverlayHost.GetFor(this);
        if (host is null)
        {
            return;
        }

        OverlayEntry? entry = null;

        var closeBtn = new SharpCN.Controls.Button
        {
            Content = "Close Modal",
            Variant = SharpCN.Controls.ButtonVariant.Default,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 16, 0, 0)
        };
        closeBtn.Click += (_, _) => entry?.Close("ok");

        var content = new SharpCN.Controls.Card
        {
            Padding = new Thickness(20),
            Width = 380,
            Content = new StackPanel
            {
                Children =
                {
                    new TextBlock { Text = "OverlayHost Preview", FontSize = 16, FontWeight = FontWeights.SemiBold },
                    new TextBlock
                    {
                        Text = "Focus is trapped inside this modal. Press Escape, click the backdrop, or click Close.",
                        Style = (Style)Application.Current.FindResource("Sh.Style.Muted"),
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 8, 0, 0)
                    },
                    closeBtn
                }
            }
        };

        entry = new OverlayEntry(content);
        _ = host.ShowAsync(entry);
    }
}
