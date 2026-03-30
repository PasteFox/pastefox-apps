using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PasteFox.Desktop.Services;

public class AppConfig
{
    public string ApiKey { get; set; } = "";
    public string DesktopToken { get; set; } = "";
    public string InstanceUrl { get; set; } = "https://pastefox.com";
    public string DefaultVisibility { get; set; } = "UNLISTED";
    public string DefaultExpiration { get; set; } = "never";
    public string Theme { get; set; } = "dark";
    public string Locale { get; set; } = "en";
    public string AuthMode { get; set; } = "none"; // none, anonymous, authenticated
    public bool ClipboardMonitor { get; set; }
    public bool MinimizeToTray { get; set; } = true;
    public bool StartWithWindows { get; set; }
    public bool StartMinimized { get; set; }
    public bool Notifications { get; set; } = true;
    public List<AnonPaste> AnonPastes { get; set; } = [];
}

public class AnonPaste
{
    public string Slug { get; set; } = "";
    public string Title { get; set; } = "";
    public string Language { get; set; } = "text";
    public string Visibility { get; set; } = "PUBLIC";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class ConfigService
{
    private static readonly string ConfigDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".pastefox");
    private static readonly string ConfigFile = Path.Combine(ConfigDir, "desktop-config.json");

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public AppConfig Data { get; private set; } = new();

    public void Load()
    {
        try
        {
            if (File.Exists(ConfigFile))
            {
                var json = File.ReadAllText(ConfigFile);
                Data = JsonSerializer.Deserialize<AppConfig>(json, JsonOpts) ?? new AppConfig();
            }
        }
        catch { Data = new AppConfig(); }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(ConfigDir);
            File.WriteAllText(ConfigFile, JsonSerializer.Serialize(Data, JsonOpts));
        }
        catch { /* ignore */ }
    }
}
