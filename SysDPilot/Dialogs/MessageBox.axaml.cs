namespace SysDPilot;

/// <summary>
/// Shows an informational message, an error, or a confirmation prompt.
/// </summary>
public partial class MessageBox : Window
{
    // ● private methods
    void WindowInitialize()
    {
        btnAccept.Click += AnyClick;
        btnDecline.Click += AnyClick;
    }
    void AnyClick(object Sender, RoutedEventArgs Args)
    {
        Close(Sender == btnAccept);
    }
    async Task LoadDetailsAsync(Func<CancellationToken, Task<string>> ReadDetails, CancellationToken CancellationToken)
    {
        try
        {
            string Details = await ReadDetails(CancellationToken);
            if (!CancellationToken.IsCancellationRequested)
                edtDetails.Text = string.IsNullOrWhiteSpace(Details) ? "No recent journal entries." : Details;
        }
        catch (OperationCanceledException) when (CancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception Error) when (Error is Win32Exception or InvalidOperationException or TimeoutException)
        {
            if (!CancellationToken.IsCancellationRequested)
                edtDetails.Text = $"Could not read the service log.{Environment.NewLine}{Error.Message}";
        }
    }
    static async Task<bool> ShowMessage(string Title, string Message, bool Confirm, Window Owner,
        Func<CancellationToken, Task<string>> ReadDetails = null)
    {
        var Dialog = new MessageBox();
        Dialog.Title = Title;
        Dialog.lblMessage.Text = Message;
        Dialog.btnAccept.Content = Confirm ? "Yes" : "OK";
        Dialog.btnAccept.IsDefault = !Confirm;
        Dialog.btnAccept.IsCancel = !Confirm;
        Dialog.btnDecline.IsVisible = Confirm;
        Dialog.btnDecline.IsDefault = Confirm;
        Dialog.btnDecline.IsCancel = Confirm;
        if (ReadDetails == null)
            return await Dialog.ShowDialog<bool>(Ui.ResolveDialogOwner(Owner));

        Dialog.Width = 680;
        Dialog.expServiceLog.IsVisible = true;
        Dialog.edtDetails.Text = "Reading the service log…";
        using (var Read = new CancellationTokenSource())
        {
            Task<bool> Completion = Dialog.ShowDialog<bool>(Ui.ResolveDialogOwner(Owner));
            Task Details = Dialog.LoadDetailsAsync(ReadDetails, Read.Token);
            try
            {
                return await Completion;
            }
            finally
            {
                Read.Cancel();
                await Details;
            }
        }
    }

    // ● constructor
    /// <summary>
    /// Initializes the message box controls.
    /// </summary>
    public MessageBox()
    {
        InitializeComponent();
        WindowInitialize();
    }

    // ● static public methods
    /// <summary>Shows an informational message.</summary>
    static public Task Info(string Message, Window Owner = null)
        => ShowMessage("Information", Message, false, Owner);
    /// <summary>Shows an error message.</summary>
    static public Task Error(string Message, Window Owner = null)
        => ShowMessage("Error", Message, false, Owner);
    /// <summary>Shows an error with a collapsible service log loaded in the background.</summary>
    static public Task ServiceError(string Message, Func<CancellationToken, Task<string>> ReadDetails, Window Owner = null)
        => ShowMessage("Error", Message, false, Owner, ReadDetails);
    /// <summary>Shows the message from an exception.</summary>
    static public Task Error(Exception Exception, Window Owner = null)
        => Error(Exception.Message, Owner);
    /// <summary>Returns true only when the user selects Yes.</summary>
    static public Task<bool> YesNo(string Message, Window Owner = null)
        => ShowMessage("Confirm", Message, true, Owner);
}
