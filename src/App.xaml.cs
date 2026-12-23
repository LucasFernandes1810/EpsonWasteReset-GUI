using System.Windows;
[assembly: ThemeInfo(ResourceDictionaryLocation.None, ResourceDictionaryLocation.SourceAssembly)]
namespace EwrGui;

public partial class App : Application
{
    public static Settings Settings { get; private set; } = new();

    // Named in installer.iss: setup and uninstall ask for the program to be closed first.
    Mutex? _running;

    protected override void OnStartup(StartupEventArgs e)
    {
        _running = new Mutex(false, "EWR-GUI.Running");
        Settings = Settings.Load();
        Lang.Use(Settings.Language ?? Lang.SystemDefault());
        Theme.Use(Settings.Theme);
        base.OnStartup(e);
    }
}
