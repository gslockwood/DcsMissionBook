using System.Globalization;
using System.Net;
using System.Text;
using GreenFlashSoftware.DcsMissionBook.Imagery;
using GreenFlashSoftware.DcsMissionBook.Model;

namespace GreenFlashSoftware.DcsMissionBook.Rendering;

/// <summary>
/// HTML in the draft PDF's style (navy / steel / desert gold; red-amber-green only for threat status): a cover, then a
/// chapter per mission -- intro beside a mission card, the slots, the sites table, one figure per site (image beside
/// its key facts). Static: no campaign state.
/// </summary>
public sealed class HtmlBookRenderer : IBookRenderer
{
    public string Extension => ".html";

    /// <summary>2026-12-12: the same rule as BookBuilder.MaxSiteMaps (set together, from AppSettings).</summary>
    public static int MaxSiteMaps { get; set; } = 10;

    /// <summary>2026-12-12: DCS's pylon items (Weapons.json); null = slot names only.</summary>
    public static WeaponsDb? Weapons { get; set; }
    /// <summary>2026-12-13 (George): the campaign save the chapters' STATUS panels read (null / empty: no panel).</summary>
    public static CampaignSave? Progress { get; set; }
    /// <summary>2026-12-19 (George): mission -> its chapter (the Battlefield links each name to its briefing); null = no links.</summary>
    public static Dictionary<string, string>? ChapterHrefs { get; set; }
    /// <summary>2026-12-13 (George): building the ORIGINAL ISSUE -- the book as at the start: no Status panels, no COMPLETED
    /// marks, no "fly this next".</summary>
    public static bool OriginalIssue { get; set; }
    /// <summary>2026-12-13 (George): building the CAMPAIGN book -- contents by stage and step. 2026-12-25 (George): its pages
    /// have the settings and the Fly button too, on the missions open now (was: read-only).</summary>
    public static bool CampaignBook { get; set; }
    /// <summary>2026-12-25: the Campaign book's stages (which missions are open now); null = the Missions book.</summary>
    public static IReadOnlyList<CampaignStage>? Stages { get; set; }
    private static bool NoFly => OriginalIssue;

    /// <summary>2026-12-25 (George): why a mission has NO Fly button; null = it has one. Complete = the Status badge's rule
    /// (StatusOf). stages: Campaign mode's (null: any mission may be flown). The app asks the same before it saves.</summary>
    public static string? NoFlyReason(MissionEntry m, CampaignSave? save, IReadOnlyList<CampaignStage>? stages)
    {
        if (StatusOf(m, save, stages != null).complete) return "Mission complete -- it is not offered any more.";
        if (!m.Enabled) return "Switched off in its mission file (Enabled = false) -- DCS does not offer it.";
        if (m.IsThreatFix) return "DCS brings this mission up by itself when a threat blocks another one.";
        if (m.Slots.Count == 0) return "This mission lists no loadout.";
        return stages == null ? null : StageGate(m.Name, save, stages);
    }

    /// <summary>2026-12-25: Conquest.MissionGate (the Lua) in the book -- KEEP THE TWO THE SAME: every earlier stage done, and
    /// every earlier step of its own stage won. Null: open now.</summary>
    private static string? StageGate(string name, CampaignSave? save, IReadOnlyList<CampaignStage> stages)
    {
        for (int i = 0; i < stages.Count; i++)
        {
            int step = stages[i].Steps.FindIndex(st => st.Contains(name));
            if (step < 0) continue;
            if (stages.Take(i).FirstOrDefault(st => st.State != "Done") is { } prev) return $"Not open yet -- stage {prev.Number} ({prev.Name}) first.";
            string? wait = stages[i].Steps.Take(step).SelectMany(st => st).FirstOrDefault(n => save?.Missions.GetValueOrDefault(n) != "Succeeded");
            return wait == null ? null : $"Not open yet -- {wait} first.";
        }
        return "Not on the campaign's path.";
    }

    /// <summary>2026-12-13: what the Status panel shows, as one string (a change rewrites the chapter).</summary>
    public static string StatusKey(MissionEntry m)
    {
        if (Progress == null || OriginalIssue) return "";
        var rows = PlaceRows(m);
        var ms = Progress.Milestones.GetValueOrDefault(m.Name);
        var pl = Progress.Played.GetValueOrDefault(m.Name);
        return string.Join(";", Progress.Missions.GetValueOrDefault(m.Name) ?? "",
            string.Join("|", (ms ?? new()).Select(e => $"{e.At},{e.Event},{e.Pilot},{e.Place},{e.Key}")),
            string.Join("|", (pl ?? new()).Select(r => $"{r.Pilot},{r.Status},{r.LastPlayed}")),
            rows == null ? PlacesDone(m, Progress, CampaignBook)?.ToString() ?? "" : string.Join("|", rows.Select(r => $"{r.State},{r.When},{r.Pilot}")),
            NoFlyReason(m, Progress, Stages) ?? ""); // 2026-12-25: a stage opened -> its pages get the Fly button
    }

    /// <summary>2026-12-13 (George): one row per PLACE of a multi-place mission (a pick list / several sites): Done (a
    /// milestone, a recorded pick, or the current pick of a won mission), In play (the current pick), Open. Null: one place.</summary>
    private sealed record PlaceRow(SiteEntry Site, string State, string When, string Pilot);
    private static List<PlaceRow>? PlaceRows(MissionEntry m) => PlaceRows(m, Progress, CampaignBook);
    private static List<PlaceRow>? PlaceRows(MissionEntry m, CampaignSave? Progress, bool CampaignBook) // 2026-12-25: of any save
    {
        // (a stage / a site picked once: one win completes it; 2026-12-16: the CAMPAIGN book counts every stage step once)
        if (Progress == null || CampaignBook || !m.Repeats || m.Sites.Count < 2) return null;
        var ms = Progress.Milestones.GetValueOrDefault(m.Name) ?? new();
        var picks = Progress.PicksDone.GetValueOrDefault(m.Name) ?? new();
        string current = Progress.Sites.GetValueOrDefault(m.Name)?.PickKey ?? "";
        bool won = Progress.Missions.GetValueOrDefault(m.Name) == "Succeeded";
        var rec = Progress.Played.GetValueOrDefault(m.Name)?.FirstOrDefault(r => r.Status == "Succeeded");
        var rows = new List<PlaceRow>();
        foreach (var site in m.Sites)
        {
            var e = ms.FirstOrDefault(x => x.Event == "Completed" && (x.Key.Length > 0 ? SameKey(x.Key, site) : x.Place == site.Name));
            var pick = picks.FirstOrDefault(kv => SameKey(kv.Key, site));
            if (e != null) rows.Add(new(site, "Done", e.At, e.Pilot == "others" ? "(other flights)" : e.Pilot));
            else if (pick.Key != null) rows.Add(new(site, "Done", pick.Value, ""));
            else if (current.Length > 0 && SameKey(current, site))
                rows.Add(won ? new PlaceRow(site, "Done", rec?.LastPlayed ?? "", rec?.Pilot ?? "") : new PlaceRow(site, "In play", "", ""));
            else rows.Add(new(site, "Open", "", ""));
        }
        return rows;
    }

    /// <summary>2026-12-25 (George): a pick-list mission whose Sites do NOT list its places (the bridges: only the one picked) --
    /// how many are done (PicksDone + the current pick of a won one). Null: not such a mission, or an older catalog.</summary>
    private static int? PlacesDone(MissionEntry m, CampaignSave? save, bool campaign)
    {
        if (save == null || campaign || !m.Repeats || m.Sites.Count >= 2 || m.PlaceCount < 2) return null;
        var done = new HashSet<string>(save.PicksDone.GetValueOrDefault(m.Name)?.Keys ?? Enumerable.Empty<string>());
        if (save.Missions.GetValueOrDefault(m.Name) == "Succeeded" && save.Sites.GetValueOrDefault(m.Name)?.PickKey is { Length: > 0 } key) done.Add(key);
        return Math.Min(done.Count, m.PlaceCount);
    }

    /// <summary>A pick key ("lat,lon", 5 decimals) is this site (within ~30 m); 2026-12-20 (George): or a map-object id
    /// key (a High-Rise building, picked by its id) is this site's Id -- it never matched, so a won High-Rise showed no Status.</summary>
    private static bool SameKey(string key, SiteEntry site)
    {
        if (!string.IsNullOrEmpty(site.Id) && key == site.Id) return true;
        var a = key.Split(',');
        return a.Length == 2 && double.TryParse(a[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var la)
            && double.TryParse(a[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var lo)
            && Math.Abs(la - site.Lat) < 0.0003 && Math.Abs(lo - site.Lon) < 0.0003;
    }

    /// <summary>2026-12-13: COMPLETED (all done) / n/N DONE (a multi-place mission) / IN PROGRESS for the contents and the
    /// Status heading (null: nothing to show).</summary>
    private static string? StatusBadge(MissionEntry m) => StatusOf(m).badge;
    private static (string? badge, bool complete) StatusOf(MissionEntry m) => OriginalIssue ? (null, false) : StatusOf(m, Progress, CampaignBook);
    private static (string? badge, bool complete) StatusOf(MissionEntry m, CampaignSave? Progress, bool CampaignBook) // 2026-12-25: of any save
    {
        if (Progress == null) return (null, false);
        var rows = PlaceRows(m, Progress, CampaignBook);
        if (rows != null)
        {
            int done = rows.Count(r => r.State == "Done");
            if (done == rows.Count) return (Badge("COMPLETED", "--green"), true);
            if (done > 0) return (Badge($"{done}/{rows.Count} DONE", "--green"), false);
        }
        else if (PlacesDone(m, Progress, CampaignBook) is { } places) // 2026-12-25: the bridges -- COMPLETED came after ONE win
        {
            if (places >= m.PlaceCount) return (Badge("COMPLETED", "--green"), true);
            if (places > 0) return (Badge($"{places}/{m.PlaceCount} DONE", "--green"), false);
        }
        else
        {
            if (Progress.Missions.GetValueOrDefault(m.Name) == "Succeeded") return (Badge("COMPLETED", "--green"), true);
            int done = Progress.Milestones.GetValueOrDefault(m.Name)?.Count(e => e.Event == "Completed") ?? 0;
            if (done > 0) return (Badge($"DONE {done}\u00D7", "--green"), false); // a repeatable one, offered again
        }
        if (Progress.Played.GetValueOrDefault(m.Name)?.Any(r => r.Status is "Active" or "InProgress") == true) return (Badge("IN PROGRESS", "--amber"), false);
        return (null, false);
    }

    /// <summary>2026-12-13 (George): a chapter's STATUS. A multi-place mission: a row per place (Done / In play / Open, when,
    /// pilot); others: each milestone. The whole mission done: a MISSION COMPLETE banner.</summary>
    private static void StatusPanel(StringBuilder sb, MissionEntry m)
    {
        var (badge, complete) = StatusOf(m);
        if (badge == null || Progress == null) return;
        if (complete) sb.Append("<div class='banner done'>MISSION COMPLETE</div>");
        var rows = PlaceRows(m);
        if (rows != null)
        {
            sb.Append("<section class='panel'><h3>Status &mdash; ").Append(rows.Count(r => r.State == "Done")).Append(" of ").Append(rows.Count)
              .Append(" places done ").Append(badge).Append("</h3><table><tr><th>Place</th><th>Status</th><th>When</th><th>Pilot</th></tr>");
            foreach (var r in rows.OrderBy(r => r.State == "Done" ? 0 : r.State == "In play" ? 1 : 2).ThenBy(r => r.Site.Name, StringComparer.OrdinalIgnoreCase))
                sb.Append("<tr><td>").Append(E(r.Site.Name)).Append("</td><td>")
                  .Append(r.State == "Done" ? Badge("DONE", "--green") : r.State == "In play" ? Badge("IN PLAY", "--amber") : "<span class='small'>open</span>")
                  .Append("</td><td>").Append(E(r.When)).Append("</td><td>").Append(E(r.Pilot)).Append("</td></tr>");
            sb.Append("</table></section>");
            return;
        }
        var ms = Progress.Milestones.GetValueOrDefault(m.Name) ?? new();
        var pl = Progress.Played.GetValueOrDefault(m.Name) ?? new();
        sb.Append("<section class='panel'><h3>Status ").Append(badge).Append("</h3><table><tr><th>When</th><th>Pilot</th><th>What</th><th>Where</th></tr>");
        foreach (var e in Enumerable.Reverse(ms))
            sb.Append("<tr><td>").Append(E(e.At)).Append("</td><td>").Append(E(e.Pilot == "others" ? "(other flights)" : e.Pilot))
              .Append("</td><td>").Append(E(e.Event)).Append("</td><td>").Append(E(e.Place)).Append("</td></tr>");
        if (ms.Count == 0)
        {
            // won before milestones were kept (2026-12-13): the pilots' records, if any
            var rec = pl.Where(r => r.Status is "Succeeded" or "Active" or "InProgress").ToList();
            foreach (var r in rec)
                sb.Append("<tr><td>").Append(E(r.LastPlayed)).Append("</td><td>").Append(E(r.Pilot)).Append("</td><td>")
                  .Append(E(r.Status == "Succeeded" ? "Completed" : "In progress")).Append("</td><td></td></tr>");
            if (rec.Count == 0)
                sb.Append("<tr><td colspan='4' class='small'>Completed -- when and by whom was not recorded (before 2026-12-13).</td></tr>");
        }
        sb.Append("</table></section>");
    }

    private const string Css = """
        :root { --navy:#14233A; --steel:#2F4A6D; --sand:#C9A227; --pale:#EEF2F7; --palesand:#FBF6E6; --grey:#5A6472;
                --red:#A3262A; --amber:#C77C02; --green:#2E7D32; --line:#C5CEDA; --quiet:#D5DAE1; }
        * { box-sizing:border-box; }
        body { margin:0; font-family:"Segoe UI",Helvetica,Arial,sans-serif; font-size:14px; color:#1D232B; background:#fff; }
        header.top { background:var(--navy); color:#fff; padding:8px 28px; font-weight:600; font-size:12px; letter-spacing:.06em;
                     border-bottom:4px solid var(--sand); position:sticky; top:0; z-index:2;
                     display:flex; justify-content:space-between; align-items:center; gap:16px; }
        nav.bk { display:flex; gap:18px; flex-wrap:wrap; }
        nav.bk a { color:#fff; text-decoration:none; } nav.bk a:hover { color:var(--sand); }
        .navfoot { background:var(--navy); padding:8px 14px; margin:26px -38px 0; font-size:12px; font-weight:600; }
        table.toc a { color:var(--navy); font-weight:600; text-decoration:none; } table.toc a:hover { color:var(--sand); }
        .crumb { margin-top:22px; font-size:13px; color:var(--grey); }
        .crumb a { color:var(--steel); font-weight:600; text-decoration:none; } .crumb a:hover { color:var(--sand); }
        h3[id] { scroll-margin-top:48px; }
        .cover { background:var(--navy); color:#fff; padding:60px 48px; display:grid; grid-template-columns:1fr 360px; gap:32px; }
        .cover h1 { font-size:42px; margin:6px 0 10px; border-left:8px solid var(--sand); padding-left:16px; }
        .cover .kick { color:var(--sand); font-weight:700; letter-spacing:.08em; }
        .cover .sub { color:#B9C6D8; }
        .stamp { display:inline-block; background:var(--red); color:#fff; font-weight:700; padding:6px 16px; margin-top:20px; }
        .cover img { width:100%; border:3px solid var(--sand); }
        /* 2026-12-09 (George picked "2 Folder"): a manila briefing sheet on a dark desk, red EXERCISE bands top and
           bottom, each section its own panel */
        body { background:#3E444C; }
        main { max-width:1120px; margin:26px auto 44px; background:#F4EFE2; border:1px solid #CDBF9F;
               box-shadow:0 6px 26px rgba(0,0,0,.45); padding:0 38px 34px; }
        main::before, main::after { content:"EXERCISE \00a0\2022\00a0 EXERCISE \00a0\2022\00a0 EXERCISE"; display:block; margin:0 -38px;
               background:#B5121B; color:#FFE9A8; text-align:center; font-weight:800; letter-spacing:.35em; font-size:12px; padding:5px 0; }
        main::before { margin-bottom:6px; }
        main::after { margin-top:26px; margin-bottom:-34px; }
        .panel { background:#FBF8F0; border:1px solid #E1D6BC; border-left:5px solid #8C6D2E; border-radius:2px;
                 padding:4px 18px 14px; margin:18px 0; }
        .panel > h3:first-child, .panel > .kick:first-child { margin-top:12px; }
        .kick { color:var(--sand); font-weight:700; font-size:12px; letter-spacing:.08em; margin-top:28px; }
        /* 2026-12-19 (George): WHAT PAGE THIS IS -- a clear label at the top of each page (Contents, Mission briefing,
           Intel Update, Battlefield): bigger, white on steel blue */
        main > .kick:first-child, main > .crumb + .kick, .pagekind { display:inline-block; font-size:16px; letter-spacing:.12em;
            color:#fff; background:var(--steel); padding:5px 14px; border-radius:4px; margin-top:18px; }
        h2 { color:var(--navy); font-size:28px; margin:2px 0 8px; }
        h3 { color:var(--steel); font-size:16px; margin:18px 0 6px; }
        .cols { display:grid; grid-template-columns:1.7fr 1fr; gap:24px; align-items:start; }
        .fig { display:grid; grid-template-columns:1.45fr 1fr; gap:22px; align-items:start; margin:18px 0 26px; }
        .fig.flip { grid-template-columns:1fr 1.45fr; }
        .fig.flip .img { order:2; }
        .fig img { width:100%; display:block; }
        .cap { color:var(--grey); font-size:12px; margin-top:4px; }
        .card { background:#FFF8DE; border-left:5px solid var(--sand); padding:10px 14px; }
        .card b.t { color:var(--sand); font-size:12px; letter-spacing:.06em; }
        .note { background:var(--pale); border-left:5px solid var(--steel); padding:10px 14px; margin-top:10px; }
        table { border-collapse:collapse; width:100%; margin:6px 0; font-size:13px; }
        th { background:var(--steel); color:#fff; text-align:left; padding:6px 8px; }
        td { padding:6px 8px; border-bottom:1px solid var(--line); vertical-align:top; }
        tr:nth-child(even) td { background:#F3EEDD; }
        .card table td { background:transparent !important; }
        .banner.done { background:var(--green); } /* 2026-12-13: MISSION COMPLETE */
        .banner { background:var(--red); color:#fff; text-align:center; font-weight:700; font-size:12px; padding:4px; margin:22px 0 10px; letter-spacing:.05em; }
        .badge { display:inline-block; color:#fff; font-weight:700; font-size:11px; padding:2px 8px; border-radius:2px; }
        .small { color:var(--grey); font-size:12px; }
        /* 2026-12-24 (George): the mission settings -- a group box per setting */
        .grp { border:1px solid #CDBF9F; border-radius:3px; margin:8px 0 12px; padding:6px 14px 10px; font-size:13px; }
        .grp legend { color:var(--steel); font-weight:700; padding:0 6px; }
        .grp > div { margin-top:6px; } .grp label { margin-right:10px; }
        /* 2026-12-26 (George): a completed mission -- every setting in one disabled fieldset, greyed once (not box by box) */
        .frozen { border:0; margin:0; padding:0; min-width:0; } .frozen:disabled { opacity:.5; } .frozen .grp, .frozen .wing2 { opacity:1 !important; }
        .grp:disabled { opacity:.5; } .lasernote { font-weight:400; }
        .laserok { color:var(--red); font-size:12px; }
        /* 2026-12-25 (George): the Fly button, and the next flight under every page's header */
        .flybox { margin:4px 0 12px; } .flymsg { color:var(--red); font-weight:600; font-size:13px; margin-top:6px; white-space:pre-line; }
        .flybtn { background:var(--green); color:#fff; border:0; border-radius:3px; padding:8px 28px; margin-right:10px; font:700 15px "Segoe UI",Arial,sans-serif; cursor:pointer; }
        .flybtn:hover { filter:brightness(1.12); } .flybtn.on { background:var(--navy); cursor:default; filter:none; } .flybtn.bad { background:var(--red); cursor:default; filter:none; }
        .nextbar { background:var(--palesand); color:var(--navy); border-bottom:1px solid var(--sand); padding:6px 28px; font-size:13px; font-weight:600; }
        .zoom { position:relative; overflow:hidden; border:1px solid var(--line); }
        .zin { position:relative; transform-origin:0 0; transition:transform .12s; }
        /* 2026-12-12 (George): a SMALL arrow over the maps (15x20 px, drawn here -- Windows' own crosshair / magnifier /
           hand follow the system cursor size and were big, hiding the markers); the grabbing hand only while dragging */
        .zoom, .zoom.zoomed { cursor:url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='15' height='20' viewBox='0 0 12 16'%3E%3Cpath d='M1 1v12l3-3 2.5 5 1.6-.8L5.6 9.5H10z' fill='%23000' stroke='%23fff' stroke-width='1'/%3E%3C/svg%3E") 1 1, default; user-select:none; } .zoom.dragging { cursor:grabbing; }
        .mk { position:absolute; width:0; height:0; transform-origin:0 0; }
        .mk i { position:absolute; left:-5px; top:-5px; width:10px; height:10px; border-radius:50%; border:2px solid #fff; box-shadow:0 0 2px #000; }
        .mk.t i { left:-7px; top:-7px; width:14px; height:14px; border-radius:0; transform:rotate(45deg); background:var(--sand); border-color:var(--navy); }
        .mk.r i { background:var(--red); } .mk.b i { background:#1F5AAA; } .mk.n i { background:#6E6E6E; }
        .mk span { position:absolute; left:10px; top:-8px; white-space:nowrap; font-size:10px; font-weight:600; color:#fff;
                   background:rgba(20,35,58,.82); padding:1px 4px; border-radius:2px; }
        .mk.t span { background:rgba(120,90,10,.9); }
        .mk.s i { background:var(--green); } .mk.e i { background:#111; }
        .mk.f i { left:-6px; top:-6px; width:12px; height:12px; border-radius:2px; background:var(--sand); border-color:var(--navy); }
        .mk.a i { left:-4px; top:-4px; width:8px; height:8px; background:#E07B00; border-width:1px; }
        .ovl { position:absolute; left:0; top:0; width:100%; height:100%; pointer-events:none; overflow:visible; }
        .ovl * { vector-effect:non-scaling-stroke; }
        .ovl .ln { fill:none; stroke-width:3; stroke-linejoin:round; stroke-linecap:round; }
        .ovl .ln.road { stroke:#7A3E00; } .ovl .ln.rail { stroke:#222; stroke-dasharray:8 4; } .ovl .ln.air { stroke:#1F5AAA; stroke-dasharray:10 6; }
        .ovl .rg { stroke-width:2; } .ovl .rg.sr { stroke:var(--red); fill:rgba(163,38,42,.10); }
        .ovl .rg.sb { stroke:#1F5AAA; fill:rgba(31,90,170,.10); } .ovl .rg.ra { stroke:var(--amber); fill:rgba(199,124,2,.08); stroke-dasharray:6 4; }
        .ovl .ar { stroke-width:2; } .ovl .ar.rz { stroke:var(--red); fill:rgba(163,38,42,.18); } .ovl .ar.pz { stroke:var(--amber); fill:rgba(199,124,2,.12); }
        .key { display:inline-block; width:22px; height:0; border-top:3px solid; vertical-align:middle; margin:0 4px 0 10px; }
        .key.k-road { border-color:#7A3E00; } .key.k-rail { border-color:#222; border-top-style:dashed; }
        .key.k-air { border-color:#1F5AAA; border-top-style:dashed; } .key.k-sam, .key.k-rz { border-color:var(--red); }
        .key.k-area { border-color:var(--amber); border-top-style:dashed; } .key.k-pz { border-color:var(--amber); }
        /* badge colours (Badge(text, "--red") -> class c-red) */
        .c-red { background:var(--red); } .c-amber { background:var(--amber); } .c-green { background:var(--green); }
        .c-steel { background:var(--steel); } .c-grey { background:var(--grey); } .c-navy { background:var(--navy); }
        .c-quiet { background:var(--quiet); color:#1D232B; }
        .nolab .mk span { display:none; }
        .mk span.hv { display:none; white-space:pre; width:max-content; line-height:1.3; } /* 2026-12-12: a target's name -- on hover
           only; pre + max-content: breaks only where the text does (its marker is 0 px wide, so it would wrap every word) */
        .mk:hover { z-index:20; } .mk:hover span.hv, .nolab .mk:hover span.hv { display:block; }
        .zoombar { display:flex; align-items:center; gap:8px; font-size:12px; color:var(--grey); margin-top:4px; }
        .zoombar input { flex:1; }
        /* 2026-12-09 (George): the sheet GROWS with the window (up to 1680 px), and the side columns keep a sensible
           minimum -- so "23 NM / 013°" sits on one line once there is room; one column below 1000 px */
        main { max-width:1680px; width:calc(100% - 60px); box-sizing:border-box; }
        .fig { grid-template-columns:minmax(0,1.45fr) minmax(340px,1fr); }
        .fig.flip { grid-template-columns:minmax(340px,1fr) minmax(0,1.45fr); }
        .cols { grid-template-columns:minmax(0,1.7fr) minmax(300px,1fr); }
        .fig table td:nth-child(2), .badge, .pos { white-space:nowrap; }
        @media (max-width:1000px) {
            main { width:calc(100% - 20px); padding-left:16px; padding-right:16px; }
            .fig, .fig.flip, .cols { grid-template-columns:1fr; }
            .fig.flip .img { order:0; }
        }
        """;

    /// <summary>2026-12-08: bump when the chapter HTML changes (every chapter is then rebuilt).</summary>
    // 2: breadcrumb instead of "CHAPTER n"; 3: wheel / click zoom + drag on the overview map; 4: positions DD + DMS + DDM;
    // 5: fixed-target missions say "Targets", not "possible sites"
    // 6: the mission map -- routes, zones and threat rings over the overview, a route / threat table
    // 7: the "briefing folder" look -- a manila sheet on a dark desk, EXERCISE bands, each section a panel
    // 8: the look lives in ONE shared book.css (+ book.js) beside the book; pages only link it
    public int Version => 27; // 2026-12-26: 27 = a completed mission's settings frozen, Ready to Fly + check mark, only while valid; 2026-12-25: 26 = CODE ERROR, by the picked loadout's weapons; 25 = its texts (Select for next flight / Fly + check mark); 24 = the Fly button; 2026-12-19: 23 = the MISSION BRIEFING label; 2026-12-17: 22 = "Loadout" (not "Slot") in the Slots table; 2026-12-16: 21 = one area picture for many-site missions, 20 = Campaign book (2.0.0)
    // (was) 19; // 2026-12-13: 19 = no "fly next" on a completed mission, 18 = Status per place + MISSION COMPLETE, 17 = Status panel (milestones)
    // (was) 16; // 2026-12-12: 16 = slot radio buttons (fly next), 15 = the site figures zoom // 2026-12-12: 9 = weapons one per line, 10/11/12 = map targets: name on hover only (a new number rewrites every chapter)

    /// <summary>2026-12-09 (George): the whole look -- screen, then the print / PDF rules -- written ONCE as book.css next to
    /// the book (BookBuilder); every page links it. Changing the look = this file, no chapter rebuild.</summary>
    public string Stylesheet => "/* DynamicTheatre Mission Book -- book.css (written by the app; every page links it) */\n" +
                                Css + "\n@page { size: Letter; margin: 12mm 11mm 14mm 11mm; }\n@media print {\n" + PrintCss + "\n}\n";
    /// <summary>The pages' script (map zoom / pan, labels, "n min ago") as book.js.</summary>
    public string Script => "/* DynamicTheatre Mission Book -- book.js (written by the app) */\n" + Js;

    public string RenderChapter(MissionCatalog catalog, MissionEntry m, int number, IReadOnlyDictionary<SiteEntry, string> imagePaths,
        OverviewMap? overview, BookNav nav)
    {
        var sb = new StringBuilder();
        Head(sb, m.Name, "../"); // (a chapter is one folder down: Missions\)
        sb.Append("<header class='top'><span>DYNAMICTHEATRE &bull; ").Append(E(catalog.Map.ToUpperInvariant())).Append(" MISSION BOOK</span>");
        Nav(sb, nav);
        sb.Append("</header><main>");
        Chapter(sb, m, nav.ContentsHref, imagePaths, overview);
        sb.Append("<div class='navfoot'>");
        Nav(sb, nav);
        sb.Append("</div><p class='small'>").Append(E(EsriSatelliteImageService.Credit)).Append(". ").Append(E(EsriOverviewMapService.Credit))
          .Append(". Real-world imagery: the DCS map matches the layout broadly, not object for object.</p></main></body></html>");
        return sb.ToString();
    }

    private static void Cover(StringBuilder sb, MissionCatalog catalog, string? coverImage)
    {
        sb.Append("<section class='cover'><div><div class='kick'>DYNAMICTHEATRE &bull; DCS WORLD</div>")
          .Append("<h1>").Append(E(catalog.Map)).Append("<br>Mission Book</h1>")
          .Append("<div class='sub'>How to get each mission &bull; Intelligence briefings &bull; Target imagery</div>")
          .Append("<div class='stamp'>EXERCISE</div><p class='sub'>").Append(catalog.Missions.Count)
          .Append(" missions &bull; catalog exported ").Append(E(catalog.Exported))
          .Append(" &bull; printed ").Append(E(DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))) // 2026-12-11
          .Append("</p></div><div>");
        if (coverImage != null) sb.Append("<img src='").Append(E(coverImage)).Append("'>");
        sb.Append("</div></section>");
    }

    /// <summary>2026-12-08: print-only layout -- no navigation / zoom controls, a chapter per new page, pictures kept
    /// whole with their captions, the colours printed.</summary>
    // 2026-12-09: TWO print looks -- PLAIN (default: white paper, ink-friendly) and COLOUR (body.print-color: the book's
    // manila sheet, panels and an EXERCISE band on every chapter -- the folder look without the desk)
    private const string PrintCss = """
        html { -webkit-print-color-adjust:exact; print-color-adjust:exact; }
        body { font-size:12px; background:#FFFFFF !important; }
        header.top, nav.bk, .navfoot, .zoombar, .fly { display:none !important; }
        main { max-width:none; width:auto; padding:0 4px; margin:0; border:none; box-shadow:none; }
        main::before, main::after { display:none; }
        body:not(.print-color) main, body:not(.print-color) .panel { background:#FFFFFF !important; }
        body:not(.print-color) .panel { border:none; border-left:3px solid #8C6D2E; padding:2px 10px 8px; margin:10px 0; }
        body.print-color main { background:#F4EFE2; padding:0 8px 6px; }
        body.print-color .chap::before, body.print-color .toc-page::before {
            content:"EXERCISE \00a0\2022\00a0 EXERCISE \00a0\2022\00a0 EXERCISE"; display:block; margin:0 -8px 8px;
            background:#B5121B; color:#FFE9A8; text-align:center; font-weight:800; letter-spacing:.35em; font-size:11px; padding:4px 0; }
        .cover { min-height:96vh; padding:48px 36px; grid-template-columns:1fr 300px; }
        .toc-page { break-before:page; }
        .chap { break-before:page; }
        .fig, .ovw, .card, .note, tr { break-inside:avoid; }
        h2, h3, .kick, .banner { break-after:avoid; }
        .crumb a, table.toc a { color:var(--steel); }
        """;

    public string RenderPrint(MissionCatalog catalog, IReadOnlyDictionary<SiteEntry, string> imagePaths,
        IReadOnlyDictionary<MissionEntry, OverviewMap> overviews, string? coverImage, bool colour = false)
    {
        var sb = new StringBuilder();
        Head(sb, "Mission Book", "", colour ? "print-color" : "print-plain"); // (book.css @media print: plain or colour)
        Cover(sb, catalog, coverImage);
        sb.Append("<main><section class='toc-page' id='contents'><div class='kick'>CONTENTS</div><h2>Missions</h2>");
        var all = catalog.Missions;
        foreach (var g in all.Select((m, k) => (m, k)).GroupBy(x => TypeOf(x.m)))
        {
            sb.Append("<h3 id='").Append(Slug(g.Key)).Append("'>").Append(E(g.Key)).Append("</h3><table class='toc'><tr><th>Mission</th><th>Sites</th></tr>");
            foreach (var (m, k) in g)
                sb.Append("<tr><td><a href='#m").Append(k + 1).Append("'>").Append(E(m.Name)).Append("</a></td><td>")
                  .Append(m.Sites.Count == 0 ? "&mdash;" : m.Sites.Count.ToString(CultureInfo.InvariantCulture)).Append("</td></tr>");
            sb.Append("</table>");
        }
        sb.Append("</section>");
        for (int k = 0; k < all.Count; k++)
        {
            sb.Append("<section class='chap' id='m").Append(k + 1).Append("'>");
            overviews.TryGetValue(all[k], out var ov);
            Chapter(sb, all[k], "#contents", imagePaths, ov);
            sb.Append("</section>");
        }
        sb.Append("<p class='small'>").Append(E(EsriSatelliteImageService.Credit)).Append(". ").Append(E(EsriOverviewMapService.Credit))
          .Append(". Real-world imagery: the DCS map matches the layout broadly, not object for object.</p></main></body></html>");
        return sb.ToString();
    }

    private static void Nav(StringBuilder sb, BookNav nav)
    {
        sb.Append("<nav class='bk'><a href='").Append(E(nav.ContentsHref)).Append("'>&#9776; Contents</a>");
        if (nav.PrevHref != null) sb.Append("<a href='").Append(E(nav.PrevHref)).Append("'>&larr; ").Append(E(nav.PrevName)).Append("</a>");
        if (nav.NextHref != null) sb.Append("<a href='").Append(E(nav.NextHref)).Append("'>").Append(E(nav.NextName)).Append(" &rarr;</a>");
        sb.Append("</nav>");
    }

    /// <summary>2026-12-13 (George): the CAMPAIGN book's contents -- stage by stage (DONE / CURRENT / AHEAD), each stage's
    /// missions in step order (a step of 2+: any order), NEXT on the stage's first mission not won.</summary>
    private static void CampaignContents(StringBuilder sb, MissionCatalog catalog, IReadOnlyList<BookChapterRef> chapters)
    {
        var byName = chapters.GroupBy(c => c.Mission.Name).ToDictionary(g => g.Key, g => g.First());
        sb.Append("<p class='small'>The campaign <b>").Append(E(catalog.Campaign)).Append("</b>, stage by stage, as Theatre.lua orders it " +
            "(read-only). Progress: ").Append(E(catalog.ProgressFrom)).Append(".</p>");
        foreach (var st in catalog.Stages)
        {
            string state = st.State == "Done" ? Badge("DONE", "--green") : st.State == "Current" ? Badge("CURRENT", "--amber") : Badge("AHEAD", "--quiet");
            sb.Append("<section class='panel'><h3 id='stage-").Append(st.Number).Append("'>Stage ").Append(st.Number).Append(": ").Append(E(st.Name))
              .Append(" <span class='small'>(").Append(E(st.Victory == "Capture" ? "capture the airbase" : "win its missions")).Append(")</span> ")
              .Append(state).Append("</h3><table class='toc'><tr><th>Step</th><th>Mission</th><th>Sites</th><th>Updated</th></tr>");
            for (int k = 0; k < st.Steps.Count; k++)
                foreach (var name in st.Steps[k])
                {
                    sb.Append("<tr><td>").Append(k + 1).Append(st.Steps[k].Count > 1 ? " <span class='small'>(any order)</span>" : "").Append("</td><td>");
                    if (byName.TryGetValue(name, out var c) && c.Href != null)
                        sb.Append("<a href='").Append(E(c.Href)).Append("'>").Append(E(name)).Append("</a>");
                    else sb.Append(E(name)).Append(" <span class='small'>(no chapter)</span>");
                    if (c != null && StatusBadge(c.Mission) is { } sbg) sb.Append(' ').Append(sbg);
                    if (st.Next == name) sb.Append(' ').Append(Badge("NEXT", "--amber"));
                    sb.Append("</td><td>").Append(c == null || c.Mission.Sites.Count == 0 ? "&mdash;" : c.Mission.Sites.Count.ToString(CultureInfo.InvariantCulture))
                      .Append("</td><td class='small'>").Append(E(c?.Built ?? "")).Append(c != null && c.Changed && !OriginalIssue
                        ? " <span title='" + E(c.Why.Length > 0 ? "Changed: " + c.Why : "Rewritten") + "'>" + Badge("UPDATED", "--amber") + "</span>" : "")
                      .Append("</td></tr>");
                }
            sb.Append("</table></section>");
        }
    }

    public string RenderMaster(MissionCatalog catalog, IReadOnlyList<BookChapterRef> chapters, string? coverImage)
    {
        var sb = new StringBuilder();
        Head(sb, "Mission Book");
        sb.Append("<header class='top'><span>DYNAMICTHEATRE &bull; ").Append(E(catalog.Map.ToUpperInvariant())).Append(" MISSION BOOK</span></header>");
        Cover(sb, catalog, coverImage);
        sb.Append("<main><div class='kick'>CONTENTS</div><h2>").Append(CampaignBook ? "Campaign: " + E(catalog.Campaign) : "Missions").Append("</h2>");
        int changed = OriginalIssue ? 0 : chapters.Count(c => c.Changed); // 2026-12-13: the Original Issue has no UPDATED marks
        if (changed > 0) sb.Append("<p class='small'>").Append(Badge("UPDATED", "--amber")).Append(" ").Append(changed).Append(" chapter")
                           .Append(changed == 1 ? "" : "s").Append(" written by the last build.</p>");
        if (CampaignBook && catalog.Stages.Count > 0) CampaignContents(sb, catalog, chapters); // 2026-12-13
        else foreach (var g in chapters.GroupBy(c => TypeOf(c.Mission)))
        {
            sb.Append("<section class='panel'><h3 id='").Append(Slug(g.Key)).Append("'>").Append(E(g.Key)).Append("</h3><table class='toc'><tr><th>Mission</th><th>Sites</th><th>Updated</th></tr>");
            foreach (var c in g)
            {
                sb.Append("<tr><td>");
                if (c.Href != null) sb.Append("<a href='").Append(E(c.Href)).Append("'>").Append(E(c.Mission.Name)).Append("</a>");
                else sb.Append(E(c.Mission.Name)).Append(" <span class='small'>(not built yet)</span>");
                if (StatusBadge(c.Mission) is { } sbg) sb.Append(' ').Append(sbg); // 2026-12-13 (was wrongly between if / else: the name twice)
                sb.Append("</td><td>").Append(c.Mission.Sites.Count == 0 ? "&mdash;" : c.Mission.Sites.Count.ToString(CultureInfo.InvariantCulture))
                  .Append("</td><td class='small'>").Append(E(c.Built)).Append(c.Changed && !OriginalIssue ? " <span title='" + E(c.Why.Length > 0 ? "Changed: " + c.Why : "Rewritten") + "'>" + Badge("UPDATED", "--amber") + "</span>" : "").Append("</td></tr>");
            }
            sb.Append("</table></section>");
        }
        sb.Append("<p class='small'>").Append(E(EsriSatelliteImageService.Credit)).Append(". ").Append(E(EsriOverviewMapService.Credit))
          .Append(".</p></main></body></html>");
        return sb.ToString();
    }

    /// <summary>The contents heading a mission is listed under (its Type).</summary>
    private static string TypeOf(MissionEntry m) => string.IsNullOrWhiteSpace(m.Type) ? "Other" : m.Type;

    /// <summary>An anchor id for a contents heading: "Site Strike" -> "type-site-strike".</summary>
    private static string Slug(string s) =>
        "type-" + string.Join("-", new string(s.ToLowerInvariant().Select(ch => char.IsLetterOrDigit(ch) ? ch : ' ').ToArray())
                                       .Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static void Chapter(StringBuilder sb, MissionEntry m, string contentsHref, IReadOnlyDictionary<SiteEntry, string> imagePaths,
        OverviewMap? ov)
    {
        var inv = CultureInfo.InvariantCulture;
        // 2026-12-08: breadcrumb -- Missions (the contents) / its type (that heading in the contents) / this mission
        string typeHref = (contentsHref.StartsWith('#') ? "" : contentsHref) + "#" + Slug(TypeOf(m)); // (the print page: in-page)
        sb.Append("<div class='crumb'><a href='").Append(E(contentsHref)).Append("'>Missions</a> / <a href='").Append(E(typeHref))
          .Append("'>").Append(E(TypeOf(m))).Append("</a> / <b>").Append(E(m.Name)).Append("</b></div>")
          .Append("<div class='kick'>MISSION BRIEFING</div>") // 2026-12-19 (George): what this page is
          .Append("<h2>").Append(E(m.Name)).Append("</h2>");
        StatusPanel(sb, m); // 2026-12-13
        sb.Append("<section class='panel'><div class='cols'><div>");
        sb.Append("<p>").Append(E(string.IsNullOrWhiteSpace(m.Book?.Situation) ? m.Briefing : m.Book!.Situation)).Append("</p>");
        bool complete = StatusOf(m).complete; // 2026-12-13 (George): a mission completely done -- no "fly this next"
        string? noFly = NoFly ? "" : NoFlyReason(m, Progress, Stages); // 2026-12-25 (George): null = the Fly button
        sb.Append("<h3>How to get this mission</h3><p>").Append(noFly == null ? "<span class='fly'>Press <b>Select for next flight</b> below before you take your slot in DCS.</span>" : "Slot one of the loadouts below.")
          .Append(" If another mission comes up: ")
          .Append("<b>F10 &rarr; Player mission &rarr; Select mission &rarr; ").Append(E(m.Name)).Append("</b>.</p>");
        sb.Append("</div><div class='card'><b class='t'>MISSION CARD</b><table>");
        Row(sb, "Type", m.Type); Row(sb, "Difficulty", m.Difficulty); Row(sb, m.SitePick ? "Sites" : "Targets", m.SitePick ? $"{m.Sites.Count} possible (one is picked)" : $"{m.Sites.Count} (fixed)");
        if (m.ThreatKinds.Count > 0) Row(sb, "Expect", string.Join(", ", m.ThreatKinds));
        if (m.Agent != null) Row(sb, "Support", $"Agent on the ground (check-in within {m.Agent.MenuNM.ToString(inv)} NM)");
        if (!string.IsNullOrWhiteSpace(m.Success)) Row(sb, "Success", m.Success);
        sb.Append("</table></div></div></section>");

        // 2026-12-24 (George): MISSION SETTINGS -- one section, a group box each: the wingman, the laser code, the loadouts.
        // Without choices (the original issue) only the loadouts are left.
        // 2026-12-26 (George): a COMPLETED mission shows them all as last remembered, in ONE disabled fieldset (was: only the
        // loadouts, each radio button disabled); no button. RULES.md 7.1: every control reports its change through mbSet1.
        // 2026-12-25 (George): the settings are only REMEMBERED (NextFlight.json Missions { "<map>": { "<mission>": { Loadout,
        // Wingman, TwoHarpoons, LaserCode, LaserBy, Choices } } }); ONLY the Fly button makes the mission the next flight.
        sb.Append("<section class='panel'><h3>Mission settings</h3>");
        if (!NoFly && noFly == null)
            sb.Append("<div class='flybox fly'><button type='button' class='flybtn' data-m='").Append(E(m.Name)).Append("' onclick='mbFly(this)'>Select for next flight</button> ")
              .Append("<span class='small'>Makes this your next flight. Set everything before you take your slot in DCS.</span>")
              .Append("<div class='flymsg' data-m='").Append(E(m.Name)).Append("'></div></div>");
        else if (!NoFly) sb.Append("<div class='fly small'>").Append(E(noFly)).Append("</div>");
        bool frozen = complete && !NoFly; // 2026-12-26
        if (frozen) sb.Append("<fieldset class='frozen' disabled>");
        if (!NoFly)
        {
            if (m.WingmanOk)
            {
                sb.Append("<fieldset class='grp wing fly'><legend>Wingman</legend><label><input type='checkbox' name='wing' data-m='").Append(E(m.Name))
                  .Append("' data-def='").Append(m.Wingman ? "1" : "0").Append("'").Append(m.Wingman ? " checked" : "")
                  .Append(" onchange='mbWing(this)'> An AI wingman flies with you</label>")
                  .Append("<div class='small'>Your #2, with the same aircraft and loadout. Give him targets with F10 &rarr; Other &rarr; Dynamic Theatre &rarr; Wingman, ")
                  .Append("or use the DCS Flight menu.</div>");
                // 2026-12-25 (George): only on a mission with a Harpoon loadout; off without the wingman or another loadout picked
                if (Weapons != null && m.SlotLoadouts.Any(l => l != null && Weapons.HasHarpoon(l)))
                    sb.Append("<div class='wing2'><label><input type='checkbox' name='wing2' data-m='").Append(E(m.Name))
                      .Append("' onchange='mbWing2(this)'> Two Harpoons per order</label> <span class='small'>He fires two at the ship you order, ")
                      .Append("then rejoins. Each picks its own target: keep the enemy nearer than our ships.</span></div>");
                sb.Append("</fieldset>");
            }
            foreach (var c in m.Choices) RadioGroup(sb, m.Name, c); // 2026-12-25 (George): the mission's own choices
            if (m.Laser)
                sb.Append("<fieldset class='grp laser fly' data-m='").Append(E(m.Name)).Append("'><legend>Laser code <span class='lasernote'></span></legend>")
                  .Append("<div><b>Code:</b> <label><input type='radio' name='laser' value='random' checked onchange='mbLaser(this.closest(\".laser\"))'> Random</label> ")
                  .Append("<label><input type='radio' name='laser' value='fixed' onchange='mbLaser(this.closest(\".laser\"))'> Fixed:</label> ")
                  .Append("<input class='lasercode' size='4' maxlength='4' value='1688' disabled oninput='mbLaser(this.closest(\".laser\"))'> ")
                  .Append("<span class='small'>Set on laser bombs at the spawn; a Maverick E's code is set in the cockpit.</span> ")
                  .Append("<span class='laserok'></span></div>")
                  .Append("<div><b>Given:</b> <label><input type='radio' name='laserby' value='Preflight' checked onchange='mbLaser(this.closest(\".laser\"))'> Preflight (in the briefing)</label> ")
                  .Append("<label><input type='radio' name='laserby' value='Radio' onchange='mbLaser(this.closest(\".laser\"))'> By the designator (radio)</label></div></fieldset>");
        }

        // 2026-12-12: each slot's aircraft and weapons (the catalog's Loadouts + Weapons.json); hover = pylon by pylon
        // 2026-12-25 (George): a radio button per loadout = the one REMEMBERED for this mission; the only loadout is picked already
        sb.Append("<fieldset class='grp'><legend>Loadouts</legend><table><tr>" + (NoFly ? "" : "<th class='fly'></th>") + "<th>Loadout</th><th>Aircraft</th><th>Weapons</th></tr>");
        for (int i = 0; i < m.Slots.Count; i++)
        {
            var lo = i < m.SlotLoadouts.Count ? m.SlotLoadouts[i] : null;
            // 2026-12-12: one weapon per line (DCS's names contain commas: "JDAM, 2000lb")
            string weapons = lo == null || Weapons == null ? "" : string.Join("<br>", Weapons.SummaryLines(lo).Select(E));
            string tip = lo == null || Weapons == null ? "" : string.Join("\n", Weapons.PylonLines(lo));
            sb.Append("<tr").Append(tip.Length > 0 ? " title='" + E(tip) + "'" : "").Append(">").Append(NoFly ? "" : "<td class='fly'><input type='radio' name='loadout' data-m='" + E(m.Name) + "' data-laser='" + (lo == null || Weapons == null || Weapons.HasLaserWeapon(lo) ? "1" : "0") // 2026-12-24
              + "' data-harpoon='" + (lo != null && Weapons != null && Weapons.HasHarpoon(lo) ? "1" : "0") // 2026-12-25
              + "' data-codes='" + (lo != null && Weapons != null ? Weapons.LaserDigits(lo) : WeaponsDb.DefaultLaserDigits) // 2026-12-25
              + "' data-s='" + E(m.Slots[i])
              + "' onchange='mbLoadout(this)'" + (m.Slots.Count == 1 ? " checked" : "") + "></td>").Append("<td>").Append(E(m.Slots[i]))
              .Append("</td><td>").Append(E(lo?.Aircraft ?? "")).Append("</td><td>").Append(weapons).Append("</td></tr>"); // (already encoded)
        }
        sb.Append(NoFly || complete ? "</table>"
            : "</table><div class='fly small'>Your settings are remembered for this mission. Only <b>Select for next flight</b> makes it your next flight; a change to the next flight waits for that button too.</div>");
        sb.Append(frozen ? "</fieldset></fieldset></section>" : "</fieldset></section>");

        if (m.Sites.Count > 0)
        {
            sb.Append("<div class='banner'>EXERCISE &bull; INTELLIGENCE BRIEFING &bull; ").Append(E(m.Name.ToUpperInvariant())).Append("</div>");
            // 2026-12-08: the TARGET AREA -- overview map beside the airfields near the sites
            var fields = AirfieldsOf(m);
            if (ov != null || fields.Count > 0)
            {
                sb.Append("<section class='panel'><h3>Target area</h3><div class='fig'><div class='img'>");
                if (ov != null)
                {
                    // 2026-12-08: a PLAIN map + the symbols / labels as page elements on top: small, and the SAME size at
                    // any zoom (each is counter-scaled); a Labels switch hides the names
                    sb.Append("<div class='ovw' data-km='").Append(ov.WidthKm.ToString("0", inv)).Append("'><div class='zoom'><div class='zin'><img src='")
                      .Append(E(ov.ImagePath)).Append("'>");
                    Overlay(sb, ov, m.Map); // 2026-12-09: routes, zones, threat rings
                    foreach (var pm in ov.Markers.OrderBy(pm => pm.Marker.Kind == MarkerKind.Target ? 1 : 0))
                        sb.Append("<div class='mk ").Append(pm.Marker.Kind switch
                          {
                              MarkerKind.Target => "t", MarkerKind.Red => "r", MarkerKind.Blue => "b", MarkerKind.Start => "s",
                              MarkerKind.End => "e", MarkerKind.Feature => "f", MarkerKind.Aaa => "a", _ => "n",
                          })
                          .Append("' style='left:").Append((pm.X * 100).ToString("0.###", inv)).Append("%;top:").Append((pm.Y * 100).ToString("0.###", inv))
                          // 2026-12-12 (George): a TARGET shows no label on the map -- its name pops up on hover, on lines (a
                          // page element, not the browser's tooltip: that one failed on a zoomed map); the others keep labels
                          .Append("%'><i></i>").Append(pm.Marker.Kind == MarkerKind.Target
                              ? "<span class='hv'>" + E(HoverText(pm.Marker.Label)) + "</span>"
                              : "<span>" + E(pm.Marker.Label) + "</span>").Append("</div>");
                    sb.Append("</div></div><div class='zoombar'>Zoom <input type='range' min='1' max='4' step='0.25' value='1' oninput='mbZoom(this)'>")
                      .Append("<span class='zt'>1x &mdash; ").Append(ov.WidthKm.ToString("0", inv)).Append(" km across</span>")
                      .Append("<label><input type='checkbox' checked onchange='mbLabels(this)'> Labels</label></div>")
                      .Append("<div class='small'>Wheel or click to zoom in at the pointer, right-click to zoom out, drag to move.</div></div>");
                }
                if (ov != null)
                {
                    sb.Append("<div class='cap'><b>Overview</b> &mdash; gold diamond: target area")
                      .Append(m.Sites.Count > 1 ? "s" : "").Append("; circles: airfields by side (red, blue, grey neutral) when the catalog was exported.");
                    Legend(sb, m.Map);
                    sb.Append("</div>");
                }
                sb.Append("</div><div><div class='kick'>AIRFIELDS WITHIN 100 NM</div><table><tr><th>Airfield</th><th>From target</th><th>Side*</th><th>Flies</th></tr>");
                foreach (var a in fields)
                    sb.Append("<tr><td>").Append(E(a.Name)).Append("</td><td>").Append(a.DistNM.ToString("0", inv)).Append(" NM / ")
                      .Append(a.BearingDeg.ToString("000", inv)).Append("&deg;</td><td>")
                      .Append(Badge(a.Side.ToUpperInvariant(), a.Side == "red" ? "--red" : a.Side == "blue" ? "--steel" : "--grey"))
                      .Append("</td><td>").Append(E(string.Join(", ", a.Roles))).Append("</td></tr>");
                sb.Append("</table><p class='small'>* Owner when the catalog was exported; airfields can change hands. Today's owners and ")
                  .Append("closures are in the Intel Update.</p></div></div></section>");
            }
            MapTables(sb, m); // 2026-12-09: routes and the threats near the target
            sb.Append("<section class='panel'><h3>").Append(m.SitePick ? "Possible target areas" : "Targets").Append("</h3>");
            // 2026-12-12: no picture per place -- say why, and where the real one comes from
            if (m.Places == "Area")
                sb.Append("<div class='note'><b>Intelligence is incomplete.</b> The target will be in ONE of these ").Append(m.Sites.Count)
                  .Append(" areas (marked on the map above; their escape boxes outlined where known). Your Intel Update at mission time says which.</div>");
            else if (!m.PicturePerSite(MaxSiteMaps))
            {
                string what = m.Sites.Select(s => s.Label).FirstOrDefault(l => !string.IsNullOrWhiteSpace(l)) ?? "site";
                var regions = m.Sites.Select(s => s.Region).Where(r => !string.IsNullOrWhiteSpace(r)).Distinct().ToList();
                sb.Append("<div class='note'><b>").Append(m.Sites.Count).Append(" possible targets</b> (").Append(E(what)).Append(regions.Count > 0 ? "s in " + E(string.Join(", ", regions)) : "s")
                  .Append(") &mdash; too many for a picture each: the map above marks them all. Your Intel Update at mission time shows the one picked, with its picture.</div>");
            }
            sb.Append("<table><tr><th>#</th><th>")
              .Append(m.SitePick ? "Site" : "Target").Append("</th><th>Position</th><th>What</th></tr>");
            int i = 0;
            foreach (var s in m.Sites)
                sb.Append("<tr><td>").Append(++i).Append("</td><td>").Append(E(s.Name)).Append("</td><td>")
                  .Append(Pos(s.Lat, s.Lon)).Append("</td><td>")
                  .Append(E(s.Label)).Append("</td></tr>");
            sb.Append("</table>");
            i = 0;
            foreach (var s in m.Sites)
            {
                i++;
                if (!imagePaths.TryGetValue(s, out var img)) continue;
                // 2026-12-12 (George): the figure zooms / pans like the overview map (wheel, click, right-click, drag)
                sb.Append("<div class='fig").Append(i % 2 == 0 ? " flip" : "").Append("'><div class='img'><div class='ovw' data-km='")
                  .Append((2 * s.RadiusKm).ToString("0.#", inv)).Append("'><div class='zoom'><div class='zin'><img src='").Append(E(img))
                  .Append("'></div></div><div class='cap'><b>Figure ").Append(i).Append("</b> &mdash; ").Append(E(s.Name))
                  .Append(". <span class='zt'>").Append((2 * s.RadiusKm).ToString("0.#", inv)).Append(" km across</span>, north up. Red ring: site centre. ")
                  .Append("Wheel or click to zoom, right-click out, drag to move.</div></div></div>")
                  .Append("<div><div class='kick'>FIGURE ").Append(i).Append("</div><h3>").Append(E(s.Name)).Append("</h3><table>");
                RowHtml(sb, "Position", Pos(s.Lat, s.Lon));
                Row(sb, "What", s.Label); Row(sb, "Radius", $"{s.RadiusKm.ToString("0.#", inv)} km");
                sb.Append("</table>");
                if (!string.IsNullOrWhiteSpace(s.Notes)) sb.Append("<div class='note'><b>Analyst notes</b><br>").Append(E(s.Notes)).Append("</div>");
                sb.Append("</div></div>");
            }
            // 2026-12-16 (George): too many sites for a picture each (a High-Rise city) -> ONE picture of the whole area
            if (m.AreaSiteMade is { } area && imagePaths.TryGetValue(area, out var areaImg))
                sb.Append("<div class='fig'><div class='img'><div class='ovw' data-km='").Append((2 * area.RadiusKm).ToString("0.#", inv))
                  .Append("'><div class='zoom'><div class='zin'><img src='").Append(E(areaImg)).Append("'></div></div><div class='cap'><b>Figure</b> &mdash; ")
                  .Append(E(area.Name)).Append(". <span class='zt'>").Append((2 * area.RadiusKm).ToString("0.#", inv))
                  .Append(" km across</span>, north up. Red ring: the centre of the places. Wheel or click to zoom, right-click out, drag to move.</div></div></div>")
                  .Append("<div><div class='kick'>THE AREA</div><h3>").Append(E(m.Sites.Count.ToString(inv))).Append(" possible places</h3><p class='small'>")
                  .Append("Too many to show one by one: the target-area map above marks each (hover for its name). The one picked is named in the briefing.</p></div></div>");
            sb.Append("</section>");
        }
        if (!string.IsNullOrWhiteSpace(m.Book?.Notes))
            sb.Append("<div class='note'><b>Notes</b><br>").Append(E(m.Book!.Notes)).Append("</div>");
    }

    public string RenderBattlefield(MissionCatalog catalog, IReadOnlyList<Battlefield.MissionStatus> rows, string saved, ThreatSnapshot? threats)
    {
        var sb = new StringBuilder();
        Head(sb, "Battlefield");
        sb.Append("<header class='top'>DYNAMICTHEATRE &bull; ").Append(E(catalog.Map.ToUpperInvariant())).Append(" &bull; BATTLEFIELD</header><main>");
        // 2026-12-19 (George): the MODE, not the save's campaign name -- Missions mode saves under Theatre.lua's campaign
        // ("Gulf-2", also a campaign's name: it read like Campaign mode)
        string heading = catalog.Mode switch
        {
            "Campaign" => "Campaign: " + catalog.Campaign,
            "Practice" => "Practice mode (nothing saved)",
            _ => "Missions mode",
        };
        sb.Append("<div class='kick'>STATE OF THE BATTLEFIELD</div><h2>").Append(E(heading)).Append("</h2>");
        int inProg = rows.Count(r => r.Progress == Battlefield.MissionProgress.InProgress), won = rows.Count(r => r.Progress == Battlefield.MissionProgress.Won);
        sb.Append("<div class='cols'><div><p>").Append(rows.Count).Append(" missions: <b>").Append(inProg).Append(" in progress</b>, ")
          .Append(rows.Count - inProg - won).Append(" available, ").Append(won).Append(" won. <b>Do first</b> is what the briefing would ")
          .Append("tell you: SEAD when SAMs cover the target, an escort when interceptors do. Choose in DCS with <b>F10 &rarr; Player mission ")
          .Append("&rarr; Select mission</b>.</p></div><div class='card'><b class='t'>AS OF</b><table>");
        AsOf(sb, threats?.Written ?? "", threats?.GameTime ?? "", saved,
             threats?.Active is { } act ? act.Mission : "", threats?.Active != null && threats.InSortie);
        sb.Append("</table></div></div>");
        sb.Append("<table><tr><th>Mission</th><th>Status</th><th>Target area</th><th>Covered by</th><th>Do first</th><th>Good news</th></tr>");
        foreach (var r in rows)
        {
            string status = r.Progress switch
            {
                Battlefield.MissionProgress.InProgress => Badge("IN PROGRESS", "--amber"),
                Battlefield.MissionProgress.Won => Badge("WON", "--green"),
                _ => Badge("AVAILABLE", "--steel"),
            };
            var cover = new List<string>();
            cover.AddRange(r.SamsCovering.Select(s => "SAM: " + s));
            cover.AddRange(r.InterceptorsCovering.Select(s => "Fighters: " + s));
            cover.AddRange(r.AaaNear.Select(s => "AAA: " + s));
            string name = ChapterHrefs != null && ChapterHrefs.TryGetValue(r.Mission.Name, out var href)
                ? "<a href='" + E(href) + "'>" + E(r.Mission.Name) + "</a>" : E(r.Mission.Name); // 2026-12-19: -> its briefing
            sb.Append("<tr><td><b>").Append(name).Append("</b><br><span class='small'>").Append(E(r.Mission.Type)).Append("</span></td><td>")
              .Append(r.FlyingNow ? Badge("FLYING NOW", "--red") + "<br>" : "").Append(status).Append(string.IsNullOrEmpty(r.Detail) ? "" : "<br><span class='small'>" + E(r.Detail) + "</span>").Append("</td><td>")
              .Append(E(r.Area)).Append("</td><td>")
              .Append(!r.HasPosition ? "<span class='small'>position known only in the mission</span>" : cover.Count == 0 ? "&mdash;" : string.Join("<br>", cover.Select(E)))
              .Append("</td><td>").Append(r.DoFirst switch { "SEAD" => Badge("SEAD", "--red"), "Escort" => Badge("ESCORT", "--amber"), _ => "" })
              .Append("</td><td class='small'>").Append(string.Join("<br>", r.Down.Select(E))).Append("</td></tr>");
        }
        sb.Append("</table></main></body></html>");
        return sb.ToString();
    }

    /// <summary>
    /// 2026-12-09: the mission map's lines, areas and rings as one SVG over the overview image (0..1000 both ways, the
    /// image's own projection). Strokes keep their width at any zoom (non-scaling); the markers stay on top.
    /// </summary>
    private static void Overlay(StringBuilder sb, OverviewMap ov, MissionMap? map)
    {
        if (map is null || (map.Lines.Count == 0 && map.Areas.Count == 0 && map.Rings.Count == 0)) return;
        var inv = CultureInfo.InvariantCulture;
        string Pt(double lat, double lon)
        {
            var (x, y) = ov.Project(lat, lon);
            return (x * 1000).ToString("0.#", inv) + "," + (y * 1000).ToString("0.#", inv);
        }
        sb.Append("<svg class='ovl' viewBox='0 0 1000 1000' preserveAspectRatio='none'>");
        foreach (var a in map.Areas.Where(a => a.Pts.Count >= 3))
            sb.Append("<polygon class='ar ").Append(a.Kind == "restricted" ? "rz" : "pz").Append("' points='")
              .Append(string.Join(" ", a.Pts.Select(q => Pt(q.Lat, q.Lon)))).Append("'><title>").Append(E(a.Name)).Append("</title></polygon>");
        foreach (var r in map.Rings.Where(r => r.RadiusNM > 0))
        {
            var (x, y) = ov.Project(r.Lat, r.Lon);
            double rr = ov.KmToFraction(r.RadiusNM * 1.852, r.Lat) * 1000;
            string cls = r.Kind == "sam" ? (r.Side == "blue" ? "rg sb" : "rg sr") : "rg ra";
            sb.Append("<circle class='").Append(cls).Append("' cx='").Append((x * 1000).ToString("0.#", inv)).Append("' cy='")
              .Append((y * 1000).ToString("0.#", inv)).Append("' r='").Append(rr.ToString("0.#", inv)).Append("'><title>")
              .Append(E($"{r.Name} -- {r.RadiusNM.ToString("0.#", inv)} NM")).Append("</title></circle>");
        }
        foreach (var l in map.Lines.Where(l => l.Pts.Count >= 2))
            sb.Append("<polyline class='ln ").Append(E(l.Kind)).Append("' points='")
              .Append(string.Join(" ", l.Pts.Select(q => Pt(q.Lat, q.Lon)))).Append("'><title>").Append(E(l.Name)).Append("</title></polyline>");
        sb.Append("</svg>");
    }

    /// <summary>2026-12-09: a key for what this map shows (only the kinds it has).</summary>
    private static void Legend(StringBuilder sb, MissionMap? map)
    {
        if (map is null) return;
        var parts = new List<string>();
        void Line(string kind, string text) { if (map.Lines.Any(l => l.Kind == kind)) parts.Add($"<span class='key k-{kind}'></span>{text}"); }
        Line("road", "road route");
        Line("rail", "rail route");
        Line("air", "air track");
        if (map.Points.Any(p => p.Kind == "start")) parts.Add("green dot: start");
        if (map.Points.Any(p => p.Kind == "end")) parts.Add("black dot: destination");
        if (map.Points.Any(p => p.Kind is "bridge" or "port" or "orbit" or "area")) parts.Add("gold square: " +
            string.Join(", ", map.Points.Where(p => p.Kind is "bridge" or "port" or "orbit" or "area").Select(p => p.Kind).Distinct()));
        if (map.Rings.Any(r => r.Kind == "sam")) parts.Add("<span class='key k-sam'></span>SAM missile range (red / blue: its side)");
        if (map.Rings.Any(r => r.Kind == "area")) parts.Add("<span class='key k-area'></span>search area");
        if (map.Areas.Any(a => a.Kind == "restricted")) parts.Add("<span class='key k-rz'></span>restricted zone");
        if (map.Areas.Any(a => a.Kind == "patrol")) parts.Add("<span class='key k-pz'></span>patrol zone");
        if (map.Areas.Any(a => a.Kind == "possible")) parts.Add("<span class='key k-pz'></span>possible area (one of them)"); // 2026-12-12
        if (map.Points.Any(p => p.Kind == "aaa")) parts.Add("orange dots: AAA");
        if (parts.Count > 0) sb.Append("<br>").Append(string.Join("; ", parts)).Append(". Threats as at the catalog export.");
    }

    /// <summary>2026-12-09: the routes (with length) and the threats near the target, as tables beside the map.</summary>
    private static void MapTables(StringBuilder sb, MissionEntry m)
    {
        var map = m.Map;
        if (map is null) return;
        var inv = CultureInfo.InvariantCulture;
        static double Km(double la1, double lo1, double la2, double lo2)
        {
            double r = Math.PI / 180, dLa = (la2 - la1) * r, dLo = (lo2 - lo1) * r;
            double a = Math.Sin(dLa / 2) * Math.Sin(dLa / 2) + Math.Cos(la1 * r) * Math.Cos(la2 * r) * Math.Sin(dLo / 2) * Math.Sin(dLo / 2);
            return 6371 * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }
        if (map.Lines.Count > 0)
        {
            sb.Append("<section class='panel'><h3>Routes</h3><table><tr><th>Route</th><th>Kind</th><th>Length</th><th>From</th><th>To</th></tr>");
            foreach (var l in map.Lines.Where(l => l.Pts.Count >= 2))
            {
                double km = 0;
                for (int k = 1; k < l.Pts.Count; k++) km += Km(l.Pts[k - 1].Lat, l.Pts[k - 1].Lon, l.Pts[k].Lat, l.Pts[k].Lon);
                sb.Append("<tr><td>").Append(E(l.Name)).Append("</td><td>").Append(E(l.Kind)).Append("</td><td>")
                  .Append(km.ToString("0", inv)).Append(" km / ").Append((km / 1.852).ToString("0", inv)).Append(" NM</td><td>")
                  .Append(Pos(l.Pts[0].Lat, l.Pts[0].Lon)).Append("</td><td>").Append(Pos(l.Pts[^1].Lat, l.Pts[^1].Lon)).Append("</td></tr>");
            }
            sb.Append("</table></section>");
        }
        var sams = map.Rings.Where(r => r.Kind == "sam").ToList();
        var guns = map.Points.Where(p => p.Kind == "aaa").ToList();
        if (sams.Count + guns.Count > 0 && m.Sites.Count > 0)
        {
            var c = m.Sites[0];
            sb.Append("<section class='panel'><h3>Threats near the target <span class='small'>(at the catalog export)</span></h3><table><tr><th>Threat</th>")
              .Append("<th>Side</th><th>Reach</th><th>From the target</th></tr>");
            foreach (var r in sams.OrderBy(r => Km(c.Lat, c.Lon, r.Lat, r.Lon)))
                sb.Append("<tr><td>SAM: ").Append(E(r.Name)).Append("</td><td>").Append(E(r.Side)).Append("</td><td>")
                  .Append(r.RadiusNM.ToString("0.#", inv)).Append(" NM</td><td>").Append((Km(c.Lat, c.Lon, r.Lat, r.Lon) / 1.852).ToString("0.#", inv))
                  .Append(" NM</td></tr>");
            foreach (var g in guns.OrderBy(g => Km(c.Lat, c.Lon, g.Lat, g.Lon)))
                sb.Append("<tr><td>AAA: ").Append(E(g.Name)).Append("</td><td>").Append(E(g.Side)).Append("</td><td>low level</td><td>")
                  .Append((Km(c.Lat, c.Lon, g.Lat, g.Lon) / 1.852).ToString("0.#", inv)).Append(" NM</td></tr>");
            sb.Append("</table></section>");
        }
    }

    /// <summary>The airfields near any of the mission's sites, once each (the nearest site's distance / bearing).</summary>
    private static List<AirfieldEntry> AirfieldsOf(MissionEntry m) =>
        m.Sites.SelectMany(s => s.Airfields).GroupBy(a => a.Name).Select(g => g.OrderBy(a => a.DistNM).First())
               .OrderBy(a => a.DistNM).ToList();

    public string RenderIntel(IntelState intel, string? siteImagePath)
    {
        var sb = new StringBuilder();
        Head(sb, "Intel Update");
        sb.Append("<header class='top'>DYNAMICTHEATRE &bull; INTEL UPDATE &bull; ").Append(E(intel.Written)).Append("</header><main>");
        sb.Append("<div class='kick'>INTEL UPDATE</div><h2>").Append(E(intel.Mission)).Append("</h2>");
        sb.Append("<div class='fig'><div class='img'>");
        if (siteImagePath != null) // 2026-12-12 (George): zooms / pans like the maps
            sb.Append("<div class='ovw'><div class='zoom'><div class='zin'><img src='").Append(E(siteImagePath))
              .Append("'></div></div><div class='cap'><span class='zt'></span> Wheel or click to zoom, right-click out, drag to move.</div></div>");
        sb.Append("</div><div><div class='card'><b class='t'>TODAY</b><table>");
        if (intel.Site != null) Row(sb, "Site", intel.Site.Name);
        Row(sb, "Site is", intel.SitePick);
        if (!string.IsNullOrEmpty(intel.AgentCallsign)) Row(sb, "Agent", intel.AgentCallsign);
        if (!string.IsNullOrEmpty(intel.LaserCode)) Row(sb, "Laser code", intel.LaserCode);
        if (intel.Targets.Count > 0) Row(sb, "Targets left", $"{intel.Targets.Count(t => !t.Destroyed)} of {intel.Targets.Count}");
        sb.Append("</table></div><div class='card'><b class='t'>AS OF</b><table>");
        AsOf(sb, intel.ThreatsWritten, intel.GameTime, intel.Saved, intel.FlyingNow ? intel.Mission : "", intel.InSortie);
        sb.Append("</table></div></div></div>");
        var inv = CultureInfo.InvariantCulture;
        sb.Append("<h3>Targets</h3><table><tr><th>Target</th><th>Position</th><th>Status</th></tr>");
        foreach (var t in intel.Targets)
            sb.Append("<tr><td>").Append(E(t.Name)).Append("</td><td>")
              .Append(t.Lat == 0 && t.Lon == 0 ? "&mdash;" : Pos(t.Lat, t.Lon)).Append("</td><td>")
              .Append(t.Destroyed ? Badge("DESTROYED", "--red") : QuietBadge("STANDING")).Append("</td></tr>");
        sb.Append("</table><div class='banner'>THREAT ASSESSMENT</div><table><tr><th>Kind</th><th>Threat</th><th>Where</th><th>Status</th><th>Note</th></tr>");
        foreach (var t in intel.Threats)
            sb.Append("<tr><td>").Append(E(t.Kind)).Append("</td><td>").Append(E(t.Name)).Append("</td><td>").Append(E(t.Where)).Append("</td><td>")
              .Append(StatusBadge(t.Status)).Append("</td><td>").Append(E(t.Note)).Append("</td></tr>");
        sb.Append("</table>");
        // 2026-12-08: today's airfields near the site -- owner NOW, closed runways
        if (intel.Site is { Airfields.Count: > 0 })
        {
            sb.Append("<h3>Airfields within 100 NM (now)</h3><table><tr><th>Airfield</th><th>From target</th><th>Side</th><th>State</th></tr>");
            foreach (var a in intel.Site.Airfields)
                sb.Append("<tr><td>").Append(E(a.Name)).Append("</td><td>").Append(a.DistNM.ToString("0", inv)).Append(" NM / ")
                  .Append(a.BearingDeg.ToString("000", inv)).Append("&deg;</td><td>")
                  .Append(Badge(a.Side.ToUpperInvariant(), a.Side == "red" ? "--red" : a.Side == "blue" ? "--steel" : "--grey")).Append("</td><td>")
                  .Append(a.Roles.Contains("RUNWAY DESTROYED") ? Badge("RUNWAY DESTROYED", "--red") : Badge("OPEN", "--green"))
                  .Append(a.Roles.Contains("WAREHOUSE DESTROYED") ? " " + Badge("WAREHOUSE DESTROYED", "--red") : "").Append("</td></tr>");
            sb.Append("</table>");
        }
        sb.Append("</main></body></html>");
        return sb.ToString();
    }

    /// <summary>2026-12-08 (George, trying): red = what needs your attention -- a threat that is ACTIVE (or back in
    /// service); quiet grey = a threat that is out (grounded, destroyed). Targets: DESTROYED red, STANDING grey.</summary>
    private static string StatusBadge(string status) => status.ToUpperInvariant() switch
    {
        "ACTIVE" or "BACK IN SERVICE" => Badge(status, "--red"),
        "GROUNDED" or "DESTROYED" or "DOWN" => QuietBadge(status),
        _ => Badge(status, "--steel"),
    };

    /// <summary>A grey badge with black text: present, nothing to act on.</summary>
    private static string QuietBadge(string text) => Badge(text, "--quiet");

    /// <summary>2026-12-08: the "AS OF" rows -- how fresh each source is, with a live "(n min ago)".</summary>
    private static void AsOf(StringBuilder sb, string threatsWritten, string gameTime, string saved, string flying, bool inSortie)
    {
        RowHtml(sb, "Printed", When(DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))); // 2026-12-11: when this page was made
        RowHtml(sb, "Threats seen", string.IsNullOrEmpty(threatsWritten) ? "no snapshot yet" : When(threatsWritten));
        Row(sb, "Mission clock", gameTime);
        RowHtml(sb, "Campaign saved", string.IsNullOrEmpty(saved) ? "never" : When(saved));
        if (!string.IsNullOrEmpty(flying))
            RowHtml(sb, "Flying now", E(flying) + (inSortie ? "<br><span class='small'>sortie open: its kills are kept after a safe landing</span>" : ""));
    }

    /// <summary>
    /// 2026-12-08: a position in the three common forms, one per line: decimal degrees, degrees-minutes-seconds (charts,
    /// the F10 map) and degrees + decimal minutes (DDM -- what the Hornet's UFC takes, the kneeboard's form).
    /// </summary>
    private static string Pos(double lat, double lon) =>
        "<span class='pos'>" + E(Dd(lat, 'N', 'S') + ", " + Dd(lon, 'E', 'W')) + "<br><span class='small'>DMS</span> " +
        E(Dms(lat, 'N', 'S', 2) + " " + Dms(lon, 'E', 'W', 3)) + "<br><span class='small'>DDM</span> " +
        E(Ddm(lat, 'N', 'S', 2) + " " + Ddm(lon, 'E', 'W', 3)) + "</span>";

    private static string Dd(double v, char pos, char neg) =>
        Math.Abs(v).ToString("F5", CultureInfo.InvariantCulture) + "\u00B0 " + (v < 0 ? neg : pos);

    /// <summary>N 27°09'13.6" (seconds to 0.1; degrees padded to 2 / 3 digits).</summary>
    private static string Dms(double v, char pos, char neg, int degDigits)
    {
        double a = Math.Abs(v);
        int d = (int)a;
        double mFull = (a - d) * 60;
        int m = (int)mFull;
        double sec = Math.Round((mFull - m) * 60, 1);
        if (sec >= 60) { sec = 0; m++; }
        if (m >= 60) { m = 0; d++; }
        return $"{(v < 0 ? neg : pos)} {d.ToString(new string('0', degDigits), CultureInfo.InvariantCulture)}\u00B0" +
               $"{m:00}'{sec.ToString("00.0", CultureInfo.InvariantCulture)}\"";
    }

    /// <summary>N 27°09.227' (minutes to 0.001 -- about 2 m).</summary>
    private static string Ddm(double v, char pos, char neg, int degDigits)
    {
        double a = Math.Abs(v);
        int d = (int)a;
        double m = Math.Round((a - d) * 60, 3);
        if (m >= 60) { m = 0; d++; }
        return $"{(v < 0 ? neg : pos)} {d.ToString(new string('0', degDigits), CultureInfo.InvariantCulture)}\u00B0" +
               $"{m.ToString("00.000", CultureInfo.InvariantCulture)}'";
    }

    /// <summary>A PC time "yyyy-MM-dd HH:mm[:ss]" plus a span the page script turns into "(n min ago)".</summary>
    private static string When(string t) =>
        DateTime.TryParse(t, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var d)
            ? E(t) + " <span class='ago small' data-t='" + d.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture) + "'></span>"
            : E(t);

    private static void RowHtml(StringBuilder sb, string k, string html) =>
        sb.Append("<tr><td><b>").Append(E(k)).Append("</b></td><td>").Append(html).Append("</td></tr>");

    /// <summary>A status badge: its colour is a book.css class (c-red, c-green, c-quiet ...), named after the palette entry.</summary>
    private static string Badge(string text, string cssVar) => $"<span class='badge c-{cssVar.TrimStart('-')}'>{E(text)}</span>";
    private static void Row(StringBuilder sb, string k, string v)
    {
        if (string.IsNullOrWhiteSpace(v)) return;
        sb.Append("<tr><td><b>").Append(E(k)).Append("</b></td><td>").Append(E(v)).Append("</td></tr>");
    }
    /// <summary>The overview zoom: the map scales, every marker is counter-scaled (same size on screen), the caption
    /// says how much ground is shown.</summary>
    private const string Js = """
        // 2026-12-08: overview map zoom -- the slider, the mouse wheel (at the pointer), a click (in; right-click or
        // Shift+click out), drag to move. State per map: box._s = { z, x, y } (scale, offset in px; origin top-left).
        function mbState(box){return box._s||(box._s={z:1,x:0,y:0});}
        function mbApply(box){var s=mbState(box),v=box.querySelector('.zoom'),W=v.clientWidth,H=v.clientHeight;
          s.x=Math.min(0,Math.max(W-W*s.z,s.x));s.y=Math.min(0,Math.max(H-H*s.z,s.y));
          box.querySelector('.zin').style.transform='translate('+s.x+'px,'+s.y+'px) scale('+s.z+')';
          box.querySelectorAll('.mk').forEach(function(m){m.style.transform='scale('+(1/s.z)+')';});
          v.classList.toggle('zoomed',s.z>1);
          var r=box.querySelector('input[type=range]');if(r)r.value=s.z;
          var t=box.querySelector('.zt'),km=parseFloat(box.dataset.km)/s.z;if(t)t.textContent=(Math.round(s.z*100)/100)+'x'+
            (box.dataset.km?' \u2014 '+(km<10?Math.round(km*10)/10:Math.round(km))+' km across':'');}
        function mbSet(box,z,px,py){var s=mbState(box),v=box.querySelector('.zoom');z=Math.min(4,Math.max(1,z));
          if(px===undefined){px=v.clientWidth/2;py=v.clientHeight/2;}
          var cx=(px-s.x)/s.z,cy=(py-s.y)/s.z;s.x=px-cx*z;s.y=py-cy*z;s.z=z;mbApply(box);}
        function mbZoom(r){mbSet(r.closest('.ovw'),parseFloat(r.value));}
        window.addEventListener('load',function(){document.querySelectorAll('.ovw').forEach(function(box){
          var v=box.querySelector('.zoom'),zin=box.querySelector('.zin'),drag=null;
          function at(e){var b=v.getBoundingClientRect();return [e.clientX-b.left,e.clientY-b.top];}
          v.addEventListener('wheel',function(e){e.preventDefault();var p=at(e);
            mbSet(box,mbState(box).z*(e.deltaY<0?1.25:0.8),p[0],p[1]);},{passive:false});
          v.addEventListener('mousedown',function(e){if(e.button!==0)return;e.preventDefault();var s=mbState(box);
            drag={x:e.clientX,y:e.clientY,sx:s.x,sy:s.y,moved:false};});
          window.addEventListener('mousemove',function(e){if(!drag)return;var dx=e.clientX-drag.x,dy=e.clientY-drag.y;
            if(!drag.moved&&Math.abs(dx)+Math.abs(dy)>4){drag.moved=true;zin.style.transition='none';v.classList.add('dragging');}
            if(!drag.moved)return;var s=mbState(box);s.x=drag.sx+dx;s.y=drag.sy+dy;mbApply(box);});
          window.addEventListener('mouseup',function(e){if(!drag)return;var d=drag;drag=null;zin.style.transition='';
            v.classList.remove('dragging');if(d.moved)return;var p=at(e);
            mbSet(box,mbState(box).z*(e.shiftKey?0.67:1.5),p[0],p[1]);});
          v.addEventListener('contextmenu',function(e){e.preventDefault();var p=at(e);mbSet(box,mbState(box).z*0.67,p[0],p[1]);});
        });});
        // 2026-12-25 (George): the page only TELLS the app (WebView2); the app keeps the settings and the next flight in NextFlight.json
        function mbPost(o){if(window.chrome&&chrome.webview)chrome.webview.postMessage(o);}
        // the Fly button: the ONLY thing that sets the next flight -- the app checks, saves, and answers in mbFlyMsg
        function mbFly(b){var m=b.dataset.m;
          mbPost({Fly:m,LaserBad:mbLaserBad(m),Changes:mbDirty||[]});}
        function mbFlyMsg(m,text){document.querySelectorAll('.flymsg').forEach(function(e){e.textContent=e.dataset.m===m?text:'';});}
        // the next flight: a bar under every page's header, and the button of that mission says so
        // 2026-12-26 (George): why = the app's reasons that it can NOT be flown as chosen ('' = valid): shown on its page, the button is on
        function mbNext(mi,text,why){var bar=document.querySelector('.nextbar');
          if(!bar){bar=document.createElement('div');bar.className='nextbar fly';var h=document.querySelector('header.top');
            if(h)h.after(bar);else document.body.prepend(bar);}
          bar.textContent=text;
          if(why||mbWhy)mbFlyMsg(mi,why||'');mbWhy=why||'';
          mbNow=mi;mbButtons();}
        // 2026-12-25 (George): the button -- the next flight: "Ready to Fly" + check mark, off, until a setting on its page is changed; that
        // change WAITS (mbDirty) and is saved by the click. Any other mission: "Select for next flight" (its settings save at once).
        // 2026-12-26 (George): the next flight that is not valid any more (mbWhy): "Select for next flight" too.
        var mbNow='',mbWhy='',mbDirty=null;
        function mbButtons(){document.querySelectorAll('.flybtn').forEach(function(b){var bad=mbLaserBad(b.dataset.m),on=!bad&&b.dataset.m===mbNow&&!mbDirty&&!mbWhy;
          b.disabled=on||bad;b.classList.toggle('on',on);b.classList.toggle('bad',bad);
          b.textContent=bad?'CODE ERROR':on?'Ready to Fly \u2713':'Select for next flight';});}
        // RULES.md 7.1: EVERY control on a mission page reports its change HERE, a new one too (else "Ready to Fly" + check mark stays on)
        function mbSet1(m,o){if(m!==mbNow&&!mbDirty){if(o)mbPost(o);return;}
          mbDirty=mbDirty||[];if(o)mbDirty.push(o);mbButtons();}
        function mbSaved(){mbDirty=null;}
        function mbLoadout(r){mbSet1(r.dataset.m,{Loadout:r.dataset.s,LoadoutMission:r.dataset.m});mbLaserLoad();
          // 2026-12-25 (George): the typed code is checked again for this loadout; one that was not valid before and is now: saved
          document.querySelectorAll('.laser').forEach(function(b){if(b.dataset.m!==r.dataset.m||b.disabled)return;
            var was=b.querySelector('.laserok').textContent;mbLaserText(b);if(was&&mbLaserOk(b))mbLaser(b);});mbButtons();}
        // 2026-12-24 (George): the laser box is off while the picked loadout has no laser weapon (nothing picked: on)
        function mbLaserLoad(){document.querySelectorAll('.laser').forEach(function(b){
          var off=Array.from(document.querySelectorAll('input[name=loadout]')).some(function(e){
            return e.checked&&e.dataset.m===b.dataset.m&&e.dataset.laser==='0';});
          b.disabled=off;b.querySelector('.lasernote').textContent=off?'(not used: this loadout has no laser weapon)':'';});mbWing2Load();mbButtons();}
        // 2026-12-25 (George): "Two Harpoons per order" is off without the wingman, or with a picked loadout without Harpoons
        function mbWing2Load(){document.querySelectorAll('input[name=wing2]').forEach(function(c){
          var w=c.closest('.wing').querySelector('input[name=wing]'),no=Array.from(document.querySelectorAll('input[name=loadout]')).some(function(e){
            return e.checked&&e.dataset.m===c.dataset.m&&e.dataset.harpoon!=='1';});
          c.disabled=!w.checked||no;c.closest('.wing2').style.opacity=c.disabled?.5:1;});}
        function mbWing2(c){mbSet1(c.dataset.m,{TwoHarpoons:c.checked,WingmanMission:c.dataset.m});}
        // 2026-12-23 (George): a laser mission's code -- Random, or Fixed (1, 5-7, 1-8, 1-8: bombs and Mavericks accept it)
        function mbLaserOk(b){return !b.querySelector('input[value=fixed]').checked||mbLaserValid(b.querySelector('.lasercode').value.trim(),mbLaserDigits(b));}
        // 2026-12-25 (George): the typed code, checked at every key: 4 digits, and one every laser weapon of the PICKED
        // loadout accepts (data-codes = the 2nd digits, WeaponsDb.LaserCodes). Not valid = the button says CODE ERROR, nothing is saved.
        function mbLaserValid(code,digits){return code.length===4&&/^1[1-8]{3}$/.test(code)&&digits.indexOf(code[1])>=0;}
        function mbLaserDigits(b){var p=Array.from(document.querySelectorAll('input[name=loadout]')).find(function(e){
          return e.checked&&e.dataset.m===b.dataset.m;});return p&&p.dataset.codes||'567';}
        function mbLaserText(b){var d=mbLaserDigits(b),r=d.length>1?d[0]+'-'+d[d.length-1]:d;
          b.querySelector('.laserok').textContent=mbLaserOk(b)?'':'Not a valid code for this loadout (not saved): 1, then '+r+', then 1-8, then 1-8.';}
        function mbLaserBad(m){return Array.from(document.querySelectorAll('.laser')).some(function(l){return l.dataset.m===m&&!l.disabled&&!mbLaserOk(l);});}
        function mbLaser(b){var fx=b.querySelector('input[value=fixed]').checked,t=b.querySelector('.lasercode'),ok=mbLaserOk(b);t.disabled=!fx;
          mbLaserText(b);
          var by=b.querySelector('input[name=laserby]:checked').value; // 2026-12-23: Preflight | Radio
          mbSet1(b.dataset.m,ok?{Laser:fx?t.value.trim():'',LaserBy:by,LaserMission:b.dataset.m}:null);mbButtons();}
        // 2026-12-24 (George): a mission's wingman choice -- remembered per mission; none = the mission's own default
        function mbWing(c){mbWing2Load();mbSet1(c.dataset.m,{Wingman:c.checked,WingmanMission:c.dataset.m});}
        // 2026-12-25 (George): a mission's own choices (RadioGroup) -- remembered per mission; none = the mission's default
        function mbChoice(r){var b=r.closest('.choice');mbSet1(b.dataset.m,{Choice:b.dataset.key,ChoiceValue:r.value,ChoiceMission:b.dataset.m});}
        // 2026-12-25 (George): the remembered settings { "<mission>": { Loadout, Wingman, TwoHarpoons, LaserCode, LaserBy, Choices } }
        // -- one call for the whole page (was one per setting); what is not there = the mission's default
        function mbSettings(all){if(mbDirty)return; // (changes not saved yet stay on the page)
          function of(m){return (all||{})[m]||{};}
          var rs=Array.from(document.querySelectorAll('input[name=loadout]'));
          rs.forEach(function(r){var mine=rs.filter(function(x){return x.dataset.m===r.dataset.m;});
            r.checked=mine.length===1||of(r.dataset.m).Loadout===r.dataset.s;});
          document.querySelectorAll('input[name=wing]').forEach(function(c){var w=of(c.dataset.m).Wingman;
            c.checked=typeof w==='boolean'?w:c.dataset.def==='1';});
          document.querySelectorAll('input[name=wing2]').forEach(function(c){c.checked=of(c.dataset.m).TwoHarpoons===true;});
          document.querySelectorAll('.laser').forEach(function(b){if(b.querySelector('.laserok').textContent)return; // (a bad code being typed stays)
            var s=of(b.dataset.m),fx=typeof s.LaserCode==='number',t=b.querySelector('.lasercode');
            b.querySelector('input[value=fixed]').checked=fx;b.querySelector('input[value=random]').checked=!fx;
            if(fx)t.value=s.LaserCode;t.disabled=!fx;
            b.querySelector('input[value=Radio]').checked=s.LaserBy==='Radio';b.querySelector('input[value=Preflight]').checked=s.LaserBy!=='Radio';});
          document.querySelectorAll('.choice').forEach(function(b){
            var v=(of(b.dataset.m).Choices||{})[b.dataset.key]||b.dataset.def;
            b.querySelectorAll('input[type=radio]').forEach(function(r){r.checked=r.value===v;});});
          mbLaserLoad();}
        function mbLabels(c){c.closest('.ovw').classList.toggle('nolab',!c.checked);}
        function mbAgo(){document.querySelectorAll('.ago').forEach(function(e){
          var m=Math.round((Date.now()-new Date(e.dataset.t).getTime())/60000);
          e.textContent=m<1?'(just now)':m<120?'('+m+' min ago)':'('+Math.round(m/60)+' h ago)';});}
        window.addEventListener('load',function(){mbLaserLoad();mbAgo();setInterval(mbAgo,30000);});
        """;

    /// <summary>2026-12-25 (George): a mission's choice as a group box with a radio button per option -- any mission may have
    /// them (its Lua's Choices). The app keeps the pick with the mission's settings (NextFlight.json Missions ... Choices { "&lt;Key>": "&lt;Value>" }).</summary>
    private static void RadioGroup(StringBuilder sb, string mission, MissionChoice c)
    {
        sb.Append("<fieldset class='grp choice fly' data-m='").Append(E(mission)).Append("' data-key='").Append(E(c.Key))
          .Append("' data-def='").Append(E(c.Default)).Append("'><legend>").Append(E(c.Title)).Append("</legend>");
        foreach (var o in c.Options)
            sb.Append("<div><label><input type='radio' name='choice-").Append(E(c.Key)).Append("' value='").Append(E(o.Value)).Append("'")
              .Append(o.Value == c.Default ? " checked" : "").Append(" onchange='mbChoice(this)'> ").Append(E(o.Text)).Append("</label> <span class='small'>")
              .Append(E(o.Note)).Append("</span></div>");
        sb.Append("</fieldset>");
    }

    /// <summary>2026-12-09: the page head -- it only LINKS the shared book.css / book.js (root: "" or "../" for a chapter).</summary>
    private static void Head(StringBuilder sb, string title, string root = "", string? bodyClass = null) =>
        sb.Append("<!DOCTYPE html><html><head><meta charset='utf-8'><title>").Append(E(title)).Append("</title>")
          .Append("<link rel='stylesheet' href='").Append(root).Append("book.css'><script src='").Append(root)
          .Append("book.js'></script></head>").Append(bodyClass is null ? "<body>" : $"<body class='{bodyClass}'>");
    private static string E(string? s) => WebUtility.HtmlEncode(s ?? "");

    /// <summary>2026-12-12: a marker's hover on lines: "12. 16-floor tower block (0.3 km from the centre)" ->
    /// "12. 16-floor tower block" / "0.3 km from the centre".</summary>
    private static string HoverText(string label)
    {
        int i = label.IndexOf(" (", StringComparison.Ordinal);
        return i > 0 && label.EndsWith(')') ? label[..i] + "\n" + label[(i + 2)..^1] : label;
    }
}
