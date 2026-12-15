using System.Windows;
using System.Windows.Controls;
using SharpCN.Primitives;

namespace SharpCN.Gallery.Pages;

public partial class PrimitivesPage : UserControl
{
    public PrimitivesPage()
    {
        InitializeComponent();
        foreach (var placement in Enum.GetValues<SharpPopupPlacement>())
        {
            PlacementCombo.Items.Add(new SharpCN.Controls.SelectItem
            {
                Value = placement,
                Content = placement.ToString()
            });
        }
        PlacementCombo.SelectedValue = SharpPopupPlacement.BottomStart;
    }

    private async void OnOpenFadeModalClick(object sender, RoutedEventArgs e)
    {
        var host = OverlayHost.GetFor(this);
        if (host is null) return;

        var result = await ShowSampleModalAsync(host, "FadeScale Modal", "Standard dialog animation with Escape & backdrop dismiss.", true, true, OverlayAnimationStyle.FadeScale, HorizontalAlignment.Center, false);
        OverlayResultText.Text = $"Last overlay result: {result ?? "(dismissed)"}";
    }

    private async void OnOpenNestedModalClick(object sender, RoutedEventArgs e)
    {
        var host = OverlayHost.GetFor(this);
        if (host is null) return;

        var result = await ShowSampleModalAsync(host, "Layer 1 Modal", "Click 'Open Layer 2' to test stacked overlays and focus restoration.", true, true, OverlayAnimationStyle.FadeScale, HorizontalAlignment.Center, true);
        OverlayResultText.Text = $"Layer 1 closed with result: {result ?? "(dismissed)"}";
    }

    private async void OnOpenRightSheetClick(object sender, RoutedEventArgs e)
    {
        var host = OverlayHost.GetFor(this);
        if (host is null) return;

        var result = await ShowSampleModalAsync(host, "Right Sheet", "Aligned to the right edge with SlideRight animation.", true, true, OverlayAnimationStyle.SlideRight, HorizontalAlignment.Right, false);
        OverlayResultText.Text = $"Sheet closed with result: {result ?? "(dismissed)"}";
    }

    private async void OnOpenLockedAlertClick(object sender, RoutedEventArgs e)
    {
        var host = OverlayHost.GetFor(this);
        if (host is null) return;

        var result = await ShowSampleModalAsync(host, "Critical Confirmation", "Backdrop click is disabled. Use the action button or press Escape.", false, true, OverlayAnimationStyle.FadeScale, HorizontalAlignment.Center, false);
        OverlayResultText.Text = $"Alert closed with result: {result ?? "(escaped)"}";
    }

    private static Task<object?> ShowSampleModalAsync(
        OverlayHost host,
        string title,
        string description,
        bool closeOnBackdrop,
        bool closeOnEscape,
        OverlayAnimationStyle animation,
        HorizontalAlignment hAlign,
        bool includeNestedButton)
    {
        OverlayEntry? entry = null;

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 18, 0, 0)
        };

        if (includeNestedButton)
        {
            var nestedBtn = new SharpCN.Controls.Button
            {
                Content = "Open Layer 2",
                Variant = SharpCN.Controls.ButtonVariant.Outline,
                Margin = new Thickness(0, 0, 8, 0)
            };
            nestedBtn.Click += async (_, _) =>
            {
                await ShowSampleModalAsync(host, "Layer 2 Modal", $"Active overlays: {host.ActiveOverlayCount + 1}. Closing returns focus to Layer 1.", true, true, OverlayAnimationStyle.FadeScale, HorizontalAlignment.Center, false);
            };
            buttons.Children.Add(nestedBtn);
        }

        var confirmBtn = new SharpCN.Controls.Button
        {
            Content = "Confirm",
            Variant = SharpCN.Controls.ButtonVariant.Default
        };
        confirmBtn.Click += (_, _) => entry?.Close("confirmed");
        buttons.Children.Add(confirmBtn);

        var card = new SharpCN.Controls.Card
        {
            Padding = new Thickness(20),
            Width = hAlign == HorizontalAlignment.Right ? 340 : 400,
            VerticalAlignment = hAlign == HorizontalAlignment.Right ? VerticalAlignment.Stretch : VerticalAlignment.Center,
            Margin = hAlign == HorizontalAlignment.Right ? new Thickness(0, 12, 12, 12) : new Thickness(0),
            Content = new StackPanel
            {
                Children =
                {
                    new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeights.SemiBold },
                    new TextBlock
                    {
                        Text = description,
                        Style = (Style)Application.Current.FindResource("Sh.Style.Muted"),
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 8, 0, 0)
                    },
                    buttons
                }
            }
        };

        entry = new OverlayEntry(card)
        {
            CloseOnBackdropClick = closeOnBackdrop,
            CloseOnEscape = closeOnEscape,
            AnimationStyle = animation,
            HorizontalAlignment = hAlign,
            VerticalAlignment = hAlign == HorizontalAlignment.Right ? VerticalAlignment.Stretch : VerticalAlignment.Center
        };

        return host.ShowAsync(entry);
    }

    private void OnPlacementChanged(object sender, RoutedEventArgs e)
    {
        if (DemoPopup is not null && PlacementCombo.SelectedValue is SharpPopupPlacement placement)
        {
            DemoPopup.PlacementMode = placement;
        }
    }

    private void OnTogglePopupClick(object sender, RoutedEventArgs e)
    {
        DemoPopup.IsOpen = !DemoPopup.IsOpen;
    }
}
