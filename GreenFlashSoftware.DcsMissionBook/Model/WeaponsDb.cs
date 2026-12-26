using System.Text.Json;

namespace GreenFlashSoftware.DcsMissionBook.Model;

/// <summary>
/// 2026-12-12: DCS's pylon items -- Weapons.json, written at DCS start by the DT_Weapons hook: CLSID -> name, count,
/// warehouse item. Turns a slot's pylons into "4 x AGM-65E, 2 x AIM-9L, ..." (and a pylon-by-pylon list).
/// </summary>
public sealed class WeaponsDb
{
    public sealed class Item
    {
        public string CLSID { get; set; } = "";
        public string? Name { get; set; }
        public int Count { get; set; } = 1;
        public string? Warehouse { get; set; }
        public string? Weapon { get; set; }
    }

    private sealed class FileShape
    {
        public string DcsVersion { get; set; } = "";
        public string WrittenAt { get; set; } = "";
        public List<Item> Items { get; set; } = new();
    }

    public string DcsVersion { get; private set; } = "";
    public string WrittenAt { get; private set; } = "";
    private readonly Dictionary<string, Item> _byClsid = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Where the hook writes it: Saved Games\DCS\GreenFlashSoftware\Data\ (installed), else
    /// Saved Games\DCS\DynamicTheatre\ (development) -- the same rule as DT_Weapons.lua.</summary>
    public static string DefaultPath()
    {
        var dcs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Saved Games", "DCS");
        var installed = Path.Combine(dcs, "GreenFlashSoftware", "Data", "Weapons.json");
        return File.Exists(installed) ? installed : Path.Combine(dcs, "DynamicTheatre", "Weapons.json");
    }

    /// <summary>null when the file is missing or unreadable (the book then shows slot names only).</summary>
    public static WeaponsDb? TryLoad(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            var f = JsonSerializer.Deserialize<FileShape>(File.ReadAllText(path),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (f == null) return null;
            var db = new WeaponsDb { DcsVersion = f.DcsVersion, WrittenAt = f.WrittenAt };
            foreach (var i in f.Items) if (!string.IsNullOrEmpty(i.CLSID)) db._byClsid[i.CLSID] = i;
            return db;
        }
        catch { return null; }
    }

    /// <summary>The weapon a pylon item carries ("AGM-65E"), else DCS's name for the item (pods, tanks), else its code.</summary>
    private string Label(string clsid) =>
        _byClsid.TryGetValue(clsid, out var i) ? (i.Weapon ?? i.Name ?? clsid) : clsid;

    /// <summary>2026-12-24 (George): a LASER-GUIDED weapon by DCS's names -- Paveway / LJDAM bombs, Maverick E / L, laser
    /// rockets and missiles; not the pods (designator, spot tracker, recon).</summary>
    private static readonly System.Text.RegularExpressions.Regex LaserWeapon = new(
        @"GBU-(10|12|16|24|27|28|54)(?!\d)|AGM-65[EL]|Laser[ -]guided|Laser ASM|Semi-Act Laser|LGB|APKWS",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>2026-12-24: does this loadout carry a laser-guided weapon (the page's laser code box is off without one)?</summary>
    public bool HasLaserWeapon(LoadoutEntry l) => l.Pylons.Any(p =>
        _byClsid.TryGetValue(p.CLSID, out var i) && LaserWeapon.IsMatch((i.Name ?? "") + " | " + (i.Weapon ?? "")));

    /// <summary>2026-12-25 (George): the laser codes a WEAPON accepts = its 2nd digits (the 1st is 1, the 3rd / 4th are 1-8), by
    /// DCS's names. The Lua has the same table (MissionLib.LaserDigits): keep the two the same. Another weapon: a line here.
    /// Paveway II: DCS's own limits of the "laser_code" setting (2.9.34). Maverick E: UNPROVEN, and it has no such setting.</summary>
    private static readonly (System.Text.RegularExpressions.Regex Name, string Digits)[] LaserCodes =
    {
        (new(@"GBU-(10|12|16)(?!\d)"), "567"), // Paveway II: 1511-1788
        (new(@"AGM-65E"), "567"),
    };
    public const string DefaultLaserDigits = "567"; // a laser weapon not in the table, or nothing in common

    /// <summary>2026-12-25: the 2nd digits EVERY laser weapon of this loadout accepts ("567").</summary>
    public string LaserDigits(LoadoutEntry l)
    {
        string? all = null;
        foreach (var p in l.Pylons)
        {
            if (!_byClsid.TryGetValue(p.CLSID, out var i)) continue;
            string name = (i.Name ?? "") + " | " + (i.Weapon ?? "");
            if (!LaserWeapon.IsMatch(name)) continue;
            string digits = LaserCodes.FirstOrDefault(c => c.Name.IsMatch(name)).Digits ?? DefaultLaserDigits;
            all = all == null ? digits : string.Concat(all.Where(digits.Contains));
        }
        return string.IsNullOrEmpty(all) ? DefaultLaserDigits : all;
    }

    /// <summary>2026-12-25 (George): a HARPOON by DCS's names (AGM-84A / D) -- not the SLAMs ("AGM-84E Harpoon/SLAM").</summary>
    private static readonly System.Text.RegularExpressions.Regex HarpoonWeapon = new(
        @"AGM-84[AD](?!\w)|agm84d", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>2026-12-25: does this loadout carry Harpoons (the page's "Two Harpoons per order" box is off without them)?</summary>
    public bool HasHarpoon(LoadoutEntry l) => l.Pylons.Any(p =>
        _byClsid.TryGetValue(p.CLSID, out var i) && HarpoonWeapon.IsMatch((i.Name ?? "") + " | " + (i.Weapon ?? "")));

    /// <summary>"4 x AGM-65E, 2 x AIM-9L, AN/ASQ-228 ..." -- the same weapon on several pylons is added up (pylon order).</summary>
    public string Summary(LoadoutEntry l) => string.Join(", ", SummaryLines(l));

    /// <summary>2026-12-12: the same, one entry per weapon ("4 x AGM-65E") -- the book shows one per line.</summary>
    public IEnumerable<string> SummaryLines(LoadoutEntry l)
    {
        var totals = new List<(string Label, int Count)>();
        foreach (var p in l.Pylons)
        {
            var label = Label(p.CLSID);
            int n = _byClsid.TryGetValue(p.CLSID, out var i) ? Math.Max(1, i.Count) : 1;
            int at = totals.FindIndex(t => t.Label == label);
            if (at < 0) totals.Add((label, n)); else totals[at] = (label, totals[at].Count + n);
        }
        return totals.Select(t => t.Count > 1 ? $"{t.Count} x {t.Label}" : t.Label);
    }

    /// <summary>"Pylon 2: LAU-115 with 2 x LAU-127 - 2 x AIM-9X ..." -- DCS's full name per pylon (the tooltip).</summary>
    public IEnumerable<string> PylonLines(LoadoutEntry l) =>
        l.Pylons.Select(p => $"Pylon {p.Pylon}: " + (_byClsid.TryGetValue(p.CLSID, out var i) ? i.Name ?? p.CLSID : p.CLSID));
}
