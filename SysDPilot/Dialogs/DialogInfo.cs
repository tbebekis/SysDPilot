namespace SysDPilot;

/// <summary>
/// Carries the outcome and accepted data from a modal dialog.
/// </summary>
/// <typeparam name="T">The type of data returned on acceptance.</typeparam>
/// <param name="ModalResult">The outcome of the dialog.</param>
/// <param name="ResultData">The accepted data, or the default value on cancellation.</param>
public sealed record DialogInfo<T>(ModalResult ModalResult, T ResultData)
{
    /// <summary>Gets whether the user accepted the dialog.</summary>
    public bool Result => ModalResult == ModalResult.Ok;
}
