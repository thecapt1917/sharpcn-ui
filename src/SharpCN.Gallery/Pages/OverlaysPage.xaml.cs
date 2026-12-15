using System.Windows;
using System.Windows.Controls;
using SharpCN.Controls;

namespace SharpCN.Gallery.Pages;

public partial class OverlaysPage : UserControl
{
    public OverlaysPage()
    {
        InitializeComponent();
        ToastPositionSelect.SelectedValue = "BottomRight";
    }

    private void OnOpenDeclarativeDialogClick(object sender, RoutedEventArgs e)
    {
        ProfileDialog.IsOpen = true;
    }

    private void OnCancelProfileDialogClick(object sender, RoutedEventArgs e)
    {
        ProfileDialog.Close("cancelled");
        DialogStatusBadge.Content = "Cancelled";
    }

    private void OnSaveProfileDialogClick(object sender, RoutedEventArgs e)
    {
        ProfileDialog.Close("saved");
        DialogStatusBadge.Content = $"Saved: {DialogNameInput.Text}";
        ToastService.Success("Profile updated", $"Display name set to {DialogNameInput.Text}.", owner: this);
    }

    private async void OnOpenImperativeDialogClick(object sender, RoutedEventArgs e)
    {
        var closeBtn = new SharpCN.Controls.Button { Content = "Got it", Variant = ButtonVariant.Default };
        var dialog = new Dialog
        {
            Title = "Imperative Dialog",
            Description = "Opened via Dialog.ShowAsync(...) without declaring XAML markup.",
            Content = new TextBlock
            {
                Text = "Press Escape, click outside, or click the button below to dismiss.",
                TextWrapping = TextWrapping.Wrap
            },
            Footer = closeBtn
        };
        closeBtn.Click += (_, _) => dialog.Close("ok");

        object? result = await dialog.ShowAsync(this);
        DialogStatusBadge.Content = $"Result: {result ?? "dismissed"}";
    }

    private async void OnConfirmAlertClick(object sender, RoutedEventArgs e)
    {
        bool confirmed = await AlertDialog.ConfirmAsync(
            "Publish release v1.0?",
            "This will package SharpCN and notify all workspace subscribers.",
            confirmText: "Publish",
            cancelText: "Cancel",
            isDestructive: false,
            owner: this);

        AlertResultBadge.Content = confirmed ? "Confirmed" : "Cancelled";
    }

    private async void OnDestructiveAlertClick(object sender, RoutedEventArgs e)
    {
        bool confirmed = await AlertDialog.ConfirmAsync(
            "Are you absolutely sure?",
            "This action cannot be undone. This will permanently delete your project and remove all associated data.",
            confirmText: "Delete project",
            cancelText: "Cancel",
            isDestructive: true,
            owner: this);

        AlertResultBadge.Content = confirmed ? "Deleted" : "Kept";
        if (confirmed)
        {
            ToastService.Error("Project deleted", "The workspace archive has been scheduled for removal.", owner: this);
        }
    }

    private void OnOpenSheetRightClick(object sender, RoutedEventArgs e) => OpenSampleSheet(SheetSide.Right);
    private void OnOpenSheetLeftClick(object sender, RoutedEventArgs e) => OpenSampleSheet(SheetSide.Left);
    private void OnOpenSheetTopClick(object sender, RoutedEventArgs e) => OpenSampleSheet(SheetSide.Top);
    private void OnOpenSheetBottomClick(object sender, RoutedEventArgs e) => OpenSampleSheet(SheetSide.Bottom);

    private async void OpenSampleSheet(SheetSide side)
    {
        var doneBtn = new SharpCN.Controls.Button { Content = "Done", Variant = ButtonVariant.Default };
        var sheet = new Sheet
        {
            Side = side,
            Title = $"{side} Sheet",
            Description = $"Slide-over panel anchored to the {side.ToString().ToLowerInvariant()} edge.",
            Content = new StackPanel
            {
                Children =
                {
                    new SharpCN.Controls.Label { Content = "Filter keyword", Margin = new Thickness(0, 0, 0, 6) },
                    new Input { Placeholder = "Type to filter...", Margin = new Thickness(0, 0, 0, 12) },
                    new SharpCN.Controls.Checkbox { Content = "Include archived items", IsChecked = true }
                }
            },
            Footer = doneBtn
        };
        doneBtn.Click += (_, _) => sheet.Close("done");
        await sheet.ShowAsync(this);
    }

    private async void OnOpenDrawerClick(object sender, RoutedEventArgs e)
    {
        var closeBtn = new SharpCN.Controls.Button { Content = "Close Drawer", Variant = ButtonVariant.Outline };
        var drawer = new Drawer
        {
            Direction = DrawerDirection.Bottom,
            Title = "Move Goal",
            Description = "Set your daily activity goal. Drag the handle downward to dismiss.",
            Content = new StackPanel
            {
                Children =
                {
                    new TextBlock { Text = "350 kcal / day", FontSize = 28, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 12) },
                    new SharpCN.Controls.Progress { Value = 72 }
                }
            },
            Footer = closeBtn
        };
        closeBtn.Click += (_, _) => drawer.Close();
        await drawer.ShowAsync(this);
    }

    private void OnToastPositionChanged(object sender, RoutedEventArgs e)
    {
        if (ToastPositionSelect.SelectedValue is string val && Enum.TryParse<ToastPosition>(val, out var pos))
        {
            ToastService.Position = pos;
        }
    }

    private void OnToastDefaultClick(object sender, RoutedEventArgs e) =>
        ToastService.Show("Event has been created", "Monday, December 14, 2026 at 11:45 PM", owner: this);

    private void OnToastSuccessClick(object sender, RoutedEventArgs e) =>
        ToastService.Success("Build succeeded", "0 warnings, 0 errors across SharpCN.slnx.", owner: this);

    private void OnToastInfoClick(object sender, RoutedEventArgs e) =>
        ToastService.Info("Update available", "SharpCN v1.0 preview is ready to inspect.", owner: this);

    private void OnToastWarningClick(object sender, RoutedEventArgs e) =>
        ToastService.Warning("Unsaved changes", "Remember to save your theme tokens before closing.", owner: this);

    private void OnToastErrorClick(object sender, RoutedEventArgs e) =>
        ToastService.Error("Connection lost", "Unable to sync workspace preferences.", owner: this);

    private void OnToastActionClick(object sender, RoutedEventArgs e) =>
        ToastService.Show(
            "File archived",
            "Moved report-2026.pdf to Archive.",
            ToastVariant.Default,
            actionLabel: "Undo",
            onAction: () => ToastService.Info("Archive undone", "Restored report-2026.pdf.", owner: this),
            owner: this);

    private void OnToastDismissAllClick(object sender, RoutedEventArgs e) => ToastService.DismissAll();
}
