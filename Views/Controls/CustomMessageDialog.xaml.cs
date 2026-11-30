using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using AmongUsModManager.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace AmongUsModManager.Views.Controls;

public partial class CustomMessageDialog : UserControl
{
    private IDialogService? _dialogService;
    private TaskCompletionSource<AppDialogResult>? _tcs;
    private AppDialogButtons _currentButtons;

    public CustomMessageDialog()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var win = Window.GetWindow(this);
        if (win?.FindName("MainContentRoot") is FrameworkElement contentRoot)
        {
            BlurredBackdrop.Fill = new VisualBrush(contentRoot)
            {
                Stretch = Stretch.None,
                AlignmentX = AlignmentX.Left,
                AlignmentY = AlignmentY.Top
            };
        }

        try
        {
            _dialogService = App.Services.GetService<IDialogService>();
            if (_dialogService != null)
            {
                _dialogService.ShowDialogRequested -= OnShowDialogRequested;
                _dialogService.ShowDialogRequested += OnShowDialogRequested;
            }
        }
        catch { }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_dialogService != null)
        {
            _dialogService.ShowDialogRequested -= OnShowDialogRequested;
        }
        _tcs?.TrySetResult(AppDialogResult.Cancel);
    }

    private async Task<AppDialogResult> OnShowDialogRequested(
        string message,
        string title,
        AppDialogButtons buttons,
        AppDialogType type)
    {
        // Jeśli poprzedni dialog jeszcze czeka, zamknij go bezpiecznie
        _tcs?.TrySetResult(AppDialogResult.Cancel);
        _tcs = new TaskCompletionSource<AppDialogResult>();
        _currentButtons = buttons;

        TxtTitle.Text = title;
        TxtMessage.Text = message;

        ConfigureAppearance(type);
        ConfigureButtons(buttons);

        Opacity = 0;
        Visibility = Visibility.Visible;

        var fadeIn = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(160))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        var scaleIn = new DoubleAnimation(0.95, 1.0, TimeSpan.FromMilliseconds(160))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        var slideIn = new DoubleAnimation(8.0, 0.0, TimeSpan.FromMilliseconds(160))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        BeginAnimation(OpacityProperty, fadeIn);
        CardScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleIn);
        CardScale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleIn);
        CardTranslate.BeginAnimation(TranslateTransform.YProperty, slideIn);

        // Ustaw fokus klawiatury na domyślny przycisk
        _ = Dispatcher.InvokeAsync(() =>
        {
            if (buttons is AppDialogButtons.YesNo or AppDialogButtons.YesNoCancel)
                BtnYes.Focus();
            else
                BtnOk.Focus();
        }, System.Windows.Threading.DispatcherPriority.Input);

        return await _tcs.Task;
    }

    private void ConfigureAppearance(AppDialogType type)
    {
        switch (type)
        {
            case AppDialogType.Warning:
                TxtIcon.Text = "⚠";
                TxtIcon.Foreground = new SolidColorBrush(Color.FromRgb(251, 191, 36));
                IconBadge.Background = new SolidColorBrush(Color.FromRgb(69, 43, 20));
                IconBadge.BorderBrush = new SolidColorBrush(Color.FromRgb(245, 158, 11));
                DialogCard.BorderBrush = new SolidColorBrush(Color.FromRgb(245, 158, 11));
                break;
            case AppDialogType.Error:
                TxtIcon.Text = "✖";
                TxtIcon.Foreground = new SolidColorBrush(Color.FromRgb(252, 165, 165));
                IconBadge.Background = new SolidColorBrush(Color.FromRgb(63, 23, 23));
                IconBadge.BorderBrush = new SolidColorBrush(Color.FromRgb(239, 68, 68));
                DialogCard.BorderBrush = new SolidColorBrush(Color.FromRgb(239, 68, 68));
                break;
            case AppDialogType.Question:
                TxtIcon.Text = "❓";
                TxtIcon.Foreground = new SolidColorBrush(Color.FromRgb(147, 197, 253));
                IconBadge.Background = new SolidColorBrush(Color.FromRgb(30, 41, 59));
                IconBadge.BorderBrush = TryFindResource("AccentColor") as Brush ?? new SolidColorBrush(Color.FromRgb(37, 99, 235));
                DialogCard.BorderBrush = TryFindResource("AccentColor") as Brush ?? new SolidColorBrush(Color.FromRgb(37, 99, 235));
                break;
            case AppDialogType.Information:
            default:
                TxtIcon.Text = "ℹ";
                TxtIcon.Foreground = new SolidColorBrush(Color.FromRgb(147, 197, 253));
                IconBadge.Background = new SolidColorBrush(Color.FromRgb(30, 41, 59));
                IconBadge.BorderBrush = TryFindResource("AccentColor") as Brush ?? new SolidColorBrush(Color.FromRgb(37, 99, 235));
                DialogCard.BorderBrush = TryFindResource("AccentColor") as Brush ?? new SolidColorBrush(Color.FromRgb(37, 99, 235));
                break;
        }
    }

    private void ConfigureButtons(AppDialogButtons buttons)
    {
        if (buttons == AppDialogButtons.YesNoCancel)
        {
            BtnOk.Visibility = Visibility.Collapsed;
            BtnYes.Visibility = Visibility.Visible;
            BtnNo.Visibility = Visibility.Visible;
            BtnCancel.Visibility = Visibility.Visible;
        }
        else if (buttons == AppDialogButtons.YesNo)
        {
            BtnOk.Visibility = Visibility.Collapsed;
            BtnCancel.Visibility = Visibility.Collapsed;
            BtnYes.Visibility = Visibility.Visible;
            BtnNo.Visibility = Visibility.Visible;
        }
        else
        {
            BtnYes.Visibility = Visibility.Collapsed;
            BtnNo.Visibility = Visibility.Collapsed;
            BtnCancel.Visibility = Visibility.Collapsed;
            BtnOk.Visibility = Visibility.Visible;
        }
    }

    private void CloseWithResult(AppDialogResult result)
    {
        var fadeOut = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(130));
        fadeOut.Completed += (s, e) =>
        {
            Visibility = Visibility.Collapsed;
            Opacity = 1.0;
            _tcs?.TrySetResult(result);
        };
        BeginAnimation(OpacityProperty, fadeOut);
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Visibility != Visibility.Visible) return;

        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            CloseWithResult(_currentButtons is AppDialogButtons.YesNo or AppDialogButtons.YesNoCancel ? AppDialogResult.Yes : AppDialogResult.OK);
        }
        else if (e.Key == Key.Escape)
        {
            e.Handled = true;
            CloseWithResult(_currentButtons == AppDialogButtons.YesNo ? AppDialogResult.No : AppDialogResult.Cancel);
        }
    }

    private void OnBackdropMouseDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
    }

    private void OnOkClicked(object sender, RoutedEventArgs e) => CloseWithResult(AppDialogResult.OK);
    private void OnYesClicked(object sender, RoutedEventArgs e) => CloseWithResult(AppDialogResult.Yes);
    private void OnNoClicked(object sender, RoutedEventArgs e) => CloseWithResult(AppDialogResult.No);
    private void OnCancelClicked(object sender, RoutedEventArgs e) => CloseWithResult(AppDialogResult.Cancel);
    private void OnCloseClicked(object sender, RoutedEventArgs e) => CloseWithResult(_currentButtons == AppDialogButtons.YesNo ? AppDialogResult.No : AppDialogResult.Cancel);
}
