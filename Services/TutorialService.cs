using System;
using System.Collections.Generic;
using System.Linq;
using AmongUsModManager.Models;
using AmongUsModManager.Services.Interfaces;

namespace AmongUsModManager.Services;

public class TutorialService : ITutorialService
{
    private readonly IConfigService _configService;
    private readonly Dictionary<string, TutorialDefinition> _definitions = new(StringComparer.OrdinalIgnoreCase);

    public event Action<TutorialDefinition, TutorialStepDefinition, int, int>? StepChanged;
    public event Action<TutorialDefinition, bool>? TutorialEnded;
    public event Action<int>? RequestSwitchTab;

    public bool IsActive => ActiveTutorial != null;
    public TutorialDefinition? ActiveTutorial { get; private set; }
    public TutorialStepDefinition? CurrentStep => 
        (ActiveTutorial != null && CurrentStepIndex >= 0 && CurrentStepIndex < ActiveTutorial.Steps.Count)
            ? ActiveTutorial.Steps[CurrentStepIndex]
            : null;

    public int CurrentStepIndex { get; private set; } = 0;
    public int TotalSteps => ActiveTutorial?.Steps.Count ?? 0;

    public TutorialService(IConfigService configService)
    {
        _configService = configService;
        RegisterBuiltInTutorials();
    }

    private void RegisterBuiltInTutorials()
    {
        // ─────────────────────────────────────────────────────────────────
        // 1. core_v1: Podstawy programu (Nawigacja -> Pomoc/Ustawienia -> Steam)
        // ─────────────────────────────────────────────────────────────────
        var core = new TutorialDefinition
        {
            Id = "core_v1",
            Version = "v1",
            Title = "Podstawy programu",
            Description = "Interaktywny przewodnik po pasku nawigacji, pomocy, ustawieniach oraz głównej instalacji Steam.",
            Steps = new List<TutorialStepDefinition>
            {
                new()
                {
                    Title = "Górny pasek nawigacyjny",
                    Description = "To główne miejsce poruszania się po programie. W dowolnym momencie możesz przełączać się stąd do wszystkich najważniejszych części aplikacji.",
                    Icon = "🧭",
                    TargetControlNames = new() { "CatBar" },
                    TargetTabIndex = 0,
                    PreferredPlacement = CalloutPlacement.Bottom
                },
                new()
                {
                    Title = "Główne sekcje programu",
                    Description = "• Steam – zarządzanie główną instalacją gry.\n• Instancje – tworzenie niezależnych kopii gry.\n• Przeglądarka – katalog dodatkowych modów społeczności.",
                    Icon = "🧩",
                    TargetControlNames = new() { "BtnTabSteam", "BtnTabInstances", "BtnTabBrowser" },
                    TargetTabIndex = 0,
                    PreferredPlacement = CalloutPlacement.Bottom
                },
                new()
                {
                    Title = "Pomoc i Ustawienia",
                    Description = "Po prawej stronie paska znajdują się sekcje Pomoc (narzędzia naprawcze i logi) oraz Ustawienia (motywy i kopie zapasowe). Zajrzyjmy do nich na chwilę.",
                    Icon = "🛠",
                    TargetControlNames = new() { "BtnTabHelp", "BtnTabSettings" },
                    TargetTabIndex = 0,
                    PreferredPlacement = CalloutPlacement.Bottom
                },
                new()
                {
                    Title = "Diagnostyka i procedury naprawcze",
                    Description = "W zakładce Pomoc rozwiążesz problemy z modami. Zaawansowane czyszczenie chroni suwak bezpieczeństwa, a poniżej działa dziennik zdarzeń na żywo.",
                    Icon = "🛡",
                    TargetControlNames = new() { "BorderSafetySlider", "BoxDiagnosticLogs" },
                    TargetTabIndex = 3,
                    PreferredPlacement = CalloutPlacement.Auto
                },
                new()
                {
                    Title = "Konfiguracja aplikacji",
                    Description = "W zakładce Ustawienia spersonalizujesz motyw kolorystyczny menedżera oraz skonfigurujesz automatyczne kopie zapasowe przed aktualizacjami.",
                    Icon = "⚙",
                    TargetControlNames = new() { "SettingsThemeCard" },
                    TargetTabIndex = 4,
                    PreferredPlacement = CalloutPlacement.Bottom
                },
                new()
                {
                    Title = "Główna zakładka Steam",
                    Description = "Wróciliśmy do zakładki Steam. To tutaj zarządzasz swoją podstawową instalacją gry Among Us ze Steama oraz jej modyfikacjami.",
                    Icon = "🎮",
                    TargetControlNames = new() { "SteamTabHeader" },
                    TargetTabIndex = 0,
                    PreferredPlacement = CalloutPlacement.Bottom
                },
                new()
                {
                    Title = "Lokalizacja gry",
                    Description = "Tutaj program wyświetla wykrytą ścieżkę instalacji Among Us oraz jej aktualny status. Z tej lokalizacji korzysta podczas pobierania i uruchamiania modów.",
                    Icon = "📍",
                    TargetControlNames = new() { "SteamLocationInfo" },
                    TargetTabIndex = 0,
                    PreferredPlacement = CalloutPlacement.Bottom
                },
                new()
                {
                    Title = "Otwieranie folderu gry",
                    Description = "Przycisk 'Otwórz folder' pozwala w każdej chwili szybko przejść bezpośrednio do katalogu instalacyjnego Among Us w Eksploratorze Windows.",
                    Icon = "📂",
                    TargetControlNames = new() { "BtnOpenGameFolder" },
                    TargetTabIndex = 0,
                    PreferredPlacement = CalloutPlacement.Left
                },
                new()
                {
                    Title = "Zarządzanie modami",
                    Description = "Cała ta sekcja odpowiada za zarządzanie pakietem TouMira na głównej instalacji Steam: od sprawdzania statusu po instalację i aktualizacje.",
                    Icon = "⚡",
                    TargetControlNames = new() { "TouMiraDashboardCard" },
                    TargetTabIndex = 0,
                    PreferredPlacement = CalloutPlacement.Top
                },
                new()
                {
                    Title = "Informacje o wersjach",
                    Description = "Po lewej widzisz aktualnie zainstalowaną wersję moda, a po prawej najnowszą dostępną wersję. Gdy pojawi się aktualizacja, program od razu Cię o tym poinformuje.",
                    Icon = "🔄",
                    TargetControlNames = new() { "VersionCardsRow" },
                    TargetTabIndex = 0,
                    PreferredPlacement = CalloutPlacement.Bottom
                },
                new()
                {
                    Title = "Automatyczne pobieranie i instalacja",
                    Description = "Ten przycisk automatycznie pobiera aktualny pakiet TouMira i przeprowadza pełną instalację wraz z wymaganymi plikami.",
                    Icon = "⬇",
                    TargetControlNames = new() { "BtnInstallMainMod" },
                    TargetTabIndex = 0,
                    PreferredPlacement = CalloutPlacement.Top
                },
                new()
                {
                    Title = "Ręczny wybór ZIP – i gotowe!",
                    Description = "Przycisk 'Wybierz ZIP ręcznie' służy do instalacji paczki pobranej wcześniej na dysk – w odróżnieniu od automatycznego pobierania z internetu.\n\nTo już wszystko! Kliknij 'Zakończ ✔', aby zamknąć samouczek.",
                    Icon = "📦",
                    TargetControlNames = new() { "BtnManualZip" },
                    TargetTabIndex = 0,
                    PreferredPlacement = CalloutPlacement.Top
                }
            }
        };

        // ─────────────────────────────────────────────────────────────────
        // 2. instances_v1: Niezależne kapsuły czasu
        // ─────────────────────────────────────────────────────────────────
        var instances = new TutorialDefinition
        {
            Id = "instances_v1",
            Version = "v1",
            Title = "Kapsuły czasu (Instancje)",
            Description = "Dowiedz się, jak tworzyć i zarządzać autonomicznymi kopiami gry.",
            Steps = new List<TutorialStepDefinition>
            {
                new()
                {
                    Title = "Czym są Kapsuły Czasu?",
                    Description = "Kapsuły to całkowicie niezależne kopie gry Among Us. Pozwalają zachować działającą konfigurację modów, która nigdy nie popsuje się po aktualizacji Among Us na Steamie!",
                    Icon = "📦",
                    TargetControlNames = new() { "InstancesHeaderCard" },
                    TargetTabIndex = 1,
                    PreferredPlacement = CalloutPlacement.Bottom
                },
                new()
                {
                    Title = "Tworzenie nowej kapsuły",
                    Description = "Kliknij ten przycisk, aby sklonować czyste pliki gry do nowego, wskazanego przez Ciebie folderu. Możesz mieć tyle kapsuł, ile potrzebujesz – każdą z inną paczką modów.",
                    Icon = "➕",
                    TargetControlNames = new() { "BtnCreateInstance" },
                    TargetTabIndex = 1,
                    PreferredPlacement = CalloutPlacement.Bottom
                },
                new()
                {
                    Title = "Lista Twoich instancji",
                    Description = "W tym obszarze pojawią się wszystkie utworzone przez Ciebie kapsuły wraz z datą powstania, wersją gry oraz zainstalowaną modyfikacją.",
                    Icon = "📑",
                    TargetControlNames = new() { "InstancesListArea" },
                    TargetTabIndex = 1,
                    PreferredPlacement = CalloutPlacement.Top
                },
                new()
                {
                    Title = "Niezależne sterowanie kapsułą",
                    Description = "Każda kapsuła posiada własny zestaw przycisków: '🚀 Uruchom' (startuje grę z tego folderu), '⚡ Aktualizuj mod' oraz '📦 ZIP...' (instaluje paczkę bezpośrednio do tej kapsuły).",
                    Icon = "🎮",
                    TargetControlNames = new() { "InstancesListArea" },
                    TargetTabIndex = 1,
                    PreferredPlacement = CalloutPlacement.Bottom
                },
                new()
                {
                    Title = "Bezpieczne usuwanie kapsuły",
                    Description = "Przycisk kosza bezpiecznie usuwa kapsułę z dysku. Menedżer sprawdza znacznik instance.json i gwarantuje, że nigdy nie usuniesz przypadkowego folderu ani plików Steam.",
                    Icon = "🗑",
                    TargetControlNames = new() { "InstancesListArea" },
                    TargetTabIndex = 1,
                    PreferredPlacement = CalloutPlacement.Top
                }
            }
        };

        // ─────────────────────────────────────────────────────────────────
        // 3. mod_browser_v1: Przeglądarka modyfikacji
        // ─────────────────────────────────────────────────────────────────
        var browser = new TutorialDefinition
        {
            Id = "mod_browser_v1",
            Version = "v1",
            Title = "Przeglądarka Modyfikacji",
            Description = "Poznaj zintegrowany katalog dodatków społeczności i instalację 1-kliknięciem.",
            Steps = new List<TutorialStepDefinition>
            {
                new()
                {
                    Title = "Wybór środowiska docelowego (Cel)",
                    Description = "Przed pobraniem moda wybierz, gdzie ma trafić: do głównej gry na Steamie czy do jednej z Twoich niezależnych kapsuł. Modyfikacje instalują się automatycznie do wybranego celu.",
                    Icon = "🎯",
                    TargetControlNames = new() { "BorderTargetSelector" },
                    TargetTabIndex = 2,
                    PreferredPlacement = CalloutPlacement.Bottom
                },
                new()
                {
                    Title = "Wyszukiwarka i filtry statusu",
                    Description = "Wpisz nazwę moda lub autora, albo skorzystaj z filtrów 'Wszystkie', 'Zainstalowane', 'Dostępne', aby błyskawicznie odnaleźć interesujący Cię dodatek.",
                    Icon = "🔍",
                    TargetControlNames = new() { "BorderModSearchBox", "StackModFilterButtons" },
                    TargetTabIndex = 2,
                    PreferredPlacement = CalloutPlacement.Bottom
                },
                new()
                {
                    Title = "Siatka kart modyfikacji",
                    Description = "Katalog wyświetla kafelki w responsywnych kolumnach. Na każdej karcie widzisz autora, kategorię, krótki opis oraz aktualny status instalacji.",
                    Icon = "🗂",
                    TargetControlNames = new() { "ModGridArea" },
                    TargetTabIndex = 2,
                    PreferredPlacement = CalloutPlacement.Top
                },
                new()
                {
                    Title = "Szczegóły, changelog i wybór wersji",
                    Description = "Kliknięcie w kartę lub przycisk 'ℹ Szczegóły' otwiera pełne okno z historią zmian na GitHubie oraz rozwijaną listą wydań, gdzie możesz wybrać starszą lub najnowszą wersję moda.",
                    Icon = "📋",
                    TargetControlNames = new() { "ModGridArea" },
                    TargetTabIndex = 2,
                    PreferredPlacement = CalloutPlacement.Bottom
                },
                new()
                {
                    Title = "Instalacja jednym kliknięciem",
                    Description = "Przycisk '⬇ Pobierz' automatycznie ściąga pliki moda i umieszcza je w folderze BepInEx/plugins. Po instalacji pojawia się przycisk kosza umożliwiający natychmiastowe odinstalowanie.",
                    Icon = "⬇",
                    TargetControlNames = new() { "ModGridArea" },
                    TargetTabIndex = 2,
                    PreferredPlacement = CalloutPlacement.Top
                },
                new()
                {
                    Title = "Wygodna paginacja katalogu",
                    Description = "Katalog podzielony jest na strony po 6 modów. Korzystaj z przycisków '◀ Poprzednia' i 'Następna ▶', aby płynnie przeglądać całą bibliotekę bez uciążliwego przewijania.",
                    Icon = "📄",
                    TargetControlNames = new() { "BorderPaginationBar" },
                    TargetTabIndex = 2,
                    PreferredPlacement = CalloutPlacement.Top
                }
            }
        };

        _definitions[core.Id] = core;
        _definitions[instances.Id] = instances;
        _definitions[browser.Id] = browser;
    }

    public IReadOnlyList<TutorialDefinition> GetAllTutorials() => _definitions.Values.ToList();

    public TutorialState GetState(string tutorialId)
    {
        if (_configService.State.Tutorials.TryGetValue(tutorialId, out var state))
        {
            return state;
        }

        var newState = new TutorialState
        {
            TutorialId = tutorialId,
            Version = _definitions.TryGetValue(tutorialId, out var def) ? def.Version : "v1",
            Status = TutorialStatus.NotStarted
        };
        _configService.State.Tutorials[tutorialId] = newState;
        return newState;
    }

    public bool ShouldAutoStart(string tutorialId)
    {
        var state = GetState(tutorialId);
        // Automatyczny start tylko jeśli samouczek nigdy nie był rozpoczęty ani pominięty
        return state.Status == TutorialStatus.NotStarted;
    }

    public bool StartTutorial(string tutorialId, bool resumeIfPossible = false)
    {
        if (!_definitions.TryGetValue(tutorialId, out var def) || def.Steps.Count == 0)
            return false;

        var state = GetState(tutorialId);
        int startIndex = 0;

        if (resumeIfPossible && state.Status == TutorialStatus.InProgress && state.LastCompletedStep > 0)
        {
            startIndex = Math.Min(state.LastCompletedStep, def.Steps.Count - 1);
        }

        ActiveTutorial = def;
        CurrentStepIndex = startIndex;

        state.Status = TutorialStatus.InProgress;
        state.LastCompletedStep = CurrentStepIndex;
        _configService.SaveState();

        PublishCurrentStep();
        return true;
    }

    public void NextStep()
    {
        if (ActiveTutorial == null) return;

        if (CurrentStepIndex + 1 < ActiveTutorial.Steps.Count)
        {
            CurrentStepIndex++;
            var state = GetState(ActiveTutorial.Id);
            state.LastCompletedStep = CurrentStepIndex;
            _configService.SaveState();

            PublishCurrentStep();
        }
        else
        {
            // Ostatni krok - zakończenie z sukcesem
            CompleteTutorial();
        }
    }

    public void PreviousStep()
    {
        if (ActiveTutorial == null || CurrentStepIndex <= 0) return;

        CurrentStepIndex--;
        var state = GetState(ActiveTutorial.Id);
        state.LastCompletedStep = CurrentStepIndex;
        _configService.SaveState();

        PublishCurrentStep();
    }

    public void SkipTutorial()
    {
        if (ActiveTutorial == null) return;

        var def = ActiveTutorial;
        var state = GetState(def.Id);
        state.Status = TutorialStatus.Skipped;
        state.SkippedAt = DateTimeOffset.Now;
        _configService.SaveState();

        ActiveTutorial = null;
        CurrentStepIndex = 0;
        TutorialEnded?.Invoke(def, false);
    }

    private void CompleteTutorial()
    {
        if (ActiveTutorial == null) return;

        var def = ActiveTutorial;
        var state = GetState(def.Id);
        state.Status = TutorialStatus.Completed;
        state.CompletedAt = DateTimeOffset.Now;
        _configService.SaveState();

        ActiveTutorial = null;
        CurrentStepIndex = 0;
        TutorialEnded?.Invoke(def, true);
    }

    public void ResetTutorialState(string tutorialId)
    {
        var state = GetState(tutorialId);
        state.Status = TutorialStatus.NotStarted;
        state.LastCompletedStep = 0;
        state.CompletedAt = null;
        state.SkippedAt = null;
        _configService.SaveState();
    }

    private void PublishCurrentStep()
    {
        if (ActiveTutorial == null || CurrentStep == null) return;

        // Jeśli krok wymaga innej zakładki, sygnalizujemy żądanie przełączenia
        if (CurrentStep.TargetTabIndex.HasValue)
        {
            RequestSwitchTab?.Invoke(CurrentStep.TargetTabIndex.Value);
        }

        StepChanged?.Invoke(ActiveTutorial, CurrentStep, CurrentStepIndex + 1, TotalSteps);
    }
}
