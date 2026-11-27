namespace SysDPilot;

/// <summary>
/// Provides access to the main window, dialog owners, and UI error reporting.
/// </summary>
static public class Ui
{
    // ● private methods
    static void DispatcherUnhandledException(object Sender, DispatcherUnhandledExceptionEventArgs Args)
    {
        Console.Error.WriteLine(Args.Exception);
        MainWindow?.AppendActivity(Args.Exception.ToString());
    }
    static void DomainUnhandledException(object Sender, UnhandledExceptionEventArgs Args)
    {
        Console.Error.WriteLine(Args.ExceptionObject);
    }

    // ● internal methods
    /// <summary>
    /// Registers error reporting for the UI dispatcher and the application domain.
    /// </summary>
    static internal void InitializeErrorHandling()
    {
        AppDomain.CurrentDomain.UnhandledException += DomainUnhandledException;
        Dispatcher.UIThread.UnhandledException += DispatcherUnhandledException;
    }

    // ● static public methods
    /// <summary>
    /// Returns the explicit dialog owner or the application's main window.
    /// </summary>
    static public Window ResolveDialogOwner(Window Owner)
        => Owner ?? MainWindow ?? throw new InvalidOperationException("A dialog requires an owner window.");

    // ● properties
    /// <summary>
    /// Gets the main window registered with the desktop lifetime.
    /// </summary>
    static public MainWindow MainWindow
        => (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow as MainWindow;
}
