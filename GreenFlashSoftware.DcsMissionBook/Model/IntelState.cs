using System.Text.Json;

namespace GreenFlashSoftware.DcsMissionBook.Model;

/// <summary>
/// The Intel Update for one mission (2026-12-08: built by BattlefieldBuilder.BuildIntel from the catalog, the campaign
/// save and Threats.json): its site, the targets left, threats WITH status, today's airfields. Never in the book.
/// </summary>
public sealed class IntelState
{
    public string Written { get; set; } = "";
    public string Mission { get; set; } = "";
    public SiteEntry? Site { get; set; }
    public List<TargetState> Targets { get; set; } = new();
    public List<ThreatState> Threats { get; set; } = new();
    public string AgentCallsign { get; set; } = "";
    public string LaserCode { get; set; } = "";
    // 2026-12-08: how fresh it is
    /// <summary>Threats.json's PC time ("" = no snapshot yet).</summary>
    public string ThreatsWritten { get; set; } = "";
    /// <summary>The mission clock of that snapshot.</summary>
    public string GameTime { get; set; } = "";
    /// <summary>The campaign save's PC time.</summary>
    public string Saved { get; set; } = "";
    /// <summary>This mission is being flown now (Threats.json Active).</summary>
    public bool FlyingNow { get; set; }
    /// <summary>A sortie is open: live kills are not kept until a safe landing.</summary>
    public bool InSortie { get; set; }
    /// <summary>Which site this is: "the game's pick (flying now)", "chosen in the app" ...</summary>
    public string SitePick { get; set; } = "";

    public static IntelState Load(string path) =>
        JsonSerializer.Deserialize<IntelState>(File.ReadAllText(path), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
        ?? throw new InvalidDataException($"'{path}' is not an intel file");
}

public sealed class TargetState
{
    public string Name { get; set; } = "";
    public double Lat { get; set; }
    public double Lon { get; set; }
    public bool Destroyed { get; set; }
}

public sealed class ThreatState
{
    public string Kind { get; set; } = "";
    public string Name { get; set; } = "";
    public string Where { get; set; } = "";
    /// <summary>"ACTIVE" | "GROUNDED" | "DESTROYED" | "BACK IN SERVICE" ...</summary>
    public string Status { get; set; } = "";
    public string Note { get; set; } = "";
}
