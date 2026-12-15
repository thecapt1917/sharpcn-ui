using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SharpCN.Gallery.Pages;

public partial class DesktopInputsPage : UserControl
{
    public DesktopInputsPage()
    {
        InitializeComponent();

        DemoTime24.SelectedTime = new TimeSpan(9, 30, 0);
        DemoTime12.SelectedTime = new TimeSpan(14, 15, 30);
        DemoColorPicker.SelectedColor = Color.FromRgb(59, 130, 246);

        DemoTagInput.TryAddTag("WPF");
        DemoTagInput.TryAddTag(".NET 10");
        DemoTagInput.TryAddTag("shadcn/ui");

        DemoShortcutInput.Modifiers = ModifierKeys.Control | ModifierKeys.Shift;
        DemoShortcutInput.Key = Key.K;
    }
}
