using System.Windows;
using System.Windows.Controls;
using SharpCN.Controls;
using SharpCN.Icons;

namespace SharpCN.Gallery.Pages;

public partial class DesktopWorkspacePage : UserControl
{
    private int _newTabCounter = 1;

    public DesktopWorkspacePage()
    {
        InitializeComponent();
    }

    private void OnToolActionClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string label })
        {
            ToolBarStatusText.Text = $"Last action: {label}";
        }
    }

    private void OnSplitPrimaryClick(object sender, RoutedEventArgs e)
    {
        if (sender is SplitButton sb)
        {
            ToolBarStatusText.Text = $"Last action: SplitButton primary ({sb.Content})";
        }
    }

    private void OnAddDocumentTab(object sender, RoutedEventArgs e)
    {
        int idx = _newTabCounter++;
        var tab = new DocumentTabItem
        {
            Header = $"Untitled-{idx}.cs",
            IconKind = SharpIconKind.Code,
            IsDirty = true,
            Content = new TextBlock
            {
                Text = $"// New document buffer #{idx}",
                FontFamily = TryFindResource("Sh.Font.Mono") as System.Windows.Media.FontFamily
            }
        };
        DemoDocTabs.Items.Add(tab);
        DemoDocTabs.SelectedItem = tab;
    }
}
