using System.Windows;
using System.Windows.Controls;
using SharpCN.Controls;

namespace SharpCN.Gallery.Pages;

public partial class WorkspaceDataPage : UserControl
{
    public sealed record TaskRow(string Id, string Title, string Status, string Priority, string Owner);

    public WorkspaceDataPage()
    {
        InitializeComponent();

        TasksDataTable.ItemsSource = new List<TaskRow>
        {
            new("SH-101", "Implement OKLCH ColorMath engine", "Done", "High", "Core"),
            new("SH-102", "Build SharpWindow DWM dark-mode sync", "Done", "High", "Core"),
            new("SH-103", "Add concentric focus rings to Input & Textarea", "Done", "Medium", "UI"),
            new("SH-104", "Create Sonner ToastService with stacking", "Done", "High", "Overlays"),
            new("SH-105", "Fix HoverCard pointer handoff & flicker", "Done", "High", "Floating"),
            new("SH-106", "Implement Pagination auto-ellipsis windowing", "Done", "Medium", "Navigation"),
            new("SH-107", "Build Command Palette & Ctrl+K dialog", "Done", "High", "Inputs"),
            new("SH-108", "Add Calendar Single/Multiple/Range selection", "Done", "High", "Inputs"),
            new("SH-109", "Implement DataTable search & column toggles", "Done", "High", "Data"),
            new("SH-110", "Build ResizablePanelGroup split panes", "Done", "Medium", "Layout"),
            new("SH-111", "Add Sidebar collapsible icon mode", "Done", "Medium", "Layout"),
            new("SH-112", "Prepare SharpCN.Charts architecture", "Backlog", "Low", "Charts")
        };
    }

    private void OnMenubarAction(object sender, RoutedEventArgs e)
    {
        if (sender is MenubarItem item)
        {
            MenubarStatusText.Text = $"Triggered menubar action: {item.Header}";
        }
    }

    private void OnSidebarItemClick(object sender, RoutedEventArgs e)
    {
        if (sender is SidebarMenuItem item)
        {
            SidebarActiveText.Text = $"Active view: {item.Label}";
        }
    }
}
