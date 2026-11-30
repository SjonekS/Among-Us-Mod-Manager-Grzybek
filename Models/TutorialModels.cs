using System;
using System.Collections.Generic;

namespace AmongUsModManager.Models;

public enum TutorialStatus
{
    NotStarted,
    InProgress,
    Completed,
    Skipped
}

public class TutorialState
{
    public string TutorialId { get; set; } = "";
    public string Version { get; set; } = "v1";
    public TutorialStatus Status { get; set; } = TutorialStatus.NotStarted;
    public int LastCompletedStep { get; set; } = 0;
    public DateTimeOffset? CompletedAt { get; set; }
    public DateTimeOffset? SkippedAt { get; set; }
}

public enum CalloutPlacement
{
    Auto,
    Right,
    Bottom,
    Left,
    Top
}

public class TutorialStepDefinition
{
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Icon { get; set; } = "💡";

    /// <summary>
    /// Lista nazw kontrolek (x:Name w MainWindow), które mają zostać podświetlone.
    /// Jeśli lista zawiera kilka nazw, otwór spotlight obejmie ich wspólny prostokąt.
    /// </summary>
    public List<string> TargetControlNames { get; set; } = new();

    /// <summary>
    /// Wymagana zakładka (0=Steam, 1=Instancje, 2=Przeglądarka, 3=Pomoc, 4=Ustawienia).
    /// Jeśli podana, silnik samouczka automatycznie przełączy zakładkę przed podświetleniem.
    /// </summary>
    public int? TargetTabIndex { get; set; }

    /// <summary>
    /// Preferowany kierunek wyświetlania dymku.
    /// </summary>
    public CalloutPlacement PreferredPlacement { get; set; } = CalloutPlacement.Auto;

    /// <summary>
    /// Czy automatycznie przewinąć ScrollViewer do wskazywanej kontrolki.
    /// </summary>
    public bool ScrollIntoView { get; set; } = true;

    /// <summary>
    /// Dodatkowy margines wokół kontrolki w otworze spotlight (w pikselach).
    /// </summary>
    public double HighlightPadding { get; set; } = 6.0;

    /// <summary>
    /// Zaokrąglenie rogów otworu podświetlenia (w pikselach).
    /// </summary>
    public double CornerRadius { get; set; } = 8.0;
}

public class TutorialDefinition
{
    public string Id { get; set; } = "";
    public string Version { get; set; } = "v1";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public List<TutorialStepDefinition> Steps { get; set; } = new();
}
