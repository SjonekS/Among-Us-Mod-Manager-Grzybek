using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using AmongUsModManager.Models;
using AmongUsModManager.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace AmongUsModManager.Views.Controls;

public partial class SpotlightOverlay : UserControl
{
    private ITutorialService? _tutorialService;
    private Window? _parentWindow;
    private FrameworkElement? _mainContentRoot;

    private TutorialDefinition? _currentTutorial;
    private TutorialStepDefinition? _currentStep;
    private int _currentStepNumber;
    private int _totalSteps;

    private readonly DispatcherTimer _resizeDebounceTimer;

    public SpotlightOverlay()
    {
        InitializeComponent();

        _resizeDebounceTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(25)
        };
        _resizeDebounceTimer.Tick += (s, e) =>
        {
            _resizeDebounceTimer.Stop();
            RefreshSpotlightLayout(animateCallout: false);
        };

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _parentWindow = Window.GetWindow(this);
        if (_parentWindow != null)
        {
            _parentWindow.SizeChanged += OnParentWindowLayoutChanged;
            _parentWindow.LocationChanged += OnParentWindowLocationChanged;
            _parentWindow.StateChanged += OnParentWindowLocationChanged;

            _mainContentRoot = FindElementByName(_parentWindow, "MainContentRoot");
            if (_mainContentRoot != null)
            {
                BlurredBackdrop.Fill = new VisualBrush(_mainContentRoot)
                {
                    Stretch = Stretch.None,
                    AlignmentX = AlignmentX.Left,
                    AlignmentY = AlignmentY.Top
                };
            }
        }

        try
        {
            _tutorialService = App.Services.GetService<ITutorialService>();
            if (_tutorialService != null)
            {
                _tutorialService.StepChanged -= OnStepChanged;
                _tutorialService.TutorialEnded -= OnTutorialEnded;
                _tutorialService.StepChanged += OnStepChanged;
                _tutorialService.TutorialEnded += OnTutorialEnded;

                // Jeśli samouczek został już uruchomiony tuż przed Loaded, zsynchronizuj stan
                if (_tutorialService.IsActive && _tutorialService.ActiveTutorial != null && _tutorialService.CurrentStep != null)
                {
                    OnStepChanged(
                        _tutorialService.ActiveTutorial,
                        _tutorialService.CurrentStep,
                        _tutorialService.CurrentStepIndex + 1,
                        _tutorialService.TotalSteps);
                }
            }
        }
        catch
        {
            SafeAbort();
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_parentWindow != null)
        {
            _parentWindow.SizeChanged -= OnParentWindowLayoutChanged;
            _parentWindow.LocationChanged -= OnParentWindowLocationChanged;
            _parentWindow.StateChanged -= OnParentWindowLocationChanged;
        }

        if (_tutorialService != null)
        {
            _tutorialService.StepChanged -= OnStepChanged;
            _tutorialService.TutorialEnded -= OnTutorialEnded;
        }
    }

    private void OnParentWindowLayoutChanged(object sender, SizeChangedEventArgs e)
    {
        if (Visibility == Visibility.Visible)
        {
            _resizeDebounceTimer.Stop();
            _resizeDebounceTimer.Start();
        }
    }

    private void OnParentWindowLocationChanged(object? sender, EventArgs e)
    {
        if (Visibility == Visibility.Visible)
        {
            _resizeDebounceTimer.Stop();
            _resizeDebounceTimer.Start();
        }
    }

    private void OnStepChanged(TutorialDefinition tutorial, TutorialStepDefinition step, int stepNumber, int totalSteps)
    {
        int? previousTab = _currentStep?.TargetTabIndex;
        bool wasCollapsed = Visibility != Visibility.Visible;

        _currentTutorial = tutorial;
        _currentStep = step;
        _currentStepNumber = stepNumber;
        _totalSteps = totalSteps;

        bool tabChanged = step.TargetTabIndex.HasValue && step.TargetTabIndex != previousTab;

        if (wasCollapsed)
        {
            Opacity = 0;
            Visibility = Visibility.Visible;
            var fadeIn = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(180))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            BeginAnimation(OpacityProperty, fadeIn);
        }
        else if (tabChanged)
        {
            // Płynnie ukryj dymek i starą ramkę podczas animacji przełączania zakładki
            CalloutCard.BeginAnimation(OpacityProperty, new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(80)));
            HighlightCanvas.BeginAnimation(OpacityProperty, new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(80)));
            LeaderLine.Visibility = Visibility.Collapsed;
            AnchorDot.Visibility = Visibility.Collapsed;
        }

        // Gdy zmienia się zakładka, zaczekaj na zakończenie jej animacji wejścia (180 ms)
        if (tabChanged && !wasCollapsed)
        {
            _ = Dispatcher.InvokeAsync(async () =>
            {
                await Task.Delay(200);
                if (_currentStep == step && Visibility == Visibility.Visible)
                {
                    HighlightCanvas.BeginAnimation(OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(140)));
                    RefreshSpotlightLayout(animateCallout: true);
                }
            }, DispatcherPriority.Loaded);
        }
        else if (wasCollapsed && tabChanged)
        {
            _ = Dispatcher.InvokeAsync(async () =>
            {
                await Task.Delay(200);
                if (_currentStep == step && Visibility == Visibility.Visible)
                {
                    RefreshSpotlightLayout(animateCallout: true);
                }
            }, DispatcherPriority.Loaded);
        }
        else
        {
            _ = Dispatcher.InvokeAsync(() =>
            {
                if (_currentStep == step && Visibility == Visibility.Visible)
                {
                    RefreshSpotlightLayout(animateCallout: true);
                }
            }, DispatcherPriority.Render);
        }
    }

    private void OnTutorialEnded(TutorialDefinition tutorial, bool completed)
    {
        _currentTutorial = null;
        _currentStep = null;

        var anim = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(150));
        anim.Completed += (s, e) =>
        {
            Visibility = Visibility.Collapsed;
            BackdropContainer.Clip = null;
            HighlightCanvas.Children.Clear();
            CalloutCard.Visibility = Visibility.Collapsed;
            LeaderLine.Visibility = Visibility.Collapsed;
            AnchorDot.Visibility = Visibility.Collapsed;
            Opacity = 1.0;
        };
        BeginAnimation(OpacityProperty, anim);
    }

    public void RefreshSpotlightLayout(bool animateCallout = false)
    {
        try
        {
            if (_currentTutorial == null || _currentStep == null || _parentWindow == null)
                return;

            if (ActualWidth <= 0 || ActualHeight <= 0)
            {
                UpdateLayout();
                if (ActualWidth <= 0 || ActualHeight <= 0) return;
            }

            // 1. Zaktualizuj teksty dymka i zmierz dokładny rozmiar CalloutCard
            TxtTutorialIcon.Text = _currentStep.Icon;
            TxtTutorialTitle.Text = _currentTutorial.Title;
            TxtStepCounter.Text = $"{_currentStepNumber}/{_totalSteps}";
            TxtStepTitle.Text = _currentStep.Title;
            TxtStepDescription.Text = _currentStep.Description;

            double progress = _totalSteps > 0 ? (double)_currentStepNumber / _totalSteps * 100.0 : 0;
            BarTutorialProgress.Value = progress;

            BtnPrevious.IsEnabled = _currentStepNumber > 1;
            BtnNext.Content = _currentStepNumber == _totalSteps ? "Zakończ ✔" : "Dalej ▶";

            CalloutCard.Visibility = Visibility.Visible;
            CalloutCard.Measure(new Size(370, double.PositiveInfinity));
            CalloutCard.UpdateLayout();

            // 2. Zlokalizuj rzeczywiste kontrolki i utwórz osobne prostokąty wycięć
            var targetCutouts = new List<Rect>();
            double pad = _currentStep.HighlightPadding;

            foreach (var name in _currentStep.TargetControlNames)
            {
                if (string.IsNullOrWhiteSpace(name)) continue;

                var element = (_parentWindow.FindName(name) as FrameworkElement) ?? FindElementByName(_parentWindow, name);
                if (element != null && element.IsVisible && element.ActualWidth > 0 && element.ActualHeight > 0)
                {
                    if (_currentStep.ScrollIntoView)
                    {
                        try
                        {
                            element.BringIntoView();
                            element.UpdateLayout();
                        }
                        catch { }
                    }

                    try
                    {
                        var transform = element.TransformToVisual(this);
                        var bounds = transform.TransformBounds(new Rect(0, 0, element.ActualWidth, element.ActualHeight));

                        double x = Math.Max(0, bounds.Left - pad);
                        double y = Math.Max(0, bounds.Top - pad);
                        double right = Math.Min(ActualWidth, bounds.Right + pad);
                        double bottom = Math.Min(ActualHeight, bounds.Bottom + pad);

                        if (right > x && bottom > y)
                        {
                            targetCutouts.Add(new Rect(x, y, right - x, bottom - y));
                        }
                    }
                    catch { }
                }
            }

            // 3. Zastosuj wycięcia w masce Blur + Dim (Clip = Exclude) i wygeneruj ramki
            var fullRect = new Rect(0, 0, ActualWidth, ActualHeight);
            HighlightCanvas.Children.Clear();

            if (targetCutouts.Count > 0)
            {
                var cutoutGroup = new GeometryGroup { FillRule = FillRule.Nonzero };
                Brush? accentBrush = TryFindResource("AccentColor") as Brush ?? new SolidColorBrush(Color.FromRgb(168, 85, 247));

                foreach (var cutout in targetCutouts)
                {
                    cutoutGroup.Children.Add(new RectangleGeometry(cutout, _currentStep.CornerRadius, _currentStep.CornerRadius));

                    var highlightBorder = new Border
                    {
                        Width = cutout.Width,
                        Height = cutout.Height,
                        BorderBrush = accentBrush,
                        BorderThickness = new Thickness(2),
                        CornerRadius = new CornerRadius(_currentStep.CornerRadius),
                        IsHitTestVisible = false,
                        Effect = new DropShadowEffect
                        {
                            Color = Color.FromRgb(168, 85, 247),
                            BlurRadius = 16,
                            ShadowDepth = 0,
                            Opacity = 0.75
                        }
                    };
                    Canvas.SetLeft(highlightBorder, cutout.X);
                    Canvas.SetTop(highlightBorder, cutout.Y);
                    HighlightCanvas.Children.Add(highlightBorder);
                }

                BackdropContainer.Clip = new CombinedGeometry(
                    GeometryCombineMode.Exclude,
                    new RectangleGeometry(fullRect),
                    cutoutGroup);

                // 4. Ustaw dymek obok wskazanych kontrolek
                PositionCalloutCard(targetCutouts, _currentStep.PreferredPlacement);
            }
            else
            {
                // Bezpieczny fallback gdy kontrolka nie istnieje lub jest ukryta
                BackdropContainer.Clip = new RectangleGeometry(fullRect);
                LeaderLine.Visibility = Visibility.Collapsed;
                AnchorDot.Visibility = Visibility.Collapsed;
                CenterCalloutCard();
            }

            if (animateCallout)
            {
                var fade = new DoubleAnimation(0.55, 1.0, TimeSpan.FromMilliseconds(160))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                var slide = new DoubleAnimation(8.0, 0.0, TimeSpan.FromMilliseconds(160))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                CalloutCard.BeginAnimation(OpacityProperty, fade);
                CalloutTranslate.BeginAnimation(TranslateTransform.YProperty, slide);
            }
        }
        catch
        {
            SafeAbort();
        }
    }

    private void PositionCalloutCard(List<Rect> targetCutouts, CalloutPlacement preferred)
    {
        double cardW = CalloutCard.DesiredSize.Width > 0 ? CalloutCard.DesiredSize.Width : 370;
        double cardH = CalloutCard.DesiredSize.Height > 0 ? CalloutCard.DesiredSize.Height : 230;
        double margin = 20;
        double edgeMargin = 16;

        // Złączony prostokąt grupy do wyznaczenia głównej strony obok kontrolek
        double minX = targetCutouts.Min(r => r.Left);
        double minY = targetCutouts.Min(r => r.Top);
        double maxX = targetCutouts.Max(r => r.Right);
        double maxY = targetCutouts.Max(r => r.Bottom);
        var groupRect = new Rect(minX, minY, maxX - minX, maxY - minY);

        var candidates = new List<CalloutPlacement>();
        if (preferred != CalloutPlacement.Auto)
            candidates.Add(preferred);

        // Sortuj pozostałe kierunki wg największej wolnej przestrzeni
        var spaces = new Dictionary<CalloutPlacement, double>
        {
            [CalloutPlacement.Right] = ActualWidth - groupRect.Right - margin - edgeMargin,
            [CalloutPlacement.Bottom] = ActualHeight - groupRect.Bottom - margin - edgeMargin,
            [CalloutPlacement.Left] = groupRect.Left - margin - edgeMargin,
            [CalloutPlacement.Top] = groupRect.Top - margin - edgeMargin
        };

        foreach (var dir in spaces.OrderByDescending(kv => kv.Value).Select(kv => kv.Key))
        {
            if (!candidates.Contains(dir))
                candidates.Add(dir);
        }

        double bestX = 0;
        double bestY = 0;
        CalloutPlacement chosen = candidates[0];
        bool foundNonOverlapping = false;

        foreach (var dir in candidates)
        {
            var (cx, cy) = ComputeCandidatePosition(groupRect, cardW, cardH, margin, edgeMargin, dir);
            var cardRect = new Rect(cx, cy, cardW, cardH);

            bool overlapsAny = targetCutouts.Any(cutout => cutout.IntersectsWith(cardRect));
            bool fitsSpace = dir switch
            {
                CalloutPlacement.Right => spaces[dir] >= cardW,
                CalloutPlacement.Left => spaces[dir] >= cardW,
                CalloutPlacement.Bottom => spaces[dir] >= cardH,
                CalloutPlacement.Top => spaces[dir] >= cardH,
                _ => false
            };

            if (!overlapsAny && fitsSpace)
            {
                bestX = cx;
                bestY = cy;
                chosen = dir;
                foundNonOverlapping = true;
                break;
            }
        }

        if (!foundNonOverlapping)
        {
            // Wybierz kierunek o najmniejszym nakładaniu (najwięcej wolnego miejsca)
            chosen = candidates.FirstOrDefault(d => d != preferred);
            if (preferred != CalloutPlacement.Auto && spaces[preferred] >= (preferred is CalloutPlacement.Left or CalloutPlacement.Right ? cardW * 0.7 : cardH * 0.7))
                chosen = preferred;
            else
                chosen = spaces.OrderByDescending(kv => kv.Value).First().Key;

            (bestX, bestY) = ComputeCandidatePosition(groupRect, cardW, cardH, margin, edgeMargin, chosen);
        }

        bestX = Math.Round(bestX);
        bestY = Math.Round(bestY);

        Canvas.SetLeft(CalloutCard, bestX);
        Canvas.SetTop(CalloutCard, bestY);

        // Połącz linią i kropką z najbliższym wycięciem
        var finalCardRect = new Rect(bestX, bestY, cardW, cardH);
        var cardCenter = new Point(finalCardRect.X + finalCardRect.Width / 2, finalCardRect.Y + finalCardRect.Height / 2);

        Rect nearestCutout = targetCutouts
            .OrderBy(r =>
            {
                double dx = (r.X + r.Width / 2) - cardCenter.X;
                double dy = (r.Y + r.Height / 2) - cardCenter.Y;
                return (dx * dx) + (dy * dy);
            })
            .First();

        var (anchorPt, lineEndPt) = ComputeConnectorPoints(nearestCutout, finalCardRect, chosen);

        Canvas.SetLeft(AnchorDot, anchorPt.X - (AnchorDot.Width / 2));
        Canvas.SetTop(AnchorDot, anchorPt.Y - (AnchorDot.Height / 2));
        AnchorDot.Visibility = Visibility.Visible;

        LeaderLine.X1 = anchorPt.X;
        LeaderLine.Y1 = anchorPt.Y;
        LeaderLine.X2 = lineEndPt.X;
        LeaderLine.Y2 = lineEndPt.Y;
        LeaderLine.Visibility = Visibility.Visible;
    }

    private (double x, double y) ComputeCandidatePosition(Rect groupRect, double cardW, double cardH, double margin, double edgeMargin, CalloutPlacement dir)
    {
        double x = 0;
        double y = 0;

        switch (dir)
        {
            case CalloutPlacement.Bottom:
                x = groupRect.X + (groupRect.Width / 2) - (cardW / 2);
                y = groupRect.Bottom + margin;
                break;
            case CalloutPlacement.Top:
                x = groupRect.X + (groupRect.Width / 2) - (cardW / 2);
                y = groupRect.Top - cardH - margin;
                break;
            case CalloutPlacement.Right:
                x = groupRect.Right + margin;
                y = groupRect.Y + (groupRect.Height / 2) - (cardH / 2);
                break;
            case CalloutPlacement.Left:
                x = groupRect.Left - cardW - margin;
                y = groupRect.Y + (groupRect.Height / 2) - (cardH / 2);
                break;
        }

        x = Math.Clamp(x, edgeMargin, Math.Max(edgeMargin, ActualWidth - cardW - edgeMargin));
        y = Math.Clamp(y, edgeMargin, Math.Max(edgeMargin, ActualHeight - cardH - edgeMargin));
        return (x, y);
    }

    private static (Point anchor, Point lineEnd) ComputeConnectorPoints(Rect target, Rect card, CalloutPlacement dir)
    {
        Point anchor;
        Point lineEnd;

        switch (dir)
        {
            case CalloutPlacement.Bottom:
                anchor = new Point(Math.Clamp(card.X + card.Width / 2, target.Left + 12, target.Right - 12), target.Bottom);
                lineEnd = new Point(Math.Clamp(anchor.X, card.Left + 18, card.Right - 18), card.Top);
                break;
            case CalloutPlacement.Top:
                anchor = new Point(Math.Clamp(card.X + card.Width / 2, target.Left + 12, target.Right - 12), target.Top);
                lineEnd = new Point(Math.Clamp(anchor.X, card.Left + 18, card.Right - 18), card.Bottom);
                break;
            case CalloutPlacement.Right:
                anchor = new Point(target.Right, Math.Clamp(card.Y + card.Height / 2, target.Top + 12, target.Bottom - 12));
                lineEnd = new Point(card.Left, Math.Clamp(anchor.Y, card.Top + 18, card.Bottom - 18));
                break;
            case CalloutPlacement.Left:
            default:
                anchor = new Point(target.Left, Math.Clamp(card.Y + card.Height / 2, target.Top + 12, target.Bottom - 12));
                lineEnd = new Point(card.Right, Math.Clamp(anchor.Y, card.Top + 18, card.Bottom - 18));
                break;
        }

        return (anchor, lineEnd);
    }

    private void CenterCalloutCard()
    {
        double cardW = CalloutCard.DesiredSize.Width > 0 ? CalloutCard.DesiredSize.Width : 370;
        double cardH = CalloutCard.DesiredSize.Height > 0 ? CalloutCard.DesiredSize.Height : 230;

        Canvas.SetLeft(CalloutCard, Math.Round(Math.Max(16, (ActualWidth - cardW) / 2)));
        Canvas.SetTop(CalloutCard, Math.Round(Math.Max(16, (ActualHeight - cardH) / 2)));
    }

    private void SafeAbort()
    {
        try
        {
            Visibility = Visibility.Collapsed;
            BackdropContainer.Clip = null;
            HighlightCanvas.Children.Clear();
            _tutorialService?.SkipTutorial();
        }
        catch { }
    }

    private FrameworkElement? FindElementByName(DependencyObject parent, string name)
    {
        if (parent == null) return null;

        if (parent is FrameworkElement fe && fe.Name == name)
            return fe;

        int childCount = VisualTreeHelper.GetChildrenCount(parent);
        for (int i = 0; i < childCount; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            var result = FindElementByName(child, name);
            if (result != null) return result;
        }

        return null;
    }

    private void OnMaskMouseDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
    }

    private void OnSkipClicked(object sender, RoutedEventArgs e)
    {
        _tutorialService?.SkipTutorial();
    }

    private void OnPreviousClicked(object sender, RoutedEventArgs e)
    {
        _tutorialService?.PreviousStep();
    }

    private void OnNextClicked(object sender, RoutedEventArgs e)
    {
        _tutorialService?.NextStep();
    }
}
