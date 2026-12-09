using GreenFlashSoftware.DcsMissionBook.Model;

namespace GreenFlashSoftware.DcsMissionBook.Battlefield;

public enum MissionProgress { InProgress, Available, Won }

/// <summary>One row of the Battlefield page: where a mission stands and what stands in its way.</summary>
public sealed class MissionStatus
{
    public required MissionEntry Mission { get; init; }
    public MissionProgress Progress { get; set; }
    /// <summary>"2 of 6 destroyed" for a started site mission, else "".</summary>
    public string Detail { get; set; } = "";
    /// <summary>The assigned site (a started mission) or "n candidate sites".</summary>
    public string Area { get; set; } = "";
    /// <summary>False when the mission has no known position (unit / group targets): no threat check.</summary>
    public bool HasPosition { get; set; }
    public List<string> SamsCovering { get; } = new();
    public List<string> InterceptorsCovering { get; } = new();
    public List<string> AaaNear { get; } = new();
    /// <summary>Closed runways / destroyed sensors near it (good news).</summary>
    public List<string> Down { get; } = new();
    /// <summary>"SEAD", "Escort" or "" (clear) -- one obstacle at a time, as in the game (SAMs first).</summary>
    public string DoFirst { get; set; } = "";
    /// <summary>2026-12-08: being flown now (Threats.json Active).</summary>
    public bool FlyingNow { get; set; }
}
