using System.Windows;
using System.Windows.Controls;
using SharpCN.Controls;

namespace SharpCN.Gallery.Pages;

public partial class FloatingPage : UserControl
{
    public FloatingPage()
    {
        InitializeComponent();
    }

    private void OnMenuItemClick(object sender, RoutedEventArgs e)
    {
        if (sender is DropdownMenuItem item)
        {
            MenuActionBadge.Content = $"Clicked: {item.Header}";
            if (item.IsDestructive)
            {
                ToastService.Error("Destructive action", $"Selected '{item.Header}'.", owner: this);
            }
            else
            {
                ToastService.Info("Menu action", $"Triggered '{item.Header}'.", owner: this);
            }
        }
    }

    private void OnContextMenuItemClick(object sender, RoutedEventArgs e)
    {
        if (sender is ContextMenuItem item)
        {
            MenuActionBadge.Content = $"Context: {item.Header}";
            ToastService.Info("Context menu", $"Triggered '{item.Header}'.", owner: this);
        }
    }

    private void OnPanelPositionChanged(object sender, RoutedEventArgs e)
    {
        if (sender is DropdownMenuRadioGroup { SelectedValue: not null } group && MenuActionBadge is not null)
        {
            MenuActionBadge.Content = $"Position: {group.SelectedValue}";
        }
    }
}
