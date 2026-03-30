using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PasteFox.Desktop.Views.Pages;

public partial class ExplorePage : Page
{
    public ExplorePage()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadExplore();
    }

    private async Task LoadExplore()
    {
        StatusText.Text = "Loading...";
        try
        {
            var result = await App.Api.GetAsync("/explore?page=1&limit=20&sort=newest");
            if (result?["success"]?.GetValue<bool>() != true)
            {
                StatusText.Text = result?["error"]?.GetValue<string>() ?? "Failed to load.";
                return;
            }

            var items = result["data"]?["items"]?.AsArray();
            if (items == null || items.Count == 0)
            {
                StatusText.Text = "No public pastes found.";
                return;
            }

            StatusText.Text = "";

            foreach (var item in items)
            {
                var title = item?["title"]?.GetValue<string>() ?? "Untitled";
                var lang = item?["language"]?.GetValue<string>() ?? "text";
                var slug = item?["slug"]?.GetValue<string>() ?? "";
                var author = item?["author"]?["username"]?.GetValue<string>() ?? "";
                var views = item?["viewCount"]?.GetValue<int>() ?? item?["views"]?.GetValue<int>() ?? 0;

                var border = new Border
                {
                    Style = (Style)FindResource("Card"),
                    Cursor = Cursors.Hand,
                    Margin = new Thickness(0, 0, 0, 4),
                    Padding = new Thickness(14, 10, 14, 10)
                };

                var dock = new DockPanel();

                // Open button
                var openBtn = new Button
                {
                    Content = "Open", Style = (Style)FindResource("BtnBase"),
                    FontSize = 11, Padding = new Thickness(10, 4, 10, 4),
                    VerticalAlignment = VerticalAlignment.Center
                };
                var capturedSlug = slug;
                openBtn.Click += (_, _) => Process.Start(new ProcessStartInfo(
                    $"{App.Config.Data.InstanceUrl}/{capturedSlug}") { UseShellExecute = true });
                DockPanel.SetDock(openBtn, Dock.Right);
                dock.Children.Add(openBtn);

                var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                info.Children.Add(new TextBlock
                {
                    Text = title, FontSize = 13, FontWeight = FontWeights.Medium,
                    Foreground = (SolidColorBrush)FindResource("Text0Brush"),
                    TextTrimming = TextTrimming.CharacterEllipsis
                });

                var meta = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 0) };
                meta.Children.Add(MakeMetaText(lang));
                if (!string.IsNullOrEmpty(author))
                    meta.Children.Add(MakeMetaText($"by {author}"));
                meta.Children.Add(MakeMetaText($"{views} views"));
                info.Children.Add(meta);

                dock.Children.Add(info);
                border.Child = dock;

                border.MouseLeftButtonUp += (_, _) => Process.Start(new ProcessStartInfo(
                    $"{App.Config.Data.InstanceUrl}/{capturedSlug}") { UseShellExecute = true });

                ListContent.Children.Add(border);
            }
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Error: {ex.Message}";
        }
    }

    private TextBlock MakeMetaText(string text) => new()
    {
        Text = text, FontSize = 11,
        Foreground = (SolidColorBrush)FindResource("Text3Brush"),
        Margin = new Thickness(0, 0, 10, 0)
    };
}
