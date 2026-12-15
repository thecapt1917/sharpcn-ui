using System.Windows;
using System.Windows.Controls;

namespace SharpCN.Gallery.Pages;

public partial class InputsPage : UserControl
{
    private const string InputSnippet = """
        <sh:Input Placeholder="name@example.com" />
        <sh:Input IsPassword="True" Placeholder="Enter password" />
        <sh:Textarea AutoGrow="True" MaxHeight="160" Placeholder="Write a note..." />
        """;

    public InputsPage()
    {
        InitializeComponent();
    }

    private async void OnCopySnippetClick(object sender, RoutedEventArgs e)
    {
        Clipboard.SetText(InputSnippet);
        CopyInputSnippetText.Text = "Copied!";
        await Task.Delay(1200);
        CopyInputSnippetText.Text = "Copy XAML";
    }
}
