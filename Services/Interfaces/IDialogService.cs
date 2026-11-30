namespace AmongUsModManager.Services.Interfaces;

public enum AppDialogType
{
    Information,
    Warning,
    Error,
    Question
}

public enum AppDialogButtons
{
    OK,
    YesNo,
    YesNoCancel
}

public enum AppDialogResult
{
    OK,
    Yes,
    No,
    Cancel
}

public interface IDialogService
{
    event Func<string, string, AppDialogButtons, AppDialogType, Task<AppDialogResult>>? ShowDialogRequested;

    Task<AppDialogResult> ShowAsync(
        string message,
        string title,
        AppDialogButtons buttons = AppDialogButtons.OK,
        AppDialogType type = AppDialogType.Information);
}
