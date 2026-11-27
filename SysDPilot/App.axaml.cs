namespace SysDPilot;

public partial class App : Application
{
    public override void Initialize()
    {
        Ui.InitializeErrorHandling();
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }

    // ● properties
    static public ThemeVariant OrangeTheme { get; } = new("Orange", ThemeVariant.Dark);
    static public ThemeVariant OceanTheme { get; } = new("Ocean", ThemeVariant.Dark);
}
