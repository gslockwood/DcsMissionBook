using System.Text.Json;
using MoonSharp.Interpreter;
using System.Text.Json.Serialization;

namespace GreenFlashSoftware.DcsMissionBook.Model;

/// <summary>
/// The STATIC mission catalog the DynamicTheatre Lua writes at mission start (Data\MissionCatalog.json):
/// every player mission, its slots, briefing and ALL its candidate sites. No campaign state (that is IntelState).
/// </summary>
public sealed class MissionCatalog
{
    public string Map { get; set; } = "";
    public string Campaign { get; set; } = "";
    public string Exported { get; set; } = "";
    /// <summary>2026-12-11: "Campaign" | "Missions" | "Practice".</summary>
    public string Mode { get; set; } = "";
    /// <summary>2026-12-11: the play mode's save, relative to the Data folder ("" = none: Practice / older catalog).</summary>
    public string SaveFile { get; set; } = "";
    public List<MissionEntry> Missions { get; set; } = new();
    /// <summary>2026-12-12: slot -> what it carries (its loadout client template, pylon by pylon). Older catalogs: empty.</summary>
    public Dictionary<string, LoadoutEntry> Loadouts { get; set; } = new();
    /// <summary>2026-12-13 (George): the campaign plan (Conquest.Plan): stages in order, their steps in order. Older
    /// catalogs / no campaign: empty.</summary>
    public List<CampaignStage> Stages { get; set; } = new();
    /// <summary>2026-12-17 (George): every airfield with fighter parking and its side when the catalog was written -- the
    /// land-base pick (DCS Settings). Older catalogs: empty.</summary>
    public List<AirbaseEntry> Airbases { get; set; } = new();
    /// <summary>2026-12-13: the Campaign book -- where its progress comes from ("Campaign play, saved ..." / "not played yet").</summary>
    [JsonIgnore] public string ProgressFrom { get; set; } = "";

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    public static MissionCatalog Load(string path)
    {
        var json = File.ReadAllText(path);
        var cat = JsonSerializer.Deserialize<MissionCatalog>(json, Options)
                  ?? throw new InvalidDataException($"'{path}' is not a mission catalog");
        // 2026-12-12: each mission's slots joined to their loadouts (null = no loadout for that slot)
        foreach (var m in cat.Missions)
            m.SlotLoadouts = m.Slots.Select(s => cat.Loadouts.TryGetValue(s, out var l) ? l : null).ToList();
        return cat;
    }
}

/// <summary>2026-12-13: one campaign stage -- its missions step by step (a step of 2+: flown in any order).</summary>
public sealed class CampaignStage
{
    public int Number { get; set; }
    public string Name { get; set; } = "";
    /// <summary>"Capture" (take the airbase) | "Missions" (win them all).</summary>
    public string Victory { get; set; } = "";
    /// <summary>The side that captures it ("blue" / "red").</summary>
    public string Captor { get; set; } = "blue";
    public List<List<string>> Steps { get; set; } = new();
    /// <summary>"Done" | "Current" | "Ahead" (from the campaign's save).</summary>
    public string State { get; set; } = "";
    /// <summary>The first mission of the stage not won yet (none: done).</summary>
    public string? Next { get; set; }
}

/// <summary>
/// 2026-12-13 (George): a map's CAMPAIGNS read straight from the Lua -- no DCS needed. Theatre.lua (Commands\) and each
/// Campaigns\&lt;name&gt;\Campaign.lua only return a table; a campaign's keys replace Theatre.lua's (Organizer._ApplyCampaign).
/// Mission names: the Lua's rule (MissionLib.StepName): Name, else "&lt;Mission&gt; &lt;Acronym or stage Name&gt;" -- KEEP THE TWO
/// THE SAME. Progress: the campaign's save (Data\Saves\&lt;map&gt;\&lt;campaign&gt;\Campaign.json, else Missions.json).
/// </summary>
public static class CampaignPlan
{
    public sealed record Result(List<CampaignStage> Stages, CampaignSave Save, string SaveSource);

    private static string Safe(string name) => string.Concat(name.Select(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_' ? ch : '_'));
    private static string MapDir(string root, string map) => Path.Combine(root, "DynamicTheatre", map);

    /// <summary>The map's campaigns: Theatre.lua's own (Persistence.Campaign), then every Campaigns\* folder.</summary>
    public static List<string> List(string root, string map)
    {
        var names = new List<string>();
        var theatre = Run(Path.Combine(MapDir(root, map), "Commands", "Theatre.lua"));
        string? own = theatre?.Get("Persistence").Table?.Get("Campaign").CastToString();
        if (!string.IsNullOrEmpty(own)) names.Add(own);
        string dir = Path.Combine(MapDir(root, map), "Campaigns");
        if (Directory.Exists(dir))
            foreach (var d in Directory.GetDirectories(dir).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                if (File.Exists(Path.Combine(d, "Campaign.lua")) && !names.Any(n => Safe(n) == Path.GetFileName(d))) names.Add(Path.GetFileName(d));
        return names;
    }

    /// <summary>2026-12-19 (George): a campaign's settings file, DynamicTheatre\&lt;Map&gt;\Campaigns\&lt;name&gt;\Campaign.lua (may not
    /// exist yet: the campaign is Theatre.lua as it is).</summary>
    public static string CampaignLua(string root, string map, string name) =>
        Path.Combine(MapDir(root, map), "Campaigns", Safe(name), "Campaign.lua");

    /// <summary>2026-12-19 (George, moved from the launcher's Theatres.NewCampaign): a NEW campaign of a map -- its Campaign.lua
    /// a copy of copyFrom's (its stages, base owners ...; none / no file: a starter file) and an empty save folder
    /// Data\Saves\&lt;Map&gt;\&lt;name&gt; (its first session = day one). Returns its Campaign.lua.</summary>
    public static string NewCampaign(string root, string map, string name, string? copyFrom)
    {
        string lua = CampaignLua(root, map, name);
        string save = Path.Combine(root, "Data", "Saves", map, Safe(name));
        if (Directory.Exists(save) || File.Exists(lua)) throw new IOException($"A campaign '{name}' already exists for {map}.");
        Directory.CreateDirectory(Path.GetDirectoryName(lua)!);
        string? from = copyFrom is null ? null : CampaignLua(root, map, copyFrom);
        if (from != null && File.Exists(from))
        {
            // the header names its folder: point it at the new one
            File.WriteAllText(lua, File.ReadAllText(from).Replace(@"\Campaigns\" + Safe(copyFrom!) + @"\", @"\Campaigns\" + Safe(name) + @"\"));
        }
        else WriteStarter(root, map, name);
        Directory.CreateDirectory(save);
        return lua;
    }

    /// <summary>A starter Campaign.lua (nothing different from Theatre.lua yet -- every key commented out).</summary>
    public static void WriteStarter(string root, string map, string name)
    {
        string lua = CampaignLua(root, map, name);
        Directory.CreateDirectory(Path.GetDirectoryName(lua)!);
        File.WriteAllText(lua, string.Join("\r\n", new[]
        {
            "-------------------------------------------------------------------------------------------------",
            $"-- Campaign.lua  (DynamicTheatre\\{map}\\Campaigns\\{Safe(name)}\\)",
            $"-- {DateTime.Now:yyyy-MM-dd}: the campaign '{name}' -- what it does differently from Commands\\Theatre.lua.",
            "-- Any key here REPLACES Theatre.lua's (Persistence: merged key by key); keys not given come from Theatre.lua.",
            "-- Copy a block from Theatre.lua (e.g. Airbases) or from another campaign's Campaign.lua (e.g. Conquest -- the", // 2026-12-20: Conquest is no longer in Theatre.lua
            "-- campaigns are in Campaigns\\<name>\\Campaign.lua) and change it. Only returns a table.",
            "-------------------------------------------------------------------------------------------------",
            "",
            "return {",
            "\tKind = \"Campaign\",",
            "",
            "\t-- Airbases = { Blue = { ... }, Red = { ... } },        -- who owns each base at the start",
            "\t-- Conquest = { Enabled = true, Stages = { ... } },     -- the campaign path (Campaign mode)",
            "\t-- Persistence = { RunwayRepairDays = { 5, 25 } },     -- only the settings that differ",
            "}",
            "",
        }));
    }

    /// <summary>The campaign's stages in order (its own Conquest, else Theatre.lua's) with their state from its save.</summary>
    public static Result Load(string root, string dataDir, string map, string campaign)
    {
        var theatre = Run(Path.Combine(MapDir(root, map), "Commands", "Theatre.lua"));
        var own = Run(Path.Combine(MapDir(root, map), "Campaigns", Safe(campaign), "Campaign.lua"));
        var conquest = own?.Get("Conquest").Table ?? theatre?.Get("Conquest").Table;
        var stages = new List<CampaignStage>();
        var list = conquest != null && conquest.Get("Enabled").Type != DataType.Boolean || conquest?.Get("Enabled").Boolean == true
            ? conquest!.Get("Stages").Table : null;
        if (list != null)
            for (int i = 1; i <= list.Length; i++)
            {
                var st = list.Get(i).Table;
                if (st == null) continue;
                string? airbase = st.Get("Airbase").CastToString();
                var stage = new CampaignStage
                {
                    Number = stages.Count + 1,
                    Name = airbase ?? st.Get("Name").CastToString() ?? $"Stage {i}",
                    Victory = st.Get("Victory").CastToString() ?? (airbase != null ? "Capture" : "Missions"),
                    Captor = (st.Get("Captor").CastToString() ?? "blue").ToLowerInvariant(),
                };
                var steps = st.Get("Missions").Table;
                for (int k = 1; steps != null && k <= steps.Length; k++)
                {
                    var step = steps.Get(k);
                    var names = new List<string>();
                    if (step.Type == DataType.String) names.Add(step.String);
                    else if (step.Type == DataType.Table && step.Table.Get("Mission").IsNotNil()) names.Add(StepName(st, step.Table));
                    else if (step.Type == DataType.Table)
                        for (int j = 1; j <= step.Table.Length; j++)
                        {
                            var e = step.Table.Get(j);
                            if (e.Type == DataType.String) names.Add(e.String);
                            else if (e.Type == DataType.Table) names.Add(StepName(st, e.Table));
                        }
                    if (names.Count > 0) stage.Steps.Add(names);
                }
                stages.Add(stage);
            }
        // progress: the campaign's save (Campaign mode first)
        string dir = Path.Combine(dataDir, "Saves", map, Safe(campaign));
        string? path = new[] { "Campaign.json", "Missions.json" }.Select(f => Path.Combine(dir, f)).FirstOrDefault(File.Exists);
        var save = path != null ? CampaignSave.Load(path) : new CampaignSave();
        bool allBefore = true;
        foreach (var stage in stages)
        {
            var all = stage.Steps.SelectMany(x => x).ToList();
            bool won(string n) => save.Missions.GetValueOrDefault(n) == "Succeeded";
            bool done = stage.Victory == "Capture"
                ? string.Equals(save.Owners.GetValueOrDefault(stage.Name), stage.Captor, StringComparison.OrdinalIgnoreCase)
                : all.All(won);
            stage.State = done ? "Done" : allBefore ? "Current" : "Ahead";
            stage.Next = done ? null : all.FirstOrDefault(n => !won(n));
            allBefore = allBefore && done;
        }
        string source = path == null ? "not played yet" : $"{Path.GetFileNameWithoutExtension(path)} play, saved {save.Saved}";
        return new Result(stages, save, source);
    }

    /// <summary>MissionLib.StepName: Name, else "&lt;Mission&gt; &lt;the stage's Acronym or Name&gt;".</summary>
    private static string StepName(Table stage, Table e) =>
        e.Get("Name").CastToString() ?? $"{e.Get("Mission").CastToString()} {stage.Get("Acronym").CastToString() ?? stage.Get("Name").CastToString() ?? "?"}";

    /// <summary>Runs a config file that returns a table. Names it uses from DCS (coalition.side ...) get a harmless stand-in.</summary>
    private static Table? Run(string path)
    {
        if (!File.Exists(path)) return null;
        var script = new Script(CoreModules.Preset_SoftSandbox);
        var stub = new Table(script);
        var meta = new Table(script);
        meta["__index"] = DynValue.NewCallback((_, _) => DynValue.NewTable(stub));
        meta["__call"] = DynValue.NewCallback((_, _) => DynValue.NewTable(stub));
        stub.MetaTable = meta;
        var globals = new Table(script);
        globals["__index"] = DynValue.NewCallback((_, _) => DynValue.NewTable(stub));
        script.Globals.MetaTable = globals;
        try
        {
            var r = script.DoString(File.ReadAllText(path), null, path);
            return r.Type == DataType.Table ? r.Table : null;
        }
        catch (InterpreterException ex) { throw new InvalidDataException($"{Path.GetFileName(path)}: {ex.DecoratedMessage ?? ex.Message}"); }
    }
}

/// <summary>One player mission (a Commands\Player\*.lua file).</summary>
public sealed class MissionEntry
{
    public string Name { get; set; } = "";
    public string File { get; set; } = "";
    public string Difficulty { get; set; } = "";
    /// <summary>2026-12-25 (George, the Fly button): false = switched off in its mission file -- in the book, not offered by DCS.</summary>
    public bool Enabled { get; set; } = true;
    /// <summary>2026-12-25: the side that flies it ("blue" / "red").</summary>
    public string Side { get; set; } = "blue";
    /// <summary>2026-12-26 (George): the airfield that makes its target OUR OWN ground (all its places, if one is picked) -- DCS
    /// refuses the mission then. The Lua's answer (MissionLib.OurGround) at the catalog's export: the book has no territory rule of
    /// its own. Null: it may be flown, or an older catalog. (Not written when null: the chapters built before it stay as they are.)</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? OwnGround { get; set; }
    /// <summary>2026-12-25: a pick-list mission's number of places (0 = not in the catalog: an older one). The bridge missions
    /// list only the place picked in Sites.</summary>
    public int PlaceCount { get; set; }
    /// <summary>2026-12-25: Threat SEAD / Threat Escort (MissionLib.TypeOf) -- DCS brings them up by itself.</summary>
    [JsonIgnore] public bool IsThreatFix => Type.EndsWith("(threat fix)", StringComparison.OrdinalIgnoreCase);
    /// <summary>"Site strike", "Agent strike", "Convoy", "SEAD" ... (the Lua decides; free text).</summary>
    public string Type { get; set; } = "";
    public List<string> Slots { get; set; } = new();
    /// <summary>2026-12-12: Slots[i]'s loadout (set by MissionCatalog.Load; not in the file).</summary>
    [JsonIgnore] public List<LoadoutEntry?> SlotLoadouts { get; set; } = new();
    public string Briefing { get; set; } = "";
    public string Success { get; set; } = "";
    /// <summary>Hand-written book text from the mission file (optional Book = { Situation, Notes }).</summary>
    public BookText? Book { get; set; }
    /// <summary>Every place the mission can be flown (one is picked at mission start) -- or, when SitePick is false,
    /// its fixed targets (all of them count).</summary>
    public List<SiteEntry> Sites { get; set; } = new();
    /// <summary>2026-12-08: true = the game picks ONE of the Sites; false = the Sites are fixed targets, all in play.</summary>
    public bool SitePick { get; set; } = true;
    /// <summary>2026-12-13: repeats over its places (a pick list): complete only when every place is done.</summary>
    public bool Repeats { get; set; }
    /// <summary>2026-12-12: "Site" | "Area" | "" -- what the possible places are (BookPlaces / SiteStrike in the Lua).</summary>
    public string Places { get; set; } = "";
    /// <summary>2026-12-12: the book's rule -- a satellite picture per site only for a FEW sites. An "Area" mission (a sea
    /// area, a harbour) or more than maxSiteMaps sites: the map marks every place instead.</summary>
    public bool PicturePerSite(int maxSiteMaps) => Places != "Area" && Sites.Count <= maxSiteMaps;

    /// <summary>2026-12-16 (George): ONE satellite picture of the whole area when a mission has too many sites for one each
    /// (a High-Rise city: dozens of tower blocks) -- centred on them, wide enough for all (1-8 km radius). Null: not needed.</summary>
    public SiteEntry? AreaSite(int maxSiteMaps)
    {
        if (Places == "Area" || Sites.Count <= maxSiteMaps) return null;
        if (_area != null) return _area;
        double lat = Sites.Average(s => s.Lat), lon = Sites.Average(s => s.Lon);
        double kmLat = 111.32, kmLon = 111.32 * Math.Cos(lat * Math.PI / 180);
        double km = Sites.Max(s => Math.Sqrt(Math.Pow((s.Lat - lat) * kmLat, 2) + Math.Pow((s.Lon - lon) * kmLon, 2))) + 0.3;
        _area = new SiteEntry { Name = $"the area of all {Sites.Count} places", Lat = lat, Lon = lon, RadiusKm = Math.Clamp(km, 1, 8),
            Label = $"all {Sites.Count} possible places" };
        return _area;
    }
    /// <summary>The area picture's site once AreaSite made it (the renderer looks it up).</summary>
    public SiteEntry? AreaSiteMade => _area;
    private SiteEntry? _area;
    public AgentInfo? Agent { get; set; }
    /// <summary>2026-12-23 (George): a laser mission (an agent or a drone designator) -- its page offers the laser code.</summary>
    public bool Laser { get; set; }
    /// <summary>2026-12-24 (George): the mission's own wingman default (its Wingman key, else the DCS option).</summary>
    public bool Wingman { get; set; }
    /// <summary>2026-12-24: false = no AI wingman offered (a floor objective: he cannot aim at one apartment).</summary>
    public bool WingmanOk { get; set; } = true;
    /// <summary>2026-12-25 (George): the mission's own choices -- each a group box with radio buttons on its page.</summary>
    public List<MissionChoice> Choices { get; set; } = new();
    /// <summary>2026-12-09: what the briefing map draws beyond the sites -- routes, zones, threat rings (null = none).</summary>
    public MissionMap? Map { get; set; }
    /// <summary>Kinds of threat to expect (static: "SAM", "Interceptors", "AAA" ...) -- never their status.</summary>
    public List<string> ThreatKinds { get; set; } = new();
}

/// <summary>2026-12-25 (George): one choice of a mission (its Lua's Choices), e.g. who rides in Marked Car's other vehicles.</summary>
public sealed class MissionChoice
{
    public string Key { get; set; } = "";
    public string Title { get; set; } = "";
    public string Default { get; set; } = "";
    public List<MissionChoiceOption> Options { get; set; } = new();
}

public sealed class MissionChoiceOption
{
    public string Value { get; set; } = "";
    public string Text { get; set; } = "";
    public string Note { get; set; } = "";
}

public sealed class BookText
{
    public string Situation { get; set; } = "";
    public string Notes { get; set; } = "";
}

public sealed class SiteEntry
{
    public string Name { get; set; } = "";
    public double Lat { get; set; }
    public double Lon { get; set; }
    /// <summary>DCS map metres (X north, Z east) -- to match a saved site and to measure threat ranges.</summary>
    public double X { get; set; }
    public double Z { get; set; }
    public double RadiusKm { get; set; } = 1.0;
    public string Label { get; set; } = "";
    public string Recipe { get; set; } = "";
    public string Notes { get; set; } = "";
    /// <summary>2026-12-08: a fixed map-object target's id (marked destroyed from the campaign save), else null.</summary>
    public string? Id { get; set; }
    /// <summary>2026-12-12: the region it belongs to (a city, a coast) -- for the regional maps.</summary>
    public string Region { get; set; } = "";
    /// <summary>2026-12-12: "Site" | "Area"; an Area's box (escape box, sea area) corners in Zone.</summary>
    public string Kind { get; set; } = "";
    public List<LatLon> Zone { get; set; } = new();
    /// <summary>Airfields within 100 NM of the site, nearest first (side = owner when the catalog was exported).</summary>
    public List<AirfieldEntry> Airfields { get; set; } = new();
}

public sealed class AirfieldEntry
{
    public string Name { get; set; } = "";
    public double Lat { get; set; }
    public double Lon { get; set; }
    public double DistNM { get; set; }
    /// <summary>True bearing FROM the site TO the airfield.</summary>
    public double BearingDeg { get; set; }
    /// <summary>"red" | "blue" | "neutral" -- when the catalog was exported (campaign state can change it).</summary>
    public string Side { get; set; } = "";
    /// <summary>What its land command flies: "interceptors", "CAP", "strike", "tanker", "AWACS", "EWR".</summary>
    public List<string> Roles { get; set; } = new();
}

/// <summary>
/// 2026-12-09: a mission's map features (Lua MissionCatalogExport.mapOf). Points: start | end | bridge | port | orbit |
/// area | target | sam | aaa. Lines: road | rail | air (the real road / rail path). Areas: restricted | patrol.
/// Rings: sam (missile range, by Side) | area. Threats are as at the catalog export (session start).
/// </summary>
public sealed class MissionMap
{
    public List<MapPoint> Points { get; set; } = new();
    public List<MapLine> Lines { get; set; } = new();
    public List<MapLine> Areas { get; set; } = new();
    public List<MapRing> Rings { get; set; } = new();

    /// <summary>Every lat / lon the map must show (its extent).</summary>
    public IEnumerable<(double Lat, double Lon)> AllPoints() =>
        Points.Select(p => (p.Lat, p.Lon))
              .Concat(Lines.SelectMany(l => l.Pts).Select(q => (q.Lat, q.Lon)))
              .Concat(Areas.SelectMany(a => a.Pts).Select(q => (q.Lat, q.Lon)));
}

public sealed class MapPoint
{
    public string Kind { get; set; } = "";
    public string Name { get; set; } = "";
    public string Side { get; set; } = "";
    public double Lat { get; set; }
    public double Lon { get; set; }
}

public sealed class LatLon
{
    public double Lat { get; set; }
    public double Lon { get; set; }
}

public sealed class MapLine
{
    public string Kind { get; set; } = "";
    public string Name { get; set; } = "";
    public List<LatLon> Pts { get; set; } = new();
}

public sealed class MapRing
{
    public string Kind { get; set; } = "";
    public string Name { get; set; } = "";
    public string Side { get; set; } = "";
    public double Lat { get; set; }
    public double Lon { get; set; }
    public double RadiusNM { get; set; }
}

public sealed class AgentInfo
{
    public double MenuNM { get; set; } = 20;
    public double LeaveAfterMin { get; set; } = 40;
    public string LaserCode { get; set; } = "";
}

/// <summary>2026-12-12: what one slot carries (the catalog's Loadouts).</summary>
public sealed class LoadoutEntry
{
    public string Aircraft { get; set; } = "";
    public string Side { get; set; } = "";
    public List<LoadoutPylon> Pylons { get; set; } = new();
}

public sealed class LoadoutPylon
{
    public int Pylon { get; set; }
    public string CLSID { get; set; } = "";
}

/// <summary>2026-12-17: an airfield of the catalog's map and whose it was ("blue" / "red").</summary>
public sealed class AirbaseEntry
{
    public string Name { get; set; } = "";
    public string Side { get; set; } = "";
}
