using System.Windows;
using System.Windows.Controls;

namespace SharpCN.Gallery.Pages;

public partial class ExamplesPage : UserControl
{
    public ExamplesPage()
    {
        InitializeComponent();
    }

    private async void OnSignInClick(object sender, RoutedEventArgs e)
    {
        AuthSignInBtn.IsLoading = true;
        AuthSignInBtn.Content = "Signing in...";
        await Task.Delay(900);
        AuthSignInBtn.IsLoading = false;
        AuthSignInBtn.Content = "Sign In";
        AuthStatusAlert.Visibility = Visibility.Visible;
    }
}
