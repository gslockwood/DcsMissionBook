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
        .banner { background:var(--red); color:#fff; text-align:center; font-weight:700; font-size:12px; padding:4px; margin:22px 0 10px; letter-spacing:.05em; }
        .badge { display:inline-block; color:#fff; font-weight:700; font-size:11px; padding:2px 8px; border-radius:2px; }
        .small { color:var(--grey); font-size:12px; }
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
    public int Version => 15; // 2026-12-12: 15 = the site figures zoom // 2026-12-12: 9 = weapons one per line, 10/11/12 = map targets: name on hover only (a new number rewrites every chapter)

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
        header.top, nav.bk, .navfoot, .zoombar { display:none !important; }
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

    public string RenderMaster(MissionCatalog catalog, IReadOnlyList<BookChapterRef> chapters, string? coverImage)
    {
        var sb = new StringBuilder();
        Head(sb, "Mission Book");
        sb.Append("<header class='top'><span>DYNAMICTHEATRE &bull; ").Append(E(catalog.Map.ToUpperInvariant())).Append(" MISSION BOOK</span></header>");
        Cover(sb, catalog, coverImage);
        sb.Append("<main><div class='kick'>CONTENTS</div><h2>Missions</h2>");
        int changed = chapters.Count(c => c.Changed);
        if (changed > 0) sb.Append("<p class='small'>").Append(Badge("UPDATED", "--amber")).Append(" ").Append(changed).Append(" chapter")
                           .Append(changed == 1 ? "" : "s").Append(" written by the last build.</p>");
        foreach (var g in chapters.GroupBy(c => TypeOf(c.Mission)))
        {
            sb.Append("<section class='panel'><h3 id='").Append(Slug(g.Key)).Append("'>").Append(E(g.Key)).Append("</h3><table class='toc'><tr><th>Mission</th><th>Sites</th><th>Updated</th></tr>");
            foreach (var c in g)
            {
                sb.Append("<tr><td>");
                if (c.Href != null) sb.Append("<a href='").Append(E(c.Href)).Append("'>").Append(E(c.Mission.Name)).Append("</a>");
                else sb.Append(E(c.Mission.Name)).Append(" <span class='small'>(not built yet)</span>");
                sb.Append("</td><td>").Append(c.Mission.Sites.Count == 0 ? "&mdash;" : c.Mission.Sites.Count.ToString(CultureInfo.InvariantCulture))
                  .Append("</td><td class='small'>").Append(E(c.Built)).Append(c.Changed ? " " + Badge("UPDATED", "--amber") : "").Append("</td></tr>");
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
          .Append("<h2>").Append(E(m.Name)).Append("</h2>");
        sb.Append("<section class='panel'><div class='cols'><div>");
        sb.Append("<p>").Append(E(string.IsNullOrWhiteSpace(m.Book?.Situation) ? m.Briefing : m.Book!.Situation)).Append("</p>");
        sb.Append("<h3>How to get this mission</h3><p>Slot one of the loadouts below. If another mission comes up: ")
          .Append("<b>F10 &rarr; Player mission &rarr; Select mission &rarr; ").Append(E(m.Name)).Append("</b>.</p>");
        sb.Append("</div><div class='card'><b class='t'>MISSION CARD</b><table>");
        Row(sb, "Type", m.Type); Row(sb, "Difficulty", m.Difficulty); Row(sb, m.SitePick ? "Sites" : "Targets", m.SitePick ? $"{m.Sites.Count} possible (one is picked)" : $"{m.Sites.Count} (fixed)");
        if (m.ThreatKinds.Count > 0) Row(sb, "Expect", string.Join(", ", m.ThreatKinds));
        if (m.Agent != null) Row(sb, "Support", $"Agent on the ground (check-in within {m.Agent.MenuNM.ToString(inv)} NM)");
        if (!string.IsNullOrWhiteSpace(m.Success)) Row(sb, "Success", m.Success);
        sb.Append("</table></div></div></section>");

        // 2026-12-12: each slot's aircraft and weapons (the catalog's Loadouts + Weapons.json); hover = pylon by pylon
        sb.Append("<section class='panel'><h3>Slots</h3><table><tr><th>Slot</th><th>Aircraft</th><th>Weapons</th></tr>");
        for (int i = 0; i < m.Slots.Count; i++)
        {
            var lo = i < m.SlotLoadouts.Count ? m.SlotLoadouts[i] : null;
            // 2026-12-12: one weapon per line (DCS's names contain commas: "JDAM, 2000lb")
            string weapons = lo == null || Weapons == null ? "" : string.Join("<br>", Weapons.SummaryLines(lo).Select(E));
            string tip = lo == null || Weapons == null ? "" : string.Join("\n", Weapons.PylonLines(lo));
            sb.Append("<tr").Append(tip.Length > 0 ? " title='" + E(tip) + "'" : "").Append("><td>").Append(E(m.Slots[i]))
              .Append("</td><td>").Append(E(lo?.Aircraft ?? "")).Append("</td><td>").Append(weapons).Append("</td></tr>"); // (already encoded)
        }
        sb.Append("</table></section>");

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
        sb.Append("<div class='kick'>STATE OF THE BATTLEFIELD</div><h2>").Append(E(catalog.Campaign)).Append("</h2>");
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
            sb.Append("<tr><td><b>").Append(E(r.Mission.Name)).Append("</b><br><span class='small'>").Append(E(r.Mission.Type)).Append("</span></td><td>")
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
        function mbLabels(c){c.closest('.ovw').classList.toggle('nolab',!c.checked);}
        function mbAgo(){document.querySelectorAll('.ago').forEach(function(e){
          var m=Math.round((Date.now()-new Date(e.dataset.t).getTime())/60000);
          e.textContent=m<1?'(just now)':m<120?'('+m+' min ago)':'('+Math.round(m/60)+' h ago)';});}
        window.addEventListener('load',function(){mbAgo();setInterval(mbAgo,30000);});
        """;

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
