using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace PasteFox.Desktop.Views.Pages;

public partial class AuthPage : Page
{
    private readonly MainWindow _main;
    private DispatcherTimer? _pollTimer;
    private string _authCode = "";
    private string _authUrl = "";

    public AuthPage(MainWindow main)
    {
        InitializeComponent();
        _main = main;
        Loaded += async (_, _) => await StartAuth();
    }

    private async Task StartAuth()
    {
        ShowStep("Establishing connection...", "Please wait.", true);

        var (success, code, authUrl, error) = await App.Api.StartDesktopAuth();

        if (!success)
        {
            ShowStep("Connection failed", error, false, isError: true);
            return;
        }

        _authCode = code;
        _authUrl = authUrl;

        // Open browser
        Process.Start(new ProcessStartInfo(authUrl) { UseShellExecute = true });

        StepsPanel.Children.Clear();
        AddStep("1", "Browser opened", "Sign in or create an account in your browser.", Brushes.ForestGreen);
        AddStepWithSpinner("Waiting for authorization...",
            "Once you sign in and authorize the app in your browser, it will continue here automatically.");

        UrlTextBox.Text = authUrl;
        UrlBox.Visibility = Visibility.Visible;
        CancelBtn.Visibility = Visibility.Visible;

        // Start polling
        _pollTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.5) };
        _pollTimer.Tick += async (_, _) => await Poll();
        _pollTimer.Start();
    }

    private async Task Poll()
    {
        if (string.IsNullOrEmpty(_authCode)) return;

        var (status, token, user) = await App.Api.PollDesktopAuth(_authCode);

        if (status == "authenticated" && !string.IsNullOrEmpty(token))
        {
            StopPolling();
            App.Config.Data.DesktopToken = token;
            App.Config.Data.AuthMode = "authenticated";

            var username = user?["username"]?.GetValue<string>() ?? "";
            if (user?["locale"] is { } loc)
                App.Config.Data.Locale = loc.GetValue<string>();

            App.Config.Save();
            App.Api.Configure(App.Config.Data.InstanceUrl, token, "");

            StepsPanel.Children.Clear();
            AddStep("✓", string.IsNullOrEmpty(username) ? "Connected" : $"Connected as {username}",
                "Redirecting...", Brushes.ForestGreen);

            await Task.Delay(800);
            _main.NavigateTo("dashboard");
        }
        else if (status is "expired" or "revoked" or "consumed" or "invalid")
        {
            StopPolling();
            UrlBox.Visibility = Visibility.Collapsed;
            CancelBtn.Visibility = Visibility.Collapsed;
            ShowStep(status == "revoked" ? "Authorization cancelled" : status == "expired" ? "Code expired" : "Sign-in failed",
                status == "revoked" ? "Cancelled from the browser." : "Please try again.",
                false, isError: true, showRetry: true);
        }
    }

    private void StopPolling()
    {
        _pollTimer?.Stop();
        _pollTimer = null;
        _authCode = "";
    }

    private void ShowStep(string title, string desc, bool loading, bool isError = false, bool showRetry = false)
    {
        StepsPanel.Children.Clear();
        if (loading)
            AddStepWithSpinner(title, desc);
        else if (isError)
        {
            AddStep("!", title, desc, Brushes.IndianRed);
            if (showRetry)
            {
                var btn = new Button
                {
                    Content = "Try again",
                    Style = (Style)FindResource("BtnPrimary"),
                    Margin = new Thickness(40, 8, 0, 0),
                    Padding = new Thickness(14, 6, 14, 6),
                    FontSize = 12
                };
                btn.Click += async (_, _) => await StartAuth();
                StepsPanel.Children.Add(btn);
            }
        }
        else
            AddStep("✓", title, desc, Brushes.ForestGreen);
    }

    private void AddStep(string number, string title, string desc, Brush? color = null)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 6) };

        var circle = new Border
        {
            Width = 28, Height = 28, CornerRadius = new CornerRadius(14),
            Background = new SolidColorBrush(Color.FromArgb(30, 59, 130, 246)),
            Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Top
        };
        circle.Child = new TextBlock
        {
            Text = number, FontSize = 12, FontWeight = FontWeights.Bold,
            Foreground = color ?? (SolidColorBrush)FindResource("AccentBrush"),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
        };
        sp.Children.Add(circle);

        var text = new StackPanel();
        text.Children.Add(new TextBlock { Text = title, FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = (SolidColorBrush)FindResource("Text0Brush") });
        text.Children.Add(new TextBlock { Text = desc, FontSize = 11, Foreground = (SolidColorBrush)FindResource("Text3Brush"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
        sp.Children.Add(text);

        StepsPanel.Children.Add(sp);
    }

    private void AddStepWithSpinner(string title, string desc)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 6) };

        var dot = new Border
        {
            Width = 28, Height = 28, CornerRadius = new CornerRadius(14),
            Background = new SolidColorBrush(Color.FromArgb(30, 59, 130, 246)),
            Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Top
        };
        var innerDot = new Border
        {
            Width = 8, Height = 8, CornerRadius = new CornerRadius(4),
            Background = (SolidColorBrush)FindResource("AccentBrush"),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
        };
        dot.Child = innerDot;
        sp.Children.Add(dot);

        var text = new StackPanel();
        text.Children.Add(new TextBlock { Text = title, FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = (SolidColorBrush)FindResource("Text0Brush") });
        text.Children.Add(new TextBlock { Text = desc, FontSize = 11, Foreground = (SolidColorBrush)FindResource("Text3Brush"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0), MaxWidth = 320 });
        sp.Children.Add(text);

        StepsPanel.Children.Add(sp);
    }

    private void Back_Click(object s, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(_authCode))
            _ = App.Api.CancelDesktopAuth(_authCode);
        StopPolling();
        _main.NavigateTo("onboarding");
    }

    private void Cancel_Click(object s, RoutedEventArgs e) => Back_Click(s, e);

    private void CopyUrl_Click(object s, RoutedEventArgs e)
    {
        Clipboard.SetText(_authUrl);
    }
}
