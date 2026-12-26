using System.Text.Json;

namespace GreenFlashSoftware.DcsMissionBook.Model;

/// <summary>
/// The parts of the DynamicTheatre persistence file (Data\Persistence_&lt;map&gt;_&lt;campaign&gt;.json) the Battlefield
/// needs: missions won, the site each started mission was given (its parts), which map objects are dead. Read-only.
/// </summary>
public sealed class CampaignSave
{
    /// <summary>Mission name -> "Succeeded".</summary>
    public Dictionary<string, string> Missions { get; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Mission name -> its saved site.</summary>
    public Dictionary<string, SavedSite> Sites { get; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Map object ids recorded DEAD (an entry with "Life" is only damaged).</summary>
    public HashSet<string> DeadScenery { get; } = new();
    public string Saved { get; private set; } = "";
    /// <summary>2026-12-13: mission -> its milestones (Persistence.AddMilestone: when, what, pilot, place), oldest first.</summary>
    public Dictionary<string, List<Milestone>> Milestones { get; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>2026-12-13: mission -> each pilot's record ("Played": last played, sorties, status).</summary>
    public Dictionary<string, List<PlayedRecord>> Played { get; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>2026-12-13: mission -> pick key -> when ("PicksDone": a pick-list mission's places won).</summary>
    public Dictionary<string, Dictionary<string, string>> PicksDone { get; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>2026-12-13: airbase -> its side now ("Owners": captured bases) -- a Capture stage is done when its captor holds it.</summary>
    public Dictionary<string, string> Owners { get; } = new(StringComparer.OrdinalIgnoreCase);

    public static CampaignSave Load(string path)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var root = doc.RootElement;
        var save = new CampaignSave();
        if (root.TryGetProperty("Saved", out var sv) && sv.ValueKind == JsonValueKind.String) save.Saved = sv.GetString() ?? "";
        if (root.TryGetProperty("Missions", out var ms) && ms.ValueKind == JsonValueKind.Object)
            foreach (var p in ms.EnumerateObject()) save.Missions[p.Name] = p.Value.ToString();
        if (root.TryGetProperty("Scenery", out var sc) && sc.ValueKind == JsonValueKind.Object)
            foreach (var p in sc.EnumerateObject())
                if (!(p.Value.ValueKind == JsonValueKind.Object && p.Value.TryGetProperty("Life", out _))) save.DeadScenery.Add(p.Name);
        if (root.TryGetProperty("Sites", out var st) && st.ValueKind == JsonValueKind.Object)
            foreach (var p in st.EnumerateObject())
            {
                var s = p.Value;
                var site = new SavedSite
                {
                    Label = s.TryGetProperty("Label", out var l) ? l.ToString() : "",
                    PickKey = s.TryGetProperty("PickKey", out var pk) ? pk.ToString() : "", // 2026-12-13: a pick-list mission's current place
                    Town = s.TryGetProperty("Town", out var t) ? t.ToString() : "",
                    X = s.TryGetProperty("X", out var x) && x.TryGetDouble(out var xd) ? xd : 0,
                    Z = s.TryGetProperty("Z", out var z) && z.TryGetDouble(out var zd) ? zd : 0,
                };
                if (s.TryGetProperty("Parts", out var parts) && parts.ValueKind == JsonValueKind.Array)
                    foreach (var part in parts.EnumerateArray())
                        if (part.TryGetProperty("Id", out var id))
                        {
                            site.PartIds.Add(id.ToString());
                            site.Parts.Add(new SavedPart
                            {
                                Id = id.ToString(),
                                Type = part.TryGetProperty("Type", out var ty) ? ty.ToString() : "",
                                Role = part.TryGetProperty("Role", out var ro) ? ro.ToString() : "",
                                Name = part.TryGetProperty("Name", out var nm) ? nm.ToString() : "", // 2026-12-26
                            });
                        }
                save.Sites[p.Name] = site;
            }
        // 2026-12-13: the milestones and the pilots' records (the Mission Book's Status panels)
        static string Str(JsonElement o, string k) => o.TryGetProperty(k, out var v) ? v.ToString() : "";
        if (root.TryGetProperty("Milestones", out var mst) && mst.ValueKind == JsonValueKind.Object)
            foreach (var p in mst.EnumerateObject())
                if (p.Value.ValueKind == JsonValueKind.Array)
                    save.Milestones[p.Name] = p.Value.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.Object)
                        .Select(e => new Milestone { At = Str(e, "At"), Event = Str(e, "Event"), Pilot = Str(e, "Pilot"), Place = Str(e, "Place"), Key = Str(e, "Key") }).ToList();
        if (root.TryGetProperty("Owners", out var ow) && ow.ValueKind == JsonValueKind.Object)
            foreach (var p in ow.EnumerateObject()) save.Owners[p.Name] = p.Value.ToString();
        if (root.TryGetProperty("PicksDone", out var pd) && pd.ValueKind == JsonValueKind.Object)
            foreach (var p in pd.EnumerateObject())
                if (p.Value.ValueKind == JsonValueKind.Object)
                    save.PicksDone[p.Name] = p.Value.EnumerateObject().ToDictionary(k => k.Name, k => k.Value.ValueKind == JsonValueKind.String ? k.Value.GetString() ?? "" : "");
        if (root.TryGetProperty("Played", out var pl) && pl.ValueKind == JsonValueKind.Object)
            foreach (var pilot in pl.EnumerateObject())
                if (pilot.Value.ValueKind == JsonValueKind.Object)
                    foreach (var mi in pilot.Value.EnumerateObject())
                    {
                        if (!save.Played.TryGetValue(mi.Name, out var list)) save.Played[mi.Name] = list = new();
                        list.Add(new PlayedRecord { Pilot = pilot.Name, LastPlayed = Str(mi.Value, "LastPlayed"), Status = Str(mi.Value, "Status"),
                            Sorties = Str(mi.Value, "Sorties") });
                    }
        return save;
    }
}

/// <summary>2026-12-13: one event in a mission's history (the save's "Milestones").</summary>
public sealed class Milestone
{
    public string At { get; set; } = "";
    public string Event { get; set; } = "";
    public string Pilot { get; set; } = "";
    public string Place { get; set; } = "";
    public string Key { get; set; } = ""; // 2026-12-13: the pick's key ("lat,lon" or an object id)
}

/// <summary>2026-12-13: a pilot's record of a mission (the save's "Played").</summary>
public sealed class PlayedRecord
{
    public string Pilot { get; set; } = "";
    public string LastPlayed { get; set; } = "";
    public string Status { get; set; } = "";
    public string Sorties { get; set; } = "";
}

public sealed class SavedSite
{
    public string Label { get; set; } = "";
    public string PickKey { get; set; } = "";
    public string Town { get; set; } = "";
    public double X { get; set; }
    public double Z { get; set; }
    public List<string> PartIds { get; } = new();
    public List<SavedPart> Parts { get; } = new();
}

public sealed class SavedPart
{
    public string Id { get; set; } = "";
    public string Type { get; set; } = "";
    public string Role { get; set; } = "";
    /// <summary>2026-12-26: the mission's own name for it ("switchyard 1"); older saves: empty.</summary>
    public string Name { get; set; } = "";
}
