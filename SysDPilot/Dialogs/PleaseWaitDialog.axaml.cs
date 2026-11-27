namespace SysDPilot;

/// <summary>
/// Displays a modal progress indicator while an asynchronous operation runs.
/// </summary>
public partial class PleaseWaitDialog : Window
{
    // ● private fields
    bool fCanClose;

    // ● protected methods
    /// <summary>
    /// Prevents direct window dismissal while the operation is running.
    /// </summary>
    protected override void OnClosing(WindowClosingEventArgs Args)
    {
        base.OnClosing(Args);
        if (!fCanClose && Args.CloseReason == WindowCloseReason.WindowClosing)
            Args.Cancel = true;
    }

    // ● constructor
    /// <summary>
    /// Initializes the progress dialog controls.
    /// </summary>
    public PleaseWaitDialog()
    {
        InitializeComponent();
    }

    // ● static public methods
    /// <summary>
    /// Shows the dialog for the duration of the operation and propagates operation errors.
    /// </summary>
    static public async Task ShowWhile(string Message, Func<Task> Operation, Window Owner = null)
    {
        ArgumentNullException.ThrowIfNull(Operation);

        var Dialog = new PleaseWaitDialog();
        Dialog.lblMessage.Text = Message;
        Task Completion = Dialog.ShowDialog(Ui.ResolveDialogOwner(Owner));
        try
        {
            await Operation();
        }
        finally
        {
            if (Dialog.IsVisible)
                Dialog.CloseDialog();

            await Completion;
        }
    }

    // ● public methods
    /// <summary>Closes the dialog after the operation ends.</summary>
    public void CloseDialog()
    {
        fCanClose = true;
        Close();
    }
}
