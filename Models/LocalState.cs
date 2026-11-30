namespace AmongUsModManager.Models;

public class LocalState
{
    /// <summary>
    /// Currently installed and verified mod information.
    /// NULL if no mod has been installed yet by the manager.
    /// </summary>
    public InstalledModInfo? InstalledMod { get; set; }

    /// <summary>
    /// Existing backup archives.
    /// </summary>
    public List<BackupEntry> Backups { get; set; } = new();

    /// <summary>
    /// Niezależne stany i postępy poszczególnych samouczków (np. "core_v1", "instances_v1", "mod_browser_v1").
    /// </summary>
    public Dictionary<string, TutorialState> Tutorials { get; set; } = new();
}
