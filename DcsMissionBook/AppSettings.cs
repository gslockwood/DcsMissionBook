using System.Text.Json;

namespace DcsMissionBook;

/// <summary>DcsMissionBook.json next to the exe: where the Lua writes its files and where the documents go.</summary>
public sealed class AppSettings
{
    /// <summary>Data\MissionCatalog.json written by the DynamicTheatre Lua (static mission data).</summary>
    public string CatalogPath { get; set; } = @"D:\DCS Mission Development\DCS-Lua-Development\Data\MissionCatalog.json";
    /// <summary>Where the HTML and the Images cache go (OpenKneeboard can show files from here).</summary>
    public string OutputDir { get; set; } = @"D:\DCS Mission Development\DCS-Lua-Development\Docs\Book";
    /// <summary>The player's side ("blue" | "red"): the Battlefield's "hostile" is the other one.</summary>
    public string PlayerSide { get; set; } = "blue";
    /// <summary>2026-12-08: the OpenKneeboard folder for the "DT:" tabs (the Lua's Mission.txt is there too).</summary>
    /// <summary>2026-12-08: when DCS starts a different mission, show its Intel Update (browsing others stays free).</summary>
    public bool FollowDcs { get; set; } = true;
    public string KneeboardDir { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Saved Games", "DCS", "Kneeboard-DT");

    public static string FilePath => Path.Combine(AppContext.BaseDirectory, "DcsMissionBook.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
        }
        catch { /* a broken file: defaults, and it is rewritten on Save */ }
        return new AppSettings();
    }

    public void Save() =>
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
}
