namespace SysDPilot;

/// <summary>
/// Prompts for a single text value.
/// </summary>
public partial class InputBox : DialogWindow
{
    // ● private methods
    void WindowInitialize()
    {
        btnOk.Click += AnyClick;
        btnCancel.Click += AnyClick;
        Opened += WindowOpened;
    }
    void SetInput(string Message, string Value)
    {
        lblMessage.Text = Message;
        edtValue.Text = Value;
    }
    void WindowOpened(object Sender, EventArgs Args)
    {
        edtValue.Focus();
        edtValue.SelectAll();
    }
    void AnyClick(object Sender, RoutedEventArgs Args)
    {
        if (Sender == btnOk)
            Close(new DialogInfo<string>(ModalResult.Ok, edtValue.Text ?? string.Empty));
        else if (Sender == btnCancel)
            Close();
    }

    // ● constructor
    /// <summary>
    /// Initializes the input controls.
    /// </summary>
    public InputBox()
    {
        InitializeComponent();
        WindowInitialize();
    }

    // ● static public methods
    /// <summary>
    /// Prompts for text and returns the accepted value or a cancellation result.
    /// </summary>
    static public Task<DialogInfo<string>> ShowModal(string Message, string Value = "", Window Owner = null)
    {
        var Dialog = new InputBox();
        Dialog.SetInput(Message, Value);
        return Dialog.ShowModalResult<string>(Owner);
    }
}
