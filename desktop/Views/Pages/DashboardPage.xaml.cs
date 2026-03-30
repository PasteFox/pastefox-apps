using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace PasteFox.Desktop.Views.Pages;

public partial class DashboardPage : Page
{
    public DashboardPage()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadDashboard();
    }

    private async Task LoadDashboard()
    {
        // Stats
        try
        {
            var stats = await App.Api.GetAsync("/stats");
            if (stats?["success"]?.GetValue<bool>() == true && stats["data"] is { } d)
            {
                AddStat(d["totalPastes"]?.GetValue<int>() ?? 0, "PASTES");
                AddStat(d["totalUsers"]?.GetValue<int>() ?? 0, "USERS");
                AddStat(d["totalViews"]?.GetValue<int>() ?? 0, "VIEWS");
                AddStat(d["languages"]?.GetValue<int>() ?? 0, "LANGUAGES");
            }
        }
        catch (Exception ex) { StatusText.Text = $"Could not load stats: {ex.Message}"; }

        // User
        if (App.Api.IsAuthenticated)
        {
            try
            {
                var me = await App.Api.GetAsync("/users/me");
                if (me?["success"]?.GetValue<bool>() == true && me["data"] is { } u)
                {
                    var name = u["displayName"]?.GetValue<string>() ?? u["username"]?.GetValue<string>() ?? "User";
                    var username = u["username"]?.GetValue<string>() ?? "";
                    var initials = name.Length >= 2 ? name[..2].ToUpper() : name.ToUpper();

                    var sp = new StackPanel { Orientation = Orientation.Horizontal };

                    var avatar = new Border
                    {
                        Width = 42, Height = 42, CornerRadius = new CornerRadius(10),
                        Background = (SolidColorBrush)FindResource("AccentDimBrush"),
                        Margin = new Thickness(0, 0, 14, 0)
                    };
                    avatar.Child = new TextBlock
                    {
                        Text = initials, FontWeight = FontWeights.Bold, FontSize = 15,
                        Foreground = (SolidColorBrush)FindResource("AccentBrush"),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    sp.Children.Add(avatar);

                    var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                    info.Children.Add(new TextBlock
                    {
                        Text = $"Welcome, {name}", FontSize = 16, FontWeight = FontWeights.SemiBold,
                        Foreground = (SolidColorBrush)FindResource("Text0Brush")
                    });
                    info.Children.Add(new TextBlock
                    {
                        Text = $"@{username}", FontSize = 12,
                        Foreground = (SolidColorBrush)FindResource("Text3Brush")
                    });
                    sp.Children.Add(info);

                    UserCard.Child = sp;
                    UserCard.Visibility = Visibility.Visible;
                }
            }
            catch { /* silent */ }

            // Recent pastes
            try
            {
                var pastes = await App.Api.GetAsync("/pastes?page=1&limit=5&sortBy=createdAt&sortOrder=desc");
                if (pastes?["success"]?.GetValue<bool>() == true)
                {
                    var items = pastes["data"]?["items"]?.AsArray();
                    if (items?.Count > 0)
                    {
                        var sp = new StackPanel();
                        sp.Children.Add(new TextBlock
                        {
                            Text = "Recent Pastes", Style = (Style)FindResource("SectionLabel")
                        });

                        foreach (var item in items)
                        {
                            var title = item?["title"]?.GetValue<string>() ?? "Untitled";
                            var lang = item?["language"]?.GetValue<string>() ?? "text";
                            var vis = item?["visibility"]?.GetValue<string>() ?? "PUBLIC";

                            var row = new Border
                            {
                                Background = new SolidColorBrush(Color.FromArgb(8, 255, 255, 255)),
                                CornerRadius = new CornerRadius(6),
                                Padding = new Thickness(12, 8, 12, 8),
                                Margin = new Thickness(0, 0, 0, 4),
                                Cursor = System.Windows.Input.Cursors.Hand
                            };

                            var rowSp = new StackPanel();
                            rowSp.Children.Add(new TextBlock
                            {
                                Text = title, FontSize = 13, FontWeight = FontWeights.Medium,
                                Foreground = (SolidColorBrush)FindResource("Text0Brush")
                            });

                            var meta = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 0) };
                            meta.Children.Add(new TextBlock
                            {
                                Text = lang, FontSize = 11,
                                Foreground = (SolidColorBrush)FindResource("Text3Brush"),
                                Margin = new Thickness(0, 0, 10, 0)
                            });

                            var visBrush = vis switch
                            {
                                "PUBLIC" => (SolidColorBrush)FindResource("GreenBrush"),
                                "PRIVATE" => (SolidColorBrush)FindResource("RedBrush"),
                                _ => (SolidColorBrush)FindResource("YellowBrush")
                            };
                            meta.Children.Add(new TextBlock
                            {
                                Text = vis.ToLower(), FontSize = 11, Foreground = visBrush
                            });

                            rowSp.Children.Add(meta);
                            row.Child = rowSp;
                            sp.Children.Add(row);
                        }

                        RecentCard.Child = sp;
                        RecentCard.Visibility = Visibility.Visible;
                    }
                }
            }
            catch { /* silent */ }
        }
        else
        {
            // Show anon pastes if any
            var anon = App.Config.Data.AnonPastes;
            if (anon.Count > 0)
            {
                var sp = new StackPanel();
                sp.Children.Add(new TextBlock { Text = "Recent Pastes", Style = (Style)FindResource("SectionLabel") });
                foreach (var p in anon)
                {
                    sp.Children.Add(new TextBlock
                    {
                        Text = $"{p.Title}  ·  {p.Language}",
                        FontSize = 12, Foreground = (SolidColorBrush)FindResource("Text1Brush"),
                        Margin = new Thickness(0, 3, 0, 3)
                    });
                }
                RecentCard.Child = sp;
                RecentCard.Visibility = Visibility.Visible;
            }
        }
    }

    private void AddStat(int value, string label)
    {
        var border = new Border
        {
            Background = (SolidColorBrush)FindResource("Bg1Brush"),
            BorderBrush = (SolidColorBrush)FindResource("BorderBrush"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(14),
            Margin = new Thickness(0, 0, 8, 0)
        };
        var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        sp.Children.Add(new TextBlock
        {
            Text = value.ToString("N0"), FontSize = 24, FontWeight = FontWeights.Bold,
            Foreground = (SolidColorBrush)FindResource("AccentBrush"),
            HorizontalAlignment = HorizontalAlignment.Center
        });
        sp.Children.Add(new TextBlock
        {
            Text = label, FontSize = 9, FontWeight = FontWeights.SemiBold,
            Foreground = (SolidColorBrush)FindResource("Text3Brush"),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 2, 0, 0)
        });
        border.Child = sp;
        StatsGrid.Children.Add(border);
    }

    private void NewPaste_Click(object s, RoutedEventArgs e) =>
        ((MainWindow)Window.GetWindow(this)!).NavigateTo("create");

    private void Explore_Click(object s, RoutedEventArgs e) =>
        ((MainWindow)Window.GetWindow(this)!).NavigateTo("explore");

    private void OpenBrowser_Click(object s, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo(App.Config.Data.InstanceUrl) { UseShellExecute = true });
}
