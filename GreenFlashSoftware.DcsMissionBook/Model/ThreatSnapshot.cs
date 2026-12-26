using System.Text.Json;

namespace GreenFlashSoftware.DcsMissionBook.Model;

/// <summary>
/// Data\Threats.json -- the DynamicTheatre Lua's snapshot of every living air threat, both sides, written at each
/// campaign save. Positions in DCS map metres (X north, Z east) and lat / lon.
/// </summary>
public sealed class ThreatSnapshot
{
    public string Written { get; set; } = "";
    public string Map { get; set; } = "";
    /// <summary>2026-12-08: the mission clock "HH:MM" when written.</summary>
    public string GameTime { get; set; } = "";
    /// <summary>2026-12-08: a sortie is open (saving held): its kills are kept only after a safe landing.</summary>
    public bool InSortie { get; set; }
    /// <summary>2026-12-08: the mission being flown now, or null.</summary>
    public ActiveMission? Active { get; set; }
    public List<SamSite> Sams { get; set; } = new();
    public List<AaaSite> Aaa { get; set; } = new();
    public List<BaseInfo> Bases { get; set; } = new();
    public List<SensorInfo> Sensors { get; set; } = new();

    public static ThreatSnapshot Load(string path) =>
        JsonSerializer.Deserialize<ThreatSnapshot>(File.ReadAllText(path), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
        ?? throw new InvalidDataException($"'{path}' is not a threat snapshot");
}

/// <summary>2026-12-08: the mission being flown when the snapshot was written -- its site and parts LIVE.</summary>
public sealed class ActiveMission
{
    public string Mission { get; set; } = "";
    /// <summary>"" when the mission has no site (unit / group targets).</summary>
    public string Site { get; set; } = "";
    public double X { get; set; }
    public double Z { get; set; }
    public double Lat { get; set; }
    public double Lon { get; set; }
    public List<ActivePart> Parts { get; set; } = new();
    public bool HasSite => X != 0 || Z != 0;
}

public sealed class ActivePart
{
    public string Id { get; set; } = "";
    public string Type { get; set; } = "";
    public string Role { get; set; } = "";
    /// <summary>2026-12-26: the mission's own name for it ("switchyard 1"); older files: empty.</summary>
    public string Name { get; set; } = "";
    public double Lat { get; set; }
    public double Lon { get; set; }
    public bool Dead { get; set; }
}

public sealed class SamSite
{
    public string Side { get; set; } = "";
    public string Name { get; set; } = "";
    public string Group { get; set; } = "";
    public double Lat { get; set; }
    public double Lon { get; set; }
    public double X { get; set; }
    public double Z { get; set; }
    public double RangeNM { get; set; }
}

public sealed class AaaSite
{
    public string Side { get; set; } = "";
    public string Name { get; set; } = "";
    public int Count { get; set; }
    public string Group { get; set; } = "";
    public double Lat { get; set; }
    public double Lon { get; set; }
    public double X { get; set; }
    public double Z { get; set; }
}

public sealed class BaseInfo
{
    public string Name { get; set; } = "";
    public string Side { get; set; } = "";
    public double Lat { get; set; }
    public double Lon { get; set; }
    public double X { get; set; }
    public double Z { get; set; }
    public List<InterceptorSquadron> Interceptors { get; set; } = new();
    public List<string> Roles { get; set; } = new();
    /// <summary>True when the side's chief can scramble its alert flights.</summary>
    public bool HasChief { get; set; }
    public double ZoneNM { get; set; } = 60;
    /// <summary>DCS reported the runway destroyed (craters) -- MOOSE then launches nothing from this base.</summary>
    public bool RunwayClosed { get; set; }
    public string RepairDate { get; set; } = "";
    /// <summary>2026-12-08: the base's warehouse alive? (null = unknown). Dead: no resupply, nothing here is repaired.</summary>
    public bool? WarehouseAlive { get; set; }
}

public sealed class InterceptorSquadron
{
    public string Type { get; set; } = "";
    public int Flights { get; set; }
}

public sealed class SensorInfo
{
    public string Name { get; set; } = "";
    public string Base { get; set; } = "";
    public string Side { get; set; } = "";
    public double Lat { get; set; }
    public double Lon { get; set; }
    public bool Alive { get; set; }
    public string RepairDate { get; set; } = "";
}
