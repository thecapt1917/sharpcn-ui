using System.Windows;
using System.Windows.Controls;

namespace SharpCN.Gallery.Pages;

public partial class ButtonsPage : UserControl
{
    private const string ButtonSnippet = """
        <sh:Button Variant="Default" Content="Save changes" />
        <sh:Button Variant="Outline" Size="Sm" IsLoading="{Binding IsSaving}" Content="Submit" />
        <sh:ButtonGroup Orientation="Horizontal">
          <sh:Button Variant="Outline" Content="Archive" />
          <sh:Button Variant="Outline" Content="Report" />
        </sh:ButtonGroup>
        """;

    public ButtonsPage()
    {
        InitializeComponent();
    }

    private async void OnSimulateLoadClick(object sender, RoutedEventArgs e)
    {
        LoadingDemoBtn.IsLoading = true;
        LoadingDemoBtn.Content = "Processing...";
        await Task.Delay(1500);
        LoadingDemoBtn.IsLoading = false;
        LoadingDemoBtn.Content = "Click to Load (1.5s)";
    }

    private async void OnCopySnippetClick(object sender, RoutedEventArgs e)
    {
        Clipboard.SetText(ButtonSnippet);
        CopyButtonSnippetText.Text = "Copied!";
        await Task.Delay(1200);
        CopyButtonSnippetText.Text = "Copy XAML";
    }
}
