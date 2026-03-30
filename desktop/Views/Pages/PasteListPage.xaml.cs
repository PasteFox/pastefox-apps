using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PasteFox.Desktop.Views.Pages;

public partial class PasteListPage : Page
{
    public PasteListPage()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadPastes();
    }

    private async Task LoadPastes()
    {
        ListContent.Children.Clear();

        if (!App.Api.IsAuthenticated)
        {
            var anon = App.Config.Data.AnonPastes;
            if (anon.Count == 0)
            {
                SubtitleText.Text = "Create a paste to get started.";
                var btn = new Button
                {
                    Content = "+ New Paste",
                    Style = (Style)FindResource("BtnPrimary"),
                    Margin = new Thickness(0, 8, 0, 0)
                };
                btn.Click += (_, _) => ((MainWindow)Window.GetWindow(this)!).NavigateTo("create");
                ListContent.Children.Add(btn);
                return;
            }

            SubtitleText.Text = $"Last {anon.Count} anonymous paste{(anon.Count > 1 ? "s" : "")}";
            foreach (var p in anon)
                AddRow(p.Title, p.Language, p.Slug, p.Visibility);
            return;
        }

        SubtitleText.Text = "Loading...";

        try
        {
            var result = await App.Api.GetAsync("/pastes?page=1&limit=20&sortBy=createdAt&sortOrder=desc");
            if (result?["success"]?.GetValue<bool>() != true)
            {
                SubtitleText.Text = "Could not load pastes.";
                return;
            }

            var items = result["data"]?["items"]?.AsArray();
            var total = result["data"]?["total"]?.GetValue<int>() ?? 0;

            if (items == null || items.Count == 0)
            {
                SubtitleText.Text = "No pastes found.";
                return;
            }

            SubtitleText.Text = $"{total} paste{(total != 1 ? "s" : "")}";

            foreach (var item in items)
            {
                var title = item?["title"]?.GetValue<string>() ?? "Untitled";
                var lang = item?["language"]?.GetValue<string>() ?? "text";
                var slug = item?["slug"]?.GetValue<string>() ?? "";
                var vis = item?["visibility"]?.GetValue<string>() ?? "PUBLIC";
                AddRow(title, lang, slug, vis);
            }
        }
        catch (Exception ex) { SubtitleText.Text = $"Error: {ex.Message}"; }
    }

    private void AddRow(string title, string lang, string slug, string vis)
    {
        var border = new Border
        {
            Style = (Style)FindResource("Card"),
            Margin = new Thickness(0, 0, 0, 4),
            Padding = new Thickness(14, 10, 14, 10),
            Cursor = System.Windows.Input.Cursors.Hand
        };

        var dock = new DockPanel();

        // Actions
        var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(actions, Dock.Right);

        var copyBtn = new Button
        {
            Content = "Copy", Style = (Style)FindResource("BtnBase"),
            FontSize = 11, Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(4, 0, 0, 0)
        };
        var capturedSlug = slug;
        copyBtn.Click += (_, _) => Clipboard.SetText($"{App.Config.Data.InstanceUrl}/{capturedSlug}");
        actions.Children.Add(copyBtn);

        var openBtn = new Button
        {
            Content = "Open", Style = (Style)FindResource("BtnBase"),
            FontSize = 11, Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(4, 0, 0, 0)
        };
        openBtn.Click += (_, _) => Process.Start(new ProcessStartInfo(
            $"{App.Config.Data.InstanceUrl}/{capturedSlug}") { UseShellExecute = true });
        actions.Children.Add(openBtn);
        dock.Children.Add(actions);

        // Info
        var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        info.Children.Add(new TextBlock
        {
            Text = title, FontSize = 13, FontWeight = FontWeights.Medium,
            Foreground = (SolidColorBrush)FindResource("Text0Brush"),
            TextTrimming = TextTrimming.CharacterEllipsis
        });

        var meta = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 0) };
        meta.Children.Add(new TextBlock { Text = lang, FontSize = 11, Foreground = (SolidColorBrush)FindResource("Text3Brush"), Margin = new Thickness(0, 0, 10, 0) });

        var visBrush = vis switch
        {
            "PUBLIC" => (SolidColorBrush)FindResource("GreenBrush"),
            "PRIVATE" => (SolidColorBrush)FindResource("RedBrush"),
            _ => (SolidColorBrush)FindResource("YellowBrush")
        };
        meta.Children.Add(new TextBlock { Text = vis.ToLower(), FontSize = 11, Foreground = visBrush });
        info.Children.Add(meta);
        dock.Children.Add(info);

        border.Child = dock;
        ListContent.Children.Add(border);
    }
}
