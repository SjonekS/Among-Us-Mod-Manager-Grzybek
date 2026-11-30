using System;
using System.Collections.Generic;
using AmongUsModManager.Models;

namespace AmongUsModManager.Services.Interfaces;

public interface ITutorialService
{
    event Action<TutorialDefinition, TutorialStepDefinition, int, int>? StepChanged;
    event Action<TutorialDefinition, bool>? TutorialEnded;
    event Action<int>? RequestSwitchTab;

    bool IsActive { get; }
    TutorialDefinition? ActiveTutorial { get; }
    TutorialStepDefinition? CurrentStep { get; }
    int CurrentStepIndex { get; }
    int TotalSteps { get; }

    IReadOnlyList<TutorialDefinition> GetAllTutorials();
    TutorialState GetState(string tutorialId);
    bool ShouldAutoStart(string tutorialId);
    bool StartTutorial(string tutorialId, bool resumeIfPossible = false);
    void NextStep();
    void PreviousStep();
    void SkipTutorial();
    void ResetTutorialState(string tutorialId);
}
