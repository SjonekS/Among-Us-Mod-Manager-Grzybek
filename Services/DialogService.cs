using System.Windows;
using AmongUsModManager.Services.Interfaces;

namespace AmongUsModManager.Services;

public class DialogService : IDialogService
{
    public event Func<string, string, AppDialogButtons, AppDialogType, Task<AppDialogResult>>? ShowDialogRequested;

    public async Task<AppDialogResult> ShowAsync(
        string message,
        string title,
        AppDialogButtons buttons = AppDialogButtons.OK,
        AppDialogType type = AppDialogType.Information)
    {
        var handler = ShowDialogRequested;
        if (handler != null)
        {
            if (Application.Current?.Dispatcher != null && !Application.Current.Dispatcher.CheckAccess())
            {
                return await await Application.Current.Dispatcher.InvokeAsync(() => handler(message, title, buttons, type));
            }
            return await handler(message, title, buttons, type);
        }

        return AppDialogResult.Cancel;
    }
}
