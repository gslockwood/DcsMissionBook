using System.Text.Json;
using GreenFlashSoftware.DcsMissionBook;

namespace DcsMissionBook;

/// <summary>The app's settings (%LOCALAPPDATA%, 2026-12-12): where the Lua writes its files and where the documents go.</summary>
public sealed class AppSettings
{
    /// <summary>Data\MissionCatalog.json written by the DynamicTheatre Lua (static mission data). 2026-12-12: in memory the
    /// full path; the settings file stores it RELATIVE to the root (GslRoot) when it is under it.</summary>
    public string CatalogPath { get; set; } = "";
    /// <summary>Where the books go: each map's book (HTML, Images cache) in its own subfolder, OutputDir\&lt;Map&gt;
    /// (2026-12-11). OpenKneeboard can show files from here.</summary>
    public string OutputDir { get; set; } = ""; // 2026-12-12: relative to the root in the file (see CatalogPath)
    /// <summary>The player's side ("blue" | "red"): the Battlefield's "hostile" is the other one.</summary>
    public string PlayerSide { get; set; } = "blue";
    /// <summary>2026-12-11: the map whose book is shown (its catalog: Data\Catalogs\&lt;Map&gt;.json); "" = the live one.</summary>
    public string Map { get; set; } = "";
    /// <summary>2026-12-19: per map, the mission last picked in the Mission list.</summary>
    public Dictionary<string, string> MissionByMap { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>2026-12-12: a mission with at most this many sites gets a satellite picture per site; more: one map with
    /// every site marked (the Intel Update shows the one picked, with its picture).</summary>
    public int MaxSiteMaps { get; set; } = 10;
    /// <summary>2026-12-12: Weapons.json (the DT_Weapons hook); "" = where the hook writes it (WeaponsDb.DefaultPath).</summary>
    public string WeaponsPath { get; set; } = "";
    /// <summary>2026-12-08: the OpenKneeboard folder for the "DT:" tabs (the Lua's Mission.txt is there too).</summary>
    /// <summary>2026-12-08: when DCS starts a different mission, show its Intel Update (browsing others stays free).</summary>
    public bool FollowDcs { get; set; } = true;
    public string KneeboardDir { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Saved Games", "DCS", "Kneeboard-DT");

    /// <summary>2026-12-12: %LOCALAPPDATA%\GreenFlashSoftware\DcsMissionBook\settings.json (was DcsMissionBook.json beside the
    /// exe -- read once from there when the new file does not exist yet).</summary>
    public static string FilePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GreenFlashSoftware", "DcsMissionBook", "settings.json");
    private static string OldFilePath => Path.Combine(AppContext.BaseDirectory, "DcsMissionBook.json");

    /// <summary>The old hard-coded defaults: a settings file holding one of these means "the default" (root-relative).</summary>
    private const string OldCatalog = @"D:\DCS Mission Development\DCS-Lua-Development\Data\MissionCatalog.json";
    private const string OldOutput = @"D:\DCS Mission Development\DCS-Lua-Development\Docs\Book";

    public static AppSettings Load()
    {
        AppSettings s = new();
        try
        {
            string file = File.Exists(FilePath) ? FilePath : OldFilePath;
            if (File.Exists(file))
                s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(file)) ?? new AppSettings();
        }
        catch { /* a broken file: defaults, and it is rewritten on Save */ }
        // 2026-12-12: root-relative (GslRoot) -- "" or the old D:\ default = the default under the root
        if (string.Equals(s.CatalogPath, OldCatalog, StringComparison.OrdinalIgnoreCase)) s.CatalogPath = "";
        if (string.Equals(s.OutputDir, OldOutput, StringComparison.OrdinalIgnoreCase)) s.OutputDir = "";
        s.CatalogPath = GslRoot.Resolve(s.CatalogPath, Path.Combine("Data", "MissionCatalog.json"));
        s.OutputDir = GslRoot.Resolve(s.OutputDir, Path.Combine("Docs", "Book"));
        return s;
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        var copy = (AppSettings)MemberwiseClone(); // the file stores paths under the root RELATIVE to it
        copy.CatalogPath = GslRoot.Relative(CatalogPath);
        copy.OutputDir = GslRoot.Relative(OutputDir);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(copy, new JsonSerializerOptions { WriteIndented = true }));
    }
}
