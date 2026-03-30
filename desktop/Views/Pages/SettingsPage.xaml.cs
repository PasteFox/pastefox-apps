using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PasteFox.Desktop.Views.Pages;

public partial class SettingsPage : Page
{
    private readonly MainWindow _main;

    public SettingsPage(MainWindow main)
    {
        InitializeComponent();
        _main = main;
        Loaded += (_, _) => LoadSettings();
    }

    private void LoadSettings()
    {
        var cfg = App.Config.Data;
        UrlBox.Text = cfg.InstanceUrl;

        SelectByTag(DefVisBox, cfg.DefaultVisibility);
        SelectByTag(DefExpBox, cfg.DefaultExpiration);

        var version = Assembly.GetExecutingAssembly().GetName().Version;
        VersionText.Text = $"PasteFox Desktop v{version?.Major}.{version?.Minor}.{version?.Build}";

        // Account section
        AccountSection.Children.Clear();
        if (cfg.AuthMode == "authenticated")
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(new TextBlock
            {
                Text = "Signed in",
                FontSize = 12, Foreground = (SolidColorBrush)FindResource("GreenBrush"),
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0)
            });
            var logoutBtn = new Button
            {
                Content = "Sign out", Style = (Style)FindResource("BtnDanger"),
                FontSize = 11, Padding = new Thickness(10, 4, 10, 4)
            };
            logoutBtn.Click += (_, _) =>
            {
                cfg.AuthMode = "none";
                cfg.DesktopToken = "";
                cfg.ApiKey = "";
                App.Config.Save();
                App.Api.Configure(cfg.InstanceUrl, "", "");
                _main.NavigateTo("onboarding");
            };
            sp.Children.Add(logoutBtn);
            AccountSection.Children.Add(sp);
        }
        else
        {
            var btn = new Button
            {
                Content = "Sign in or Register", Style = (Style)FindResource("BtnPrimary"),
                FontSize = 12, Padding = new Thickness(14, 6, 14, 6)
            };
            btn.Click += (_, _) => _main.ShowAuthFlow();
            AccountSection.Children.Add(btn);
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var cfg = App.Config.Data;
        cfg.InstanceUrl = UrlBox.Text.TrimEnd('/');
        cfg.DefaultVisibility = GetTag(DefVisBox) ?? "UNLISTED";
        cfg.DefaultExpiration = GetTag(DefExpBox) ?? "never";
        App.Config.Save();
        App.Api.Configure(cfg.InstanceUrl, cfg.DesktopToken, cfg.ApiKey);
    }

    private async void CheckUpdates_Click(object sender, RoutedEventArgs e)
    {
        var update = await App.Api.CheckForUpdates();
        if (update == null)
        {
            MessageBox.Show("Could not check for updates.", "PasteFox", MessageBoxButton.OK);
            return;
        }

        var current = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.0.0";
        if (string.Compare(update.Value.Latest, current, StringComparison.Ordinal) > 0)
        {
            var result = MessageBox.Show(
                $"Version {update.Value.Latest} is available (you have {current}).\n\nDownload now?",
                "PasteFox Update", MessageBoxButton.YesNo);
            if (result == MessageBoxResult.Yes && !string.IsNullOrEmpty(update.Value.DownloadUrl))
                Process.Start(new ProcessStartInfo(update.Value.DownloadUrl) { UseShellExecute = true });
        }
        else
        {
            MessageBox.Show("You're up to date.", "PasteFox", MessageBoxButton.OK);
        }
    }

    private static void SelectByTag(ComboBox box, string tag)
    {
        for (int i = 0; i < box.Items.Count; i++)
            if ((box.Items[i] as ComboBoxItem)?.Tag?.ToString() == tag)
            { box.SelectedIndex = i; return; }
    }

    private static string? GetTag(ComboBox box) => (box.SelectedItem as ComboBoxItem)?.Tag?.ToString();
}
