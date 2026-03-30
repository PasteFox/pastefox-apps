using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PasteFox.Desktop.Views.Pages;

public partial class CreatePastePage : Page
{
    private static readonly Dictionary<string, string> ExtToLang = new()
    {
        ["js"] = "javascript", ["ts"] = "typescript", ["py"] = "python",
        ["java"] = "java", ["cs"] = "csharp", ["cpp"] = "cpp", ["go"] = "go",
        ["rs"] = "rust", ["html"] = "html", ["css"] = "css", ["sql"] = "sql",
        ["json"] = "json", ["sh"] = "bash", ["ps1"] = "powershell", ["md"] = "markdown",
        ["txt"] = "plaintext", ["yaml"] = "yaml", ["yml"] = "yaml", ["xml"] = "xml",
    };

    private static readonly Dictionary<string, long> ExpirationMs = new()
    {
        ["10m"] = 10 * 60_000L, ["1h"] = 3_600_000L, ["1d"] = 86_400_000L,
        ["7d"] = 604_800_000L, ["30d"] = 2_592_000_000L,
    };

    public CreatePastePage() => InitializeComponent();

    private async void Create_Click(object sender, RoutedEventArgs e)
    {
        var content = ContentBox.Text.Trim();
        if (string.IsNullOrEmpty(content)) { ShowStatus("Content is required.", true); return; }

        var body = new Dictionary<string, object> { ["content"] = content };
        if (!string.IsNullOrWhiteSpace(TitleBox.Text)) body["title"] = TitleBox.Text.Trim();

        var lang = (LanguageBox.SelectedItem as ComboBoxItem)?.Tag?.ToString();
        if (!string.IsNullOrEmpty(lang)) body["language"] = lang;

        body["visibility"] = (VisibilityBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "UNLISTED";

        var exp = (ExpirationBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "never";
        if (exp != "never" && ExpirationMs.TryGetValue(exp, out var ms))
            body["expiresAt"] = DateTime.UtcNow.AddMilliseconds(ms).ToString("o");

        var effect = (EffectBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "NONE";
        if (effect != "NONE") body["effect"] = effect;

        try
        {
            var result = await App.Api.PostAsync("/pastes", body);
            if (result?["success"]?.GetValue<bool>() == true)
            {
                var slug = result["data"]?["slug"]?.GetValue<string>() ?? "";
                var url = $"{App.Config.Data.InstanceUrl}/{slug}";
                Clipboard.SetText(url);

                // Track anonymous paste
                if (!App.Api.IsAuthenticated)
                {
                    App.Config.Data.AnonPastes.Insert(0, new Services.AnonPaste
                    {
                        Slug = slug,
                        Title = body.GetValueOrDefault("title")?.ToString() ?? "Untitled",
                        Language = lang ?? "text",
                        Visibility = body["visibility"].ToString()!,
                        CreatedAt = DateTime.UtcNow
                    });
                    if (App.Config.Data.AnonPastes.Count > 5)
                        App.Config.Data.AnonPastes.RemoveRange(5, App.Config.Data.AnonPastes.Count - 5);
                    App.Config.Save();
                }

                ShowStatus($"Paste created — URL copied: {url}", false);
            }
            else
            {
                ShowStatus(result?["error"]?.GetValue<string>() ?? "Failed to create paste.", true);
            }
        }
        catch (Exception ex) { ShowStatus(ex.Message, true); }
    }

    private void FromClipboard_Click(object sender, RoutedEventArgs e)
    {
        if (Clipboard.ContainsText())
            ContentBox.Text = Clipboard.GetText();
    }

    private void ContentBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control)
        {
            Create_Click(sender, e);
            e.Handled = true;
        }
    }

    private void ContentBox_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void ContentBox_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
        {
            try
            {
                ContentBox.Text = File.ReadAllText(files[0]);
                var name = Path.GetFileName(files[0]);
                if (string.IsNullOrWhiteSpace(TitleBox.Text)) TitleBox.Text = name;
                var ext = Path.GetExtension(files[0]).TrimStart('.').ToLower();
                if (ExtToLang.TryGetValue(ext, out var lang))
                {
                    for (int i = 0; i < LanguageBox.Items.Count; i++)
                        if ((LanguageBox.Items[i] as ComboBoxItem)?.Tag?.ToString() == lang)
                        { LanguageBox.SelectedIndex = i; break; }
                }
            }
            catch { /* ignore */ }
        }
    }

    private void ShowStatus(string msg, bool isError)
    {
        StatusText.Text = msg;
        StatusText.Foreground = isError
            ? (SolidColorBrush)FindResource("RedBrush")
            : (SolidColorBrush)FindResource("GreenBrush");
    }
}
