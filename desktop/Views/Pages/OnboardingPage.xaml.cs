using System.Windows;
using System.Windows.Controls;

namespace PasteFox.Desktop.Views.Pages;

public partial class OnboardingPage : Page
{
    private readonly MainWindow _main;

    public OnboardingPage(MainWindow main)
    {
        InitializeComponent();
        _main = main;
    }

    private void SignIn_Click(object sender, RoutedEventArgs e) => _main.ShowAuthFlow();

    private void Anonymous_Click(object sender, RoutedEventArgs e)
    {
        App.Config.Data.AuthMode = "anonymous";
        App.Config.Save();
        _main.NavigateTo("dashboard");
    }
}
