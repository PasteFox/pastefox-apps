using System.Windows;
using PasteFox.Desktop.Views.Pages;

namespace PasteFox.Desktop.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        var config = App.Config.Data;
        if (config.AuthMode == "none")
            ContentFrame.Navigate(new OnboardingPage(this));
        else
            NavigateTo("dashboard");
    }

    public void NavigateTo(string view)
    {
        ContentFrame.Navigate(view switch
        {
            "dashboard" => new DashboardPage(),
            "create" => new CreatePastePage(),
            "pastes" => new PasteListPage(),
            "explore" => new ExplorePage(),
            "settings" => new SettingsPage(this),
            "onboarding" => new OnboardingPage(this),
            _ => new DashboardPage()
        });
    }

    public void ShowAuthFlow() => ContentFrame.Navigate(new AuthPage(this));

    private void NavDashboard_Click(object s, RoutedEventArgs e) => NavigateTo("dashboard");
    private void NavCreate_Click(object s, RoutedEventArgs e) => NavigateTo("create");
    private void NavPastes_Click(object s, RoutedEventArgs e) => NavigateTo("pastes");
    private void NavExplore_Click(object s, RoutedEventArgs e) => NavigateTo("explore");
    private void NavSettings_Click(object s, RoutedEventArgs e) => NavigateTo("settings");
}
