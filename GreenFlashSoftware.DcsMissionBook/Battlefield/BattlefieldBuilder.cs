using GreenFlashSoftware.DcsMissionBook.Model;

namespace GreenFlashSoftware.DcsMissionBook.Battlefield;

/// <summary>
/// The Battlefield: per mission, its progress (from the CAMPAIGN SAVE) and what covers its site (from the THREAT
/// SNAPSHOT), as the game's obstacle checks would see it -- SAM inside its missile range, an interceptor base with
/// flights left, a chief and an open runway inside its scramble zone, AAA within 5 NM. Hostile = not the player's side.
/// </summary>
public static class BattlefieldBuilder
{
    private const double MetresPerNM = 1852;
    private const double AaaNearNM = 5, DownNearNM = 100;

    public static List<MissionStatus> Build(MissionCatalog catalog, CampaignSave save, ThreatSnapshot? threats, string playerSide = "blue")
    {
        var rows = new List<MissionStatus>();
        foreach (var m in catalog.Missions)
        {
            var row = new MissionStatus { Mission = m };
            save.Sites.TryGetValue(m.Name, out var saved);
            bool won = save.Missions.TryGetValue(m.Name, out var st) && st.Equals("Succeeded", StringComparison.OrdinalIgnoreCase);
            // 2026-12-19 (George): IN PROGRESS = a pilot has flown it and not finished (the save's "Played"), as the chapters'
            // Status says -- a saved PLACE alone is only the place chosen for it (almost every mission has one)
            row.Progress = won ? MissionProgress.Won : Flown(save, m.Name) ? MissionProgress.InProgress : MissionProgress.Available;

            // where: the saved site, else the middle of the candidate sites
            double? x = null, z = null;
            if (saved != null && (saved.X != 0 || saved.Z != 0))
            {
                x = saved.X; z = saved.Z;
                int dead = saved.PartIds.Count(id => save.DeadScenery.Contains(id));
                row.Detail = saved.PartIds.Count > 0 ? $"{dead} of {saved.PartIds.Count} destroyed" : "";
                row.Area = string.IsNullOrEmpty(saved.Town) ? saved.Label : $"{saved.Label} at {saved.Town}";
            }
            else if (m.Sites.Count > 0 && m.Sites.Any(s => s.X != 0 || s.Z != 0))
            {
                x = m.Sites.Average(s => s.X); z = m.Sites.Average(s => s.Z);
                // 2026-12-20 (George): intelligence-report wording -- the target is at ONE of the sites
                row.Area = m.Sites.Count == 1 ? m.Sites[0].Name
                    : won ? $"Struck at 1 of {m.Sites.Count} suspected sites (location not on file)"
                    : $"Target at 1 of {m.Sites.Count} suspected sites";
            }
            row.FlyingNow = threats?.Active?.Mission == m.Name;
            row.HasPosition = x.HasValue;
            if (x.HasValue && threats != null) Assess(row, x.Value, z!.Value, threats, playerSide);
            rows.Add(row);
        }
        return rows.OrderByDescending(r => r.FlyingNow).ThenBy(r => r.Progress).ThenBy(r => r.Mission.Name).ToList();
    }

    /// <summary>2026-12-19: flown and not finished -- a pilot's record says Active / InProgress.</summary>
    private static bool Flown(CampaignSave save, string mission) =>
        save.Played.TryGetValue(mission, out var recs) && recs.Any(r => r.Status is "Active" or "InProgress");

    /// <summary>
    /// 2026-12-08: the Intel Update for ONE mission, from the same three files: which site (siteIndex = a candidate
    /// picked in the app; -1 = the game's pick: the one flown now, else the saved one, else the first candidate), its
    /// targets (LIVE while flying, else as saved), what covers it and what is down near it, the airfields near it with
    /// TODAY's owner and runway. The agent and laser code are assigned at the briefing.
    /// </summary>
    public static IntelState BuildIntel(MissionCatalog catalog, CampaignSave save, ThreatSnapshot? threats, MissionEntry m,
        string playerSide = "blue", int siteIndex = -1)
    {
        save.Sites.TryGetValue(m.Name, out var saved);
        var active = threats?.Active is { } act && act.Mission == m.Name ? act : null;
        bool won = save.Missions.TryGetValue(m.Name, out var st) && st.Equals("Succeeded", StringComparison.OrdinalIgnoreCase);
        var row = new MissionStatus { Mission = m, Progress = won ? MissionProgress.Won : Flown(save, m.Name) || active != null ? MissionProgress.InProgress : MissionProgress.Available };

        SiteEntry? Nearest(double x, double z) => m.Sites.Count == 0 ? null : m.Sites.OrderBy(s => (s.X - x) * (s.X - x) + (s.Z - z) * (s.Z - z)).First();
        double? px = null, pz = null;
        SiteEntry? site = null;
        string pick = "";
        if (siteIndex >= 0 && siteIndex < m.Sites.Count)
        {
            site = m.Sites[siteIndex]; px = site.X; pz = site.Z; row.Area = site.Name; pick = "chosen in the app";
        }
        else if (active is { HasSite: true })
        {
            px = active.X; pz = active.Z; site = Nearest(active.X, active.Z); row.Area = active.Site;
            pick = m.SitePick ? "the game's pick (flying now)" : "fixed targets (flying now)";
        }
        else if (saved != null && (saved.X != 0 || saved.Z != 0))
        {
            px = saved.X; pz = saved.Z; site = Nearest(saved.X, saved.Z);
            row.Area = string.IsNullOrEmpty(saved.Town) ? saved.Label : $"{saved.Label} at {saved.Town}"; pick = "the game's pick (saved)";
        }
        else if (m.Sites.Count > 0)
        {
            site = m.Sites[0]; row.Area = site.Name;
            pick = !m.SitePick ? "fixed targets (all count)" : m.Sites.Count > 1 ? "first candidate (not picked yet)" : "";
            if (site.X != 0 || site.Z != 0) { px = site.X; pz = site.Z; }
        }
        row.HasPosition = px.HasValue;
        if (px.HasValue && threats != null) Assess(row, px.Value, pz!.Value, threats, playerSide);

        var intel = new IntelState
        {
            Written = string.IsNullOrEmpty(threats?.Written) ? save.Saved : threats!.Written,
            Mission = m.Name,
            AgentCallsign = m.Agent != null ? "assigned at the briefing" : "",
            LaserCode = m.Agent != null ? "given in the briefing" : "",
            ThreatsWritten = threats?.Written ?? "",
            GameTime = threats?.GameTime ?? "",
            Saved = save.Saved,
            FlyingNow = active != null,
            InSortie = active != null && threats!.InSortie,
            SitePick = pick,
        };
        if (site != null)
        {
            var copy = new SiteEntry { Name = string.IsNullOrEmpty(row.Area) ? site.Name : row.Area, Lat = site.Lat, Lon = site.Lon, X = site.X, Z = site.Z,
                                       RadiusKm = site.RadiusKm, Label = site.Label, Notes = site.Notes };
            foreach (var a in site.Airfields)
            {
                var b = threats?.Bases.FirstOrDefault(bb => bb.Name == a.Name);
                var roles = new List<string>(a.Roles);
                if (b?.RunwayClosed == true) roles.Add("RUNWAY DESTROYED");
                if (b?.WarehouseAlive == false) roles.Add("WAREHOUSE DESTROYED");
                copy.Airfields.Add(new AirfieldEntry { Name = a.Name, Lat = a.Lat, Lon = a.Lon, DistNM = a.DistNM, BearingDeg = a.BearingDeg,
                                                       Side = b?.Side ?? a.Side, Roles = roles });
            }
            intel.Site = copy;
        }
        // targets: the game's site only (a candidate picked in the app has no parts chosen yet)
        // 2026-12-26 (George): the mission's own name ("Turbine hall", "Switchyard 1"); older saves without one: role (type)
        static string PartName(string name, string role, string type) => !string.IsNullOrEmpty(name) ? char.ToUpperInvariant(name[0]) + name[1..]
            : string.IsNullOrEmpty(role) ? type : $"{role} ({type})";
        if (siteIndex < 0 && active is { Parts.Count: > 0 })
            foreach (var p in active.Parts)
                intel.Targets.Add(new TargetState { Name = PartName(p.Name, p.Role, p.Type), Lat = p.Lat, Lon = p.Lon, Destroyed = p.Dead });
        else if (siteIndex < 0 && saved != null && saved.Parts.Count > 0)
            foreach (var p in saved.Parts)
                intel.Targets.Add(new TargetState { Name = PartName(p.Name, p.Role, p.Type), Destroyed = save.DeadScenery.Contains(p.Id) });
        // 2026-12-08: fixed map-object targets -- each one, destroyed if the save has its map object dead (2026-12-09:
        // only when they ARE map objects -- a group target's fate is not in the save, so no list rather than a wrong one)
        else if (!m.SitePick && m.Sites.Any(q => !string.IsNullOrEmpty(q.Id)))
            foreach (var s in siteIndex >= 0 && site != null ? new List<SiteEntry> { site } : m.Sites)
                intel.Targets.Add(new TargetState { Name = s.Name, Lat = s.Lat, Lon = s.Lon,
                                                    Destroyed = !string.IsNullOrEmpty(s.Id) && save.DeadScenery.Contains(s.Id) });
        foreach (var s in row.SamsCovering) intel.Threats.Add(new ThreatState { Kind = "SAM", Name = s, Status = "ACTIVE", Note = "Covers the target" });
        foreach (var s in row.InterceptorsCovering) intel.Threats.Add(new ThreatState { Kind = "Interceptors", Name = s, Status = "ACTIVE", Note = "Inside its scramble zone" });
        foreach (var s in row.AaaNear) intel.Threats.Add(new ThreatState { Kind = "AAA", Name = s, Status = "ACTIVE", Note = "Stay above 10,000 ft" });
        foreach (var s in row.Down) intel.Threats.Add(new ThreatState { Kind = "Down", Name = s, Status = s.Contains("runway") ? "GROUNDED" : "DESTROYED" });
        if (!string.IsNullOrEmpty(row.DoFirst)) intel.Threats.Insert(0, new ThreatState { Kind = "Do first", Name = row.DoFirst, Status = "ACTIVE",
            Note = row.DoFirst == "SEAD" ? "SAMs cover the target: a SEAD slot first" : "Interceptors cover the target: escort the strike on their base first" });
        return intel;
    }

    private static double NM(double x1, double z1, double x2, double z2) =>
        Math.Sqrt((x1 - x2) * (x1 - x2) + (z1 - z2) * (z1 - z2)) / MetresPerNM;

    private static void Assess(MissionStatus row, double x, double z, ThreatSnapshot t, string playerSide)
    {
        bool Hostile(string side) => !string.Equals(side, playerSide, StringComparison.OrdinalIgnoreCase) && side != "neutral";

        foreach (var s in t.Sams.Where(q => Hostile(q.Side)))
        {
            double d = NM(x, z, s.X, s.Z);
            if (d <= s.RangeNM) row.SamsCovering.Add($"{s.Name} ({d:0} NM)");
        }
        foreach (var b in t.Bases)
        {
            double d = NM(x, z, b.X, b.Z);
            int flights = b.Interceptors.Sum(i => i.Flights);
            if (Hostile(b.Side) && b.HasChief && flights > 0 && !b.RunwayClosed && d <= b.ZoneNM)
                row.InterceptorsCovering.Add($"{b.Name} ({d:0} NM: {string.Join(", ", b.Interceptors.Where(i => i.Flights > 0).Select(i => i.Type))})");
            if (Hostile(b.Side) && b.RunwayClosed && d <= DownNearNM)
                row.Down.Add($"{b.Name} runway destroyed (craters)" + (string.IsNullOrEmpty(b.RepairDate) ? "" : $" -- repaired ~{b.RepairDate}"));
            if (Hostile(b.Side) && b.WarehouseAlive == false && d <= DownNearNM) // 2026-12-08: no resupply, nothing repaired
                row.Down.Add($"{b.Name} warehouse destroyed -- no resupply, no repairs while it is down");
        }
        foreach (var a in t.Aaa.Where(q => Hostile(q.Side)))
        {
            double d = NM(x, z, a.X, a.Z);
            if (d <= AaaNearNM) row.AaaNear.Add($"{a.Count} x {a.Name} ({d:0.#} NM)");
        }
        foreach (var s in t.Sensors.Where(q => Hostile(q.Side) && !q.Alive))
        {
            var b = t.Bases.FirstOrDefault(bb => bb.Name == s.Base);
            if (b == null || NM(x, z, b.X, b.Z) > DownNearNM) continue;
            row.Down.Add($"{s.Base} EWR destroyed" + (string.IsNullOrEmpty(s.RepairDate) ? "" : $" (back ~{s.RepairDate})"));
        }

        if (row.Progress != MissionProgress.Won)
            row.DoFirst = row.SamsCovering.Count > 0 ? "SEAD" : row.InterceptorsCovering.Count > 0 ? "Escort" : "";
    }
}
