using System.IO;
using System.Security.Cryptography;
using System.Text;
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

    // Secrets at rest, encrypted with Windows DPAPI for the current user.
    // DesktopToken/ApiKey above are only written in plain text by old builds
    // (migrated on the next save) or if DPAPI is unavailable.
    public string ProtectedDesktopToken { get; set; } = "";
    public string ProtectedApiKey { get; set; } = "";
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
                if (!string.IsNullOrEmpty(Data.ProtectedDesktopToken))
                    Data.DesktopToken = Unprotect(Data.ProtectedDesktopToken);
                if (!string.IsNullOrEmpty(Data.ProtectedApiKey))
                    Data.ApiKey = Unprotect(Data.ProtectedApiKey);
            }
        }
        catch { Data = new AppConfig(); }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(ConfigDir);
            var plainToken = Data.DesktopToken;
            var plainKey = Data.ApiKey;
            var protectedToken = Protect(plainToken);
            var protectedKey = Protect(plainKey);
            try
            {
                Data.ProtectedDesktopToken = protectedToken ?? "";
                Data.ProtectedApiKey = protectedKey ?? "";
                // Only keep plain text when encryption is not possible.
                Data.DesktopToken = protectedToken is null ? plainToken : "";
                Data.ApiKey = protectedKey is null ? plainKey : "";
                File.WriteAllText(ConfigFile, JsonSerializer.Serialize(Data, JsonOpts));
            }
            finally
            {
                Data.DesktopToken = plainToken;
                Data.ApiKey = plainKey;
            }
        }
        catch { /* ignore */ }
    }

    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("PasteFox.Desktop.Config.v1");

    /// <summary>DPAPI-encrypts a secret; null if DPAPI is unavailable.</summary>
    private static string? Protect(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        try
        {
            var bytes = ProtectedData.Protect(Encoding.UTF8.GetBytes(value), Entropy, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(bytes);
        }
        catch { return null; }
    }

    private static string Unprotect(string value)
    {
        try
        {
            var bytes = ProtectedData.Unprotect(Convert.FromBase64String(value), Entropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(bytes);
        }
        catch { return ""; }
    }
}
