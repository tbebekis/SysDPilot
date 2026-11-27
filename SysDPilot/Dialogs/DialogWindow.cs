namespace SysDPilot;

/// <summary>
/// Provides owner resolution and consistent cancellation for dialogs that return data.
/// </summary>
public class DialogWindow : Window
{
    // ● protected methods
    /// <summary>
    /// Shows the dialog and converts a window close without a result to cancellation.
    /// </summary>
    protected async Task<DialogInfo<T>> ShowModalResult<T>(Window Owner)
        => await ShowDialog<DialogInfo<T>>(Ui.ResolveDialogOwner(Owner))
            ?? new DialogInfo<T>(ModalResult.Cancel, default);
}
