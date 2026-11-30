using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AmongUsModManager.Models;
using AmongUsModManager.Services.Interfaces;

namespace AmongUsModManager.ViewModels;

public class TargetEnvironmentItem
{
    public string Name { get; set; } = "";
    public string Path { get; set; } = "";
    public bool IsInstance { get; set; }
}

public partial class ModBrowserViewModel : ObservableObject
{
    private readonly IModCatalogService _catalogService;
    private readonly IInstanceManagerService _instanceManager;
    private readonly IModInstallerService _modInstaller;
    private readonly IProcessChecker _processChecker;
    private readonly IGitHubReleaseService _gitHubService;
    private readonly IDialogService _dialogService;
    private readonly IConfigService _configService;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsTileView))]
    [NotifyPropertyChangedFor(nameof(IsListView))]
    private string _viewMode = "Tile";

    public bool IsTileView => !string.Equals(ViewMode, "List", StringComparison.OrdinalIgnoreCase);
    public bool IsListView => string.Equals(ViewMode, "List", StringComparison.OrdinalIgnoreCase);

    [RelayCommand]
    private void SetViewMode(string mode)
    {
        if (string.IsNullOrWhiteSpace(mode)) return;
        ViewMode = mode;
        _configService.Config.ModBrowserViewMode = mode;
        _configService.SaveConfig();
    }

    [ObservableProperty]
    private ObservableCollection<TargetEnvironmentItem> _availableTargets = new();

    [ObservableProperty]
    private TargetEnvironmentItem? _selectedTarget;

    [ObservableProperty]
    private ObservableCollection<ModCatalogItem> _allMods = new();

    [ObservableProperty]
    private ObservableCollection<ModCatalogItem> _filteredMods = new();

    [ObservableProperty]
    private ModCatalogItem? _selectedMod;

    [ObservableProperty]
    private ObservableCollection<GitHubReleaseInfo> _availableReleases = new();

    [ObservableProperty]
    private GitHubReleaseInfo? _selectedRelease;

    [ObservableProperty]
    private bool _isLoadingReleases;

    [ObservableProperty]
    private string _searchQuery = "";

    [ObservableProperty]
    private string _filterStatus = "All"; // All, Installed, NotInstalled

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    public bool IsNotBusy => !IsBusy;

    [ObservableProperty]
    private string _statusMessage = "Wybierz mod z listy, aby zobaczyć szczegóły.";

    [ObservableProperty]
    private double _progressPercentage;

    [ObservableProperty]
    private bool _isSideTrayOpen = true;

    [ObservableProperty]
    private bool _isDetailsOpen;

    // ── Paginacja ──────────────────────────────────────────────────────
    public ObservableCollection<ModCatalogItem> PagedMods { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageDisplayString))]
    [NotifyPropertyChangedFor(nameof(CanGoPrevious))]
    [NotifyPropertyChangedFor(nameof(CanGoNext))]
    private int _currentPage = 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageDisplayString))]
    [NotifyPropertyChangedFor(nameof(CanGoPrevious))]
    [NotifyPropertyChangedFor(nameof(CanGoNext))]
    private int _totalPages = 1;

    private const int PageSize = 6;

    public bool CanGoPrevious => CurrentPage > 1;
    public bool CanGoNext => CurrentPage < TotalPages;
    public string PageDisplayString => $"Strona {CurrentPage} z {TotalPages}";

    [RelayCommand]
    private async Task SelectModAsync(ModCatalogItem? mod)
    {
        if (mod != null)
        {
            SelectedMod = mod;
            IsDetailsOpen = true;
            await LoadReleasesForSelectedModAsync();
        }
    }

    private async Task LoadReleasesForSelectedModAsync()
    {
        if (SelectedMod == null) return;
        AvailableReleases.Clear();
        SelectedRelease = null;
        IsLoadingReleases = true;

        try
        {
            var releases = await _gitHubService.GetReleasesListForRepoAsync(
                SelectedMod.RepoOwner, 
                SelectedMod.RepoName, 
                SelectedMod.AssetFileNameFilter);

            foreach (var rel in releases)
            {
                AvailableReleases.Add(rel);
            }

            SelectedRelease = AvailableReleases.FirstOrDefault() ?? SelectedMod.LatestRelease;
        }
        catch
        {
            if (SelectedMod.LatestRelease != null)
            {
                AvailableReleases.Add(SelectedMod.LatestRelease);
                SelectedRelease = SelectedMod.LatestRelease;
            }
        }
        finally
        {
            IsLoadingReleases = false;
        }
    }

    [RelayCommand]
    private void CloseDetails()
    {
        IsDetailsOpen = false;
    }

    public ModBrowserViewModel(
        IModCatalogService catalogService,
        IInstanceManagerService instanceManager,
        IModInstallerService modInstaller,
        IProcessChecker processChecker,
        IGitHubReleaseService gitHubService,
        IDialogService dialogService,
        IConfigService configService)
    {
        _catalogService = catalogService;
        _instanceManager = instanceManager;
        _modInstaller = modInstaller;
        _processChecker = processChecker;
        _gitHubService = gitHubService;
        _dialogService = dialogService;
        _configService = configService;

        ViewMode = string.IsNullOrWhiteSpace(_configService.Config.ModBrowserViewMode) ? "Tile" : _configService.Config.ModBrowserViewMode;
        LoadInitialData();
    }

    private async void LoadInitialData()
    {
        try
        {
            // 1. Załaduj listę środowisk (Steam + Kapsuły)
            var steamPath = _modInstaller.ResolveGamePath() ?? "";
            AvailableTargets.Clear();
            AvailableTargets.Add(new TargetEnvironmentItem
            {
                Name = "🎮 Główna gra (Steam)",
                Path = steamPath,
                IsInstance = false
            });

            var instances = await _instanceManager.GetAllInstancesAsync();
            foreach (var inst in instances)
            {
                AvailableTargets.Add(new TargetEnvironmentItem
                {
                    Name = $"📦 Instancja: {inst.Name}",
                    Path = inst.Path,
                    IsInstance = true
                });
            }

            SelectedTarget = AvailableTargets.FirstOrDefault();

            // 2. Załaduj katalog modów
            var items = _catalogService.GetCatalogItems();
            AllMods = new ObservableCollection<ModCatalogItem>(items);
            SelectedMod = AllMods.FirstOrDefault();
            ApplyFilters();

            await RefreshModsStatusAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Błąd inicjalizacji przeglądarki: {ex.Message}";
        }
    }

    partial void OnSelectedTargetChanged(TargetEnvironmentItem? value)
    {
        if (value != null)
        {
            _ = RefreshModsStatusAsync();
        }
    }

    partial void OnSearchQueryChanged(string value)
    {
        ApplyFilters();
    }

    [RelayCommand]
    private void ToggleSideTray()
    {
        IsSideTrayOpen = !IsSideTrayOpen;
    }

    [RelayCommand]
    private void SetFilter(string filter)
    {
        FilterStatus = filter;
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        var query = SearchQuery?.Trim().ToLowerInvariant() ?? "";
        var list = AllMods.AsEnumerable();

        if (!string.IsNullOrEmpty(query))
        {
            list = list.Where(m => m.Name.ToLowerInvariant().Contains(query) ||
                                  m.Author.ToLowerInvariant().Contains(query) ||
                                  m.Description.ToLowerInvariant().Contains(query));
        }

        if (FilterStatus == "Installed")
        {
            list = list.Where(m =>
                m.Status == ModInstallationStatus.Installed ||
                m.Status == ModInstallationStatus.InstalledUnknownVersion ||
                m.Status == ModInstallationStatus.PartiallyDetected ||
                m.Status == ModInstallationStatus.UpdateAvailable);
        }
        else if (FilterStatus == "NotInstalled")
        {
            list = list.Where(m => m.Status == ModInstallationStatus.NotInstalled || m.Status == ModInstallationStatus.MissingCoreDependency);
        }

        FilteredMods = new ObservableCollection<ModCatalogItem>(list);
        CurrentPage = 1;
        UpdatePagedMods();
    }

    private void UpdatePagedMods()
    {
        TotalPages = Math.Max(1, (int)Math.Ceiling((double)FilteredMods.Count / PageSize));
        if (CurrentPage > TotalPages) CurrentPage = TotalPages;
        if (CurrentPage < 1) CurrentPage = 1;

        PagedMods.Clear();
        foreach (var m in FilteredMods.Skip((CurrentPage - 1) * PageSize).Take(PageSize))
        {
            PagedMods.Add(m);
        }

        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
        OnPropertyChanged(nameof(PageDisplayString));
    }

    [RelayCommand]
    private void NextPage()
    {
        if (CanGoNext)
        {
            CurrentPage++;
            UpdatePagedMods();
        }
    }

    [RelayCommand]
    private void PreviousPage()
    {
        if (CanGoPrevious)
        {
            CurrentPage--;
            UpdatePagedMods();
        }
    }

    [RelayCommand]
    public async Task RefreshModsStatusAsync()
    {
        if (SelectedTarget == null || string.IsNullOrWhiteSpace(SelectedTarget.Path)) return;

        IsBusy = true;
        StatusMessage = "Odświeżanie stanu modyfikacji...";
        try
        {
            await _catalogService.RefreshStatusesAsync(SelectedTarget.Path, AllMods.ToList());
            ApplyFilters();
            StatusMessage = "Gotowy do działania.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task InstallModAsync(ModCatalogItem? mod)
    {
        var target = mod ?? SelectedMod;
        if (target == null || SelectedTarget == null || IsBusy) return;

        if (_processChecker.IsGameRunning())
        {
            await _dialogService.ShowAsync("Gra Among Us jest uruchomiona! Zamknij grę przed instalacją modyfikacji.", "Gra aktywna", AppDialogButtons.OK, AppDialogType.Warning);
            return;
        }

        // Sprawdzenie przed instalacją czy mod jest już obecny na dysku
        if (target.Status is ModInstallationStatus.Installed or ModInstallationStatus.InstalledUnknownVersion or ModInstallationStatus.PartiallyDetected)
        {
            string statusText = target.Status switch
            {
                ModInstallationStatus.InstalledUnknownVersion => "wykryto pliki (wersja nieznana)",
                ModInstallationStatus.PartiallyDetected => "wykryto częściowo",
                _ => $"zainstalowana wersja: {target.InstalledVersion ?? "nieznana"}"
            };

            var overwriteConfirm = await _dialogService.ShowAsync(
                $"Modyfikacja '{target.Name}' jest już obecna w środowisku '{SelectedTarget.Name}' ({statusText}).\n\n" +
                $"Czy na pewno chcesz kontynuować i nadpisać istniejące pliki?",
                "Mod jest już zainstalowany",
                AppDialogButtons.YesNo,
                AppDialogType.Warning);

            if (overwriteConfirm != AppDialogResult.Yes)
                return;
        }

        var chosenRelease = (target == SelectedMod) ? SelectedRelease : null;
        var versionLabel = chosenRelease != null ? chosenRelease.VersionString : target.LatestRemoteVersion;

        IsBusy = true;
        StatusMessage = $"Pobieranie i instalacja {target.Name} ({versionLabel})...";
        ProgressPercentage = 0;

        try
        {
            var prog = new Progress<OperationProgress>(p =>
            {
                ProgressPercentage = p.Percentage;
                StatusMessage = p.Status;
            });

            await _catalogService.InstallModAsync(SelectedTarget.Path, target, prog, null, default, chosenRelease);
            await RefreshModsStatusAsync();

            await _dialogService.ShowAsync($"Pomyślnie zainstalowano {target.Name} ({versionLabel}) w {SelectedTarget.Name}!", "Instalacja zakończona", AppDialogButtons.OK, AppDialogType.Information);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowAsync($"Błąd instalacji:\n\n{ex.Message}", "Błąd", AppDialogButtons.OK, AppDialogType.Error);
        }
        finally
        {
            IsBusy = false;
            StatusMessage = "Gotowy.";
        }
    }

    [RelayCommand]
    private async Task UninstallModAsync(ModCatalogItem? mod)
    {
        var target = mod ?? SelectedMod;
        if (target == null || SelectedTarget == null || IsBusy) return;

        if (_processChecker.IsGameRunning())
        {
            await _dialogService.ShowAsync("Gra Among Us jest uruchomiona! Zamknij grę przed odinstalowaniem modyfikacji.", "Gra aktywna", AppDialogButtons.OK, AppDialogType.Warning);
            return;
        }

        if (target.IsCore)
        {
            await _dialogService.ShowAsync("Pakiet bazowy TouMira nie może zostać usunięty z tego poziomu. Użyj opcji resetu w oknie Pomoc głównej aplikacji.", "Chroniony pakiet", AppDialogButtons.OK, AppDialogType.Information);
            return;
        }

        var confirm = await _dialogService.ShowAsync($"Czy na pewno chcesz odinstalować {target.Name} z wybranego środowiska ({SelectedTarget.Name})?", "Potwierdzenie", AppDialogButtons.YesNo, AppDialogType.Question);
        if (confirm != AppDialogResult.Yes) return;

        IsBusy = true;
        StatusMessage = $"Usuwanie {target.Name}...";

        try
        {
            await _catalogService.UninstallModAsync(SelectedTarget.Path, target);
            await RefreshModsStatusAsync();
            await _dialogService.ShowAsync($"Odinstalowano modyfikację {target.Name}.", "Sukces", AppDialogButtons.OK, AppDialogType.Information);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowAsync($"Błąd podczas odinstalowywania:\n\n{ex.Message}", "Błąd", AppDialogButtons.OK, AppDialogType.Error);
        }
        finally
        {
            IsBusy = false;
            StatusMessage = "Gotowy.";
        }
    }

    [RelayCommand]
    private void OpenGameFolder()
    {
        if (SelectedTarget != null && Directory.Exists(SelectedTarget.Path))
        {
            Process.Start(new ProcessStartInfo { FileName = SelectedTarget.Path, UseShellExecute = true });
        }
    }

    [RelayCommand]
    private void OpenProjectPage()
    {
        if (SelectedMod != null && !string.IsNullOrEmpty(SelectedMod.ProjectUrl))
        {
            Process.Start(new ProcessStartInfo { FileName = SelectedMod.ProjectUrl, UseShellExecute = true });
        }
    }
}
