using System.Windows;
using PasteFox.Desktop.Services;

namespace PasteFox.Desktop;

public partial class App : Application
{
    public static ConfigService Config { get; } = new();
    public static ApiService Api { get; } = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Config.Load();
        Api.Configure(Config.Data.InstanceUrl, Config.Data.DesktopToken, Config.Data.ApiKey);
    }
}
