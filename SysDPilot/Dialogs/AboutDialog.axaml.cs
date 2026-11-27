namespace SysDPilot;

/// <summary>
/// Displays SysDPilot product and runtime information.
/// </summary>
public partial class AboutDialog : Window
{
    // ● private methods
    void WindowInitialize()
    {
        btnClose.Click += AnyClick;
        btnCopySystemInfo.Click += AnyClick;

        lblVersion.Text = GetVersion(typeof(AboutDialog).Assembly);
        lblRuntime.Text = RuntimeInformation.FrameworkDescription;
        lblDesktopUi.Text = $"Avalonia {GetVersion(typeof(Application).Assembly)}";
    }
    static string GetVersion(Assembly Assembly)
    {
        string Version = Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(Version))
            return Version.Split('+', 2)[0];

        return Assembly.GetName().Version?.ToString(3) ?? "Unknown";
    }
    async Task CopySystemInfoAsync()
    {
        if (Clipboard == null)
            return;

        string Details = string.Join(Environment.NewLine,
            $"SysDPilot {lblVersion.Text}",
            $"Runtime: {lblRuntime.Text}",
            $"Desktop UI: {lblDesktopUi.Text}",
            $"OS: {RuntimeInformation.OSDescription}",
            $"OS architecture: {RuntimeInformation.OSArchitecture}",
            $"Process architecture: {RuntimeInformation.ProcessArchitecture}");
        await Clipboard.SetTextAsync(Details);
        await MessageBox.Info("System information copied to clipboard.", this);
    }
    async void AnyClick(object Sender, RoutedEventArgs Args)
    {
        if (Sender == btnClose)
            Close();
        else if (Sender == btnCopySystemInfo)
            await CopySystemInfoAsync();
    }

    // ● constructor
    /// <summary>
    /// Initializes the about dialog.
    /// </summary>
    public AboutDialog()
    {
        InitializeComponent();
        WindowInitialize();
    }

    // ● static public methods
    /// <summary>
    /// Shows product information in a modal dialog.
    /// </summary>
    static public Task ShowModal(Window Owner = null)
        => new AboutDialog().ShowDialog(Ui.ResolveDialogOwner(Owner));
}
