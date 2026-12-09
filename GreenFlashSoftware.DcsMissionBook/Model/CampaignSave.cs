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
                            });
                        }
                save.Sites[p.Name] = site;
            }
        return save;
    }
}

public sealed class SavedSite
{
    public string Label { get; set; } = "";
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
}
