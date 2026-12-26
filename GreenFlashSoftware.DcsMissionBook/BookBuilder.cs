using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using GreenFlashSoftware.DcsMissionBook.Imagery;
using GreenFlashSoftware.DcsMissionBook.Model;
using GreenFlashSoftware.DcsMissionBook.Rendering;

namespace GreenFlashSoftware.DcsMissionBook;

/// <summary>
/// Builds the documents: the Mission Book, one mission's chapter, the Battlefield or the Intel Update. Images are
/// fetched once per site and cached in &lt;outputDir&gt;\Images, so a rebuild after a mission change only fetches new sites.
/// 2026-12-08: the book is a FOLDER -- &lt;outputDir&gt;\Mission Book.html (cover + contents), Missions\&lt;mission&gt;.html (one
/// chapter each) and book.json (each chapter's fingerprint). A build rewrites only the chapters whose fingerprint
/// changed (mission data, number, neighbours, pictures, renderer version), adds new ones and deletes removed ones.
/// </summary>
public sealed class BookBuilder
{
    private readonly IBookRenderer _renderer;
    private readonly ISatelliteImageService _images;
    private readonly IOverviewMapService? _overview;

    public BookBuilder(IBookRenderer renderer, ISatelliteImageService images, IOverviewMapService? overview = null)
    {
        _renderer = renderer;
        _images = images;
        _overview = overview;
    }

    /// <summary>Progress / problems, one line each (a site whose image could not be fetched is listed, not fatal).</summary>
    public event Action<string>? Log;
    /// <summary>2026-12-08: (steps done, steps in all) while the book builds -- one step per picture, map and the page.</summary>
    public event Action<int, int>? Progress;
    private int _done, _total;
    private void Step() => Progress?.Invoke(++_done, _total);

    public const string MasterName = "Mission Book";

    /// <summary>2026-12-12: at most this many sites get a satellite picture each; more (or an "Area" mission): one map
    /// with every place marked (AppSettings.MaxSiteMaps).</summary>
    public int MaxSiteMaps { get; set; } = 10;

    private IEnumerable<SiteEntry> PictureSites(MissionEntry m) => m.PicturePerSite(MaxSiteMaps) ? m.Sites
        : m.AreaSite(MaxSiteMaps) is { } area ? new[] { area } : Enumerable.Empty<SiteEntry>(); // 2026-12-16: one area picture

    /// <summary>2026-12-09: writes book.css / book.js into the output folder (every page links them). Cheap; done by
    /// every build, so a look change reaches every page without rewriting any.</summary>
    private void WriteAssets(string outputDir)
    {
        Directory.CreateDirectory(outputDir);
        File.WriteAllText(Path.Combine(outputDir, "book.css"), _renderer.Stylesheet);
        File.WriteAllText(Path.Combine(outputDir, "book.js"), _renderer.Script);
    }
    public const string ChapterFolder = "Missions";

    /// <summary>The whole book (only = null: returns the master page) or one mission's chapter, always rewritten
    /// (returns the chapter file). The master is rewritten either way.</summary>
    public async Task<string> BuildBookAsync(MissionCatalog catalog, string outputDir, MissionEntry? only = null, CancellationToken ct = default)
    {
        WriteAssets(outputDir);
        string chapDir = Path.Combine(outputDir, ChapterFolder);
        Directory.CreateDirectory(chapDir);
        var missions = only is null ? catalog.Missions : new List<MissionEntry> { only };
        _done = 0;
        _total = missions.Sum(m => PictureSites(m).Count()) + (_overview is null ? 0 : missions.Count(m => m.Sites.Count > 0)) + 1;
        Progress?.Invoke(0, _total);
        var images = await FetchImagesAsync(missions, outputDir, chapDir, ct);
        var overviews = await FetchOverviewsAsync(missions, outputDir, chapDir, ct);

        string manifestPath = Path.Combine(outputDir, "book.json");
        var manifest = BookManifest.Load(manifestPath);
        var all = catalog.Missions;
        var files = ChapterFiles(all);
        string Href(MissionEntry m) => Uri.EscapeDataString(files[m.Name]);
        int written = 0, kept = 0, removed = 0;
        var changed = new HashSet<string>();
        string? onlyFile = null;
        for (int k = 0; k < all.Count; k++)
        {
            ct.ThrowIfCancellationRequested();
            var m = all[k];
            if (only != null && !ReferenceEquals(m, only)) continue;
            var nav = new BookNav("../" + Uri.EscapeDataString(MasterName + _renderer.Extension),
                k > 0 ? Href(all[k - 1]) : null, k > 0 ? all[k - 1].Name : null,
                k < all.Count - 1 ? Href(all[k + 1]) : null, k < all.Count - 1 ? all[k + 1].Name : null);
            overviews.TryGetValue(m, out var ov);
            // 2026-12-12: + SourceHash -- what the banner checks (loadouts, weapon names ...) also decides "rewrite this chapter"
            string hash = Fingerprint(catalog.Map, m, k + 1, nav, m.Sites.Select(s => images.GetValueOrDefault(s) ?? "-"), ov?.ImagePath) + SourceHash(m)
                + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(HtmlBookRenderer.StatusKey(m))))[..8]; // 2026-12-13: status
            string file = Path.Combine(chapDir, files[m.Name]);
            if (only == null && manifest.Chapters.TryGetValue(m.Name, out var old) && old.Hash == hash && old.File == files[m.Name] && File.Exists(file))
            {
                kept++;
                continue;
            }
            if (manifest.Chapters.TryGetValue(m.Name, out var prev) && prev.File != files[m.Name]) DeleteChapter(chapDir, prev.File, files);
            // 2026-12-12 (George): WHAT changed -- the chapter's catalog entry now against the one it was built from
            string entry = JsonSerializer.Serialize(m);
            string status = HtmlBookRenderer.StatusKey(m);
            string why = manifest.Chapters.TryGetValue(m.Name, out var was)
                ? (was.Status != status && was.Entry == entry ? "Status" // 2026-12-13: a milestone only
                    : (was.Status != status ? "Status, " : "") + WhyChanged(was.Entry, entry, was.Entry == entry))
                : "new chapter";
            Log?.Invoke($"Chapter {k + 1}: {files[m.Name]} -- {why}");
            await File.WriteAllTextAsync(file, _renderer.RenderChapter(catalog, m, k + 1, images, ov, nav), ct);
            manifest.Chapters[m.Name] = new BookManifest.Chapter { File = files[m.Name], Hash = hash, Built = DateTime.Now.ToString("yyyy-MM-dd HH:mm"), Entry = entry, Why = why, Status = status };
            changed.Add(m.Name);
            written++;
            if (only != null) onlyFile = file;
        }
        if (only == null)
        {
            // missions gone from the catalog: their chapters go too
            foreach (var name in manifest.Chapters.Keys.Where(n => !files.ContainsKey(n)).ToList())
            {
                DeleteChapter(chapDir, manifest.Chapters[name].File, files);
                manifest.Chapters.Remove(name);
                removed++;
            }
            var cover = all.SelectMany(m => m.Sites).Select(s => images.GetValueOrDefault(s)).FirstOrDefault(x => x != null);
            if (cover != null) manifest.Cover = ChapterFolder + "/" + cover; // (chapter-relative "../Images/.." -> master-relative)
        }

        var refs = all.Select((m, k) =>
        {
            bool built = manifest.Chapters.TryGetValue(m.Name, out var c) && File.Exists(Path.Combine(chapDir, c.File));
            return new BookChapterRef(m, k + 1, built ? ChapterFolder + "/" + Uri.EscapeDataString(c!.File) : null, built ? c!.Built : "", changed.Contains(m.Name),
                built ? c!.Why : "");
        }).ToList();
        string master = Path.Combine(outputDir, MasterName + _renderer.Extension);
        await File.WriteAllTextAsync(master, _renderer.RenderMaster(catalog, refs, manifest.Cover), ct);
        // 2026-12-12: what the book was built from (per mission) -- for the "book out of date" banner
        if (only == null) { manifest.Source.Clear(); manifest.BuiltAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"); manifest.EditVersion = EditVersion; }
        foreach (var m in only == null ? all : new List<MissionEntry> { only }) manifest.Source[m.Name] = EditHash(m, catalog.Map);
        manifest.Save(manifestPath);
        Step();
        Log?.Invoke(only is null
            ? $"Mission Book: {written} chapter(s) written, {kept} unchanged, {removed} removed -- {master}"
            : $"Chapter written: {onlyFile} (contents updated)");
        return onlyFile ?? master;
    }

    public const string PrintName = "Mission Book (print)";
    /// <summary>Pictures in the print page are copies at most this wide (keeps the PDF to tens of MB, not ~100).</summary>
    public int PrintImageWidth { get; set; } = 1600;

    /// <summary>
    /// 2026-12-08: the WHOLE book as one page for the PDF (&lt;outputDir&gt;\Mission Book (print).html): cover, contents,
    /// every chapter on a new page, pictures as smaller copies in Images\print. Returns the page.
    /// </summary>
    public async Task<string> BuildPrintAsync(MissionCatalog catalog, string outputDir, CancellationToken ct = default, bool colour = false)
    {
        WriteAssets(outputDir);
        var missions = catalog.Missions;
        int pictures = missions.Sum(m => PictureSites(m).Count()) + (_overview is null ? 0 : missions.Count(m => m.Sites.Count > 0));
        _done = 0;
        _total = 2 * pictures + 1; // fetch (cached) + print copy, each picture; then the page
        Progress?.Invoke(0, _total);
        var images = await FetchImagesAsync(missions, outputDir, outputDir, ct);
        var overviews = await FetchOverviewsAsync(missions, outputDir, outputDir, ct);
        var small = new Dictionary<SiteEntry, string>(ReferenceEqualityComparer.Instance);
        foreach (var (site, rel) in images)
        {
            ct.ThrowIfCancellationRequested();
            small[site] = await Task.Run(() => PrintCopy(outputDir, rel), ct);
            Step();
        }
        var smallMaps = new Dictionary<MissionEntry, OverviewMap>(ReferenceEqualityComparer.Instance);
        foreach (var (m, map) in overviews)
        {
            ct.ThrowIfCancellationRequested();
            string rel = await Task.Run(() => PrintCopy(outputDir, map.ImagePath), ct);
            smallMaps[m] = map with { ImagePath = rel };
            Step();
        }
        string? cover = missions.SelectMany(m => m.Sites).Select(s => small.GetValueOrDefault(s)).FirstOrDefault(x => x != null);
        // 2026-12-09: plain or colour (the book's folder look) -- separate pages, so neither overwrites the other
        string file = Path.Combine(outputDir, PrintName + (colour ? " colour" : "") + _renderer.Extension);
        await File.WriteAllTextAsync(file, _renderer.RenderPrint(catalog, small, smallMaps, cover, colour), ct);
        _done = _total - 1;
        Step();
        Log?.Invoke($"Print page written: {file}");
        return file;
    }

    /// <summary>A copy of a picture at most PrintImageWidth wide in Images\print (made once; remade if the picture is
    /// newer). rel / the result: relative to outputDir.</summary>
    private string PrintCopy(string outputDir, string rel)
    {
        string src = Path.Combine(outputDir, rel.Replace('/', Path.DirectorySeparatorChar));
        string dir = Path.Combine(outputDir, "Images", "print");
        string dst = Path.Combine(dir, Path.GetFileName(src));
        if (File.Exists(dst) && File.GetLastWriteTimeUtc(dst) >= File.GetLastWriteTimeUtc(src)) return Rel(outputDir, dst);
        Directory.CreateDirectory(dir);
        using var img = Image.FromFile(src);
        if (img.Width <= PrintImageWidth) { File.Copy(src, dst, true); return Rel(outputDir, dst); }
        int h = (int)Math.Round(img.Height * (double)PrintImageWidth / img.Width);
        using var bmp = new Bitmap(PrintImageWidth, h);
        using (var g = Graphics.FromImage(bmp))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(img, 0, 0, PrintImageWidth, h);
        }
        var jpeg = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
        using var prms = new EncoderParameters(1);
        prms.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 82L);
        bmp.Save(dst, jpeg, prms);
        return Rel(outputDir, dst);
    }

    /// <summary>
    /// 2026-12-08: the book for sharing -- a .zip holding a "Mission Book" folder: Mission Book.html, Missions\ and the
    /// pictures (Images\, not the print copies). Not the rebuild record (book.json) nor the live pages.
    /// </summary>
    public async Task ExportZipAsync(string outputDir, string zipPath, CancellationToken ct = default)
    {
        string master = Path.Combine(outputDir, MasterName + _renderer.Extension);
        if (!File.Exists(master)) throw new FileNotFoundException("Build the Mission Book first.", master);
        WriteAssets(outputDir);
        var files = new List<string> { master, Path.Combine(outputDir, "book.css"), Path.Combine(outputDir, "book.js") };
        string chapDir = Path.Combine(outputDir, ChapterFolder), imgDir = Path.Combine(outputDir, "Images");
        if (Directory.Exists(chapDir)) files.AddRange(Directory.GetFiles(chapDir));
        if (Directory.Exists(imgDir)) files.AddRange(Directory.GetFiles(imgDir)); // (top level only: Images\print stays out)
        _done = 0;
        _total = files.Count;
        Progress?.Invoke(0, _total);
        string tmp = zipPath + ".part";
        await Task.Run(() =>
        {
            if (File.Exists(tmp)) File.Delete(tmp);
            using (var zip = ZipFile.Open(tmp, ZipArchiveMode.Create))
                foreach (var f in files)
                {
                    ct.ThrowIfCancellationRequested();
                    zip.CreateEntryFromFile(f, "Mission Book/" + Rel(outputDir, f), CompressionLevel.Fastest); // (JPGs do not shrink)
                    Step();
                }
            File.Move(tmp, zipPath, true);
        }, ct).ContinueWith(t => { if (!t.IsCompletedSuccessfully && File.Exists(tmp)) File.Delete(tmp); return t; }, TaskScheduler.Default).Unwrap();
        Log?.Invoke($"Zip written: {zipPath} ({files.Count} files, {new FileInfo(zipPath).Length / 1048576.0:0.#} MB)");
    }

    /// <summary>Mission name -> chapter file name (letters, digits, spaces, - _ ; a clash gets " 2", " 3" ...).</summary>
    private Dictionary<string, string> ChapterFiles(IEnumerable<MissionEntry> missions)
    {
        var result = new Dictionary<string, string>();
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var m in missions)
        {
            if (result.ContainsKey(m.Name)) continue;
            string stem = Safe(m.Name);
            if (stem.Length == 0) stem = "Mission";
            string name = stem + _renderer.Extension;
            for (int n = 2; !used.Add(name); n++) name = $"{stem} {n}{_renderer.Extension}";
            result[m.Name] = name;
        }
        return result;
    }

    /// <summary>Deletes an old chapter file -- unless another mission's chapter now has that name.</summary>
    private void DeleteChapter(string chapDir, string file, Dictionary<string, string> current)
    {
        if (string.IsNullOrEmpty(file) || current.ContainsValue(file)) return;
        try { File.Delete(Path.Combine(chapDir, file)); }
        catch (Exception ex) { Log?.Invoke($"Old chapter '{file}' not deleted: {ex.Message}"); }
    }

    /// <summary>Everything a chapter is made from: a change in any of it rewrites the chapter.</summary>
    private string Fingerprint(string map, MissionEntry m, int number, BookNav nav, IEnumerable<string> images, string? overview)
    {
        string text = string.Join("\n", _renderer.Version, map, number, nav.PrevName, nav.NextName, JsonSerializer.Serialize(m),
                                  string.Join("|", images), overview ?? "-");
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }

    /// <summary>The Battlefield page: progress from the campaign save, threats from the snapshot (null: progress only).</summary>
    public async Task<string> BuildBattlefieldAsync(MissionCatalog catalog, CampaignSave save, ThreatSnapshot? threats, string outputDir,
        string playerSide = "blue", CancellationToken ct = default)
    {
        WriteAssets(outputDir);
        var rows = Battlefield.BattlefieldBuilder.Build(catalog, save, threats, playerSide);
        // 2026-12-19 (George): each mission's name links to its briefing (its chapter, where it has been built)
        var hrefs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in ChapterFiles(catalog.Missions))
            if (File.Exists(Path.Combine(outputDir, ChapterFolder, kv.Value)))
                hrefs[kv.Key] = ChapterFolder + "/" + Uri.EscapeDataString(kv.Value);
        Rendering.HtmlBookRenderer.ChapterHrefs = hrefs;
        string file = Path.Combine(outputDir, "Battlefield" + _renderer.Extension);
        await File.WriteAllTextAsync(file, _renderer.RenderBattlefield(catalog, rows, save.Saved, threats), ct);
        Log?.Invoke($"Written: {file} ({rows.Count} missions)");
        return file;
    }

    public async Task<string> BuildIntelAsync(IntelState intel, string outputDir, CancellationToken ct = default)
    {
        WriteAssets(outputDir);
        string? img = null;
        if (intel.Site != null)
        {
            try { img = Rel(outputDir, await _images.GetImageAsync(intel.Site, Path.Combine(outputDir, "Images"), ct)); }
            catch (Exception ex) { Log?.Invoke($"Intel image for '{intel.Site.Name}' not fetched: {ex.Message}"); }
        }
        string file = Path.Combine(outputDir, "Intel Update" + _renderer.Extension);
        await File.WriteAllTextAsync(file, _renderer.RenderIntel(intel, img), ct);
        Log?.Invoke($"Written: {file}");
        return file;
    }

    private readonly Kneeboard.KneeboardWriter _kneeboard = new();
    private string _kneeboardKey = "";

    /// <summary>
    /// 2026-12-09: the OpenKneeboard "DT:" pictures for the mission being flown: Intel\Intel.png every time (live status),
    /// Images\ only when the mission or site changes (the map and satellite pictures do not change in flight).
    /// </summary>
    public async Task BuildKneeboardAsync(MissionEntry m, IntelState intel, string outputDir, string kneeboardDir, CancellationToken ct = default)
    {
        _kneeboard.WriteIntel(intel, Path.Combine(kneeboardDir, "Intel"));
        string key = m.Name + "|" + (intel.Site?.Name ?? "");
        if (key == _kneeboardKey) { Log?.Invoke($"Kneeboard: Intel page updated ({m.Name})"); return; }
        _done = 0;
        _total = m.Sites.Count + 1;
        OverviewMap? ov = null;
        var maps = await FetchOverviewsAsync(new[] { m }, outputDir, outputDir, ct);
        if (maps.TryGetValue(m, out var map)) ov = map with { ImagePath = Path.Combine(outputDir, map.ImagePath) };
        var pictures = new List<(string Name, string Path)>();
        string cache = Path.Combine(outputDir, "Images");
        // the site being flown first, then the other candidates (a fixed-target mission: all its targets)
        // 2026-12-12: few sites: all of them, the one being flown first; many / an Area mission: only the one being flown
        var kneeSites = m.PicturePerSite(MaxSiteMaps) ? m.Sites : m.Sites.Where(s => intel.Site != null && s.Name == intel.Site.Name).ToList();
        foreach (var s in kneeSites.OrderBy(s => intel.Site != null && s.Name == intel.Site.Name ? 0 : 1))
        {
            try { pictures.Add((s.Name, await _images.GetImageAsync(s, cache, ct))); }
            catch (Exception ex) when (ex is not OperationCanceledException) { Log?.Invoke($"Kneeboard picture for {s.Name} NOT fetched: {ex.Message}"); }
        }
        _kneeboard.WriteImages(m, ov, pictures, Path.Combine(kneeboardDir, "Images"));
        _kneeboardKey = key;
        Log?.Invoke($"Kneeboard: Intel page + {pictures.Count + (ov is null ? 0 : 1)} picture(s) written ({m.Name})");
    }

    /// <summary>site -> its marked picture, as a path relative to relTo (the folder of the page that shows it).</summary>
    private async Task<Dictionary<SiteEntry, string>> FetchImagesAsync(IEnumerable<MissionEntry> missions, string outputDir, string relTo, CancellationToken ct)
    {
        var result = new Dictionary<SiteEntry, string>(ReferenceEqualityComparer.Instance);
        string cache = Path.Combine(outputDir, "Images");
        foreach (var m in missions)
            foreach (var s in PictureSites(m)) // 2026-12-12: none for an Area mission or more than MaxSiteMaps sites
            {
                try
                {
                    string path = await _images.GetImageAsync(s, cache, ct);
                    result[s] = Rel(relTo, path);
                    Log?.Invoke($"Image: {m.Name} / {s.Name}");
                }
                catch (Exception ex) when (ex is not OperationCanceledException) { Log?.Invoke($"Image for {m.Name} / {s.Name} NOT fetched: {ex.Message}"); }
                Step();
            }
        return result;
    }

    /// <summary>One overview map per mission: centred on its sites, wide enough for the airfields within 100 NM.</summary>
    private async Task<Dictionary<MissionEntry, OverviewMap>> FetchOverviewsAsync(IEnumerable<MissionEntry> missions, string outputDir, string relTo, CancellationToken ct)
    {
        var result = new Dictionary<MissionEntry, OverviewMap>(ReferenceEqualityComparer.Instance);
        if (_overview is null) return result;
        string cache = Path.Combine(outputDir, "Images");
        foreach (var m in missions)
        {
            // 2026-12-09: the extent covers the sites AND the map's features (routes, zones, rings); airfields add
            // context up to ~120 km out, not further (a 200 km route is not shrunk to fit every airfield)
            // 2026-12-12: an "Area" mission: every possible area's box on the map ("possible" areas)
            if (m.Places == "Area")
            {
                m.Map ??= new MissionMap();
                foreach (var s in m.Sites.Where(s => s.Zone.Count >= 3 && !m.Map.Areas.Any(a => a.Kind == "possible" && a.Name == s.Name)))
                    m.Map.Areas.Add(new MapLine { Kind = "possible", Name = s.Name, Pts = s.Zone });
            }
            // 2026-12-12: MANY sites (more than MaxSiteMaps, e.g. a city's tower blocks): a close REGIONAL map of the sites
            // alone -- no airfields pulling it out to 100+ km
            bool many = m.Places != "Area" && !m.PicturePerSite(MaxSiteMaps);
            var feats = m.Sites.Select(s => (s.Lat, s.Lon)).Concat(m.Map?.AllPoints() ?? Enumerable.Empty<(double Lat, double Lon)>()).ToList();
            if (feats.Count == 0) continue;
            double lat = (feats.Min(f => f.Lat) + feats.Max(f => f.Lat)) / 2, lon = (feats.Min(f => f.Lon) + feats.Max(f => f.Lon)) / 2;
            var fields = m.Sites.SelectMany(s => s.Airfields).GroupBy(a => a.Name).Select(g => g.First()).ToList();
            double featKm = feats.Max(f => Distance(lat, lon, f.Lat, f.Lon));
            foreach (var r in m.Map?.Rings ?? new List<MapRing>())
                featKm = Math.Max(featKm, Distance(lat, lon, r.Lat, r.Lon) + Math.Min(r.RadiusNM * 1.852, 60));
            double fieldKm = fields.Count == 0 ? 0 : Math.Min(fields.Max(a => Distance(lat, lon, a.Lat, a.Lon)), 120);
            double radiusKm = many ? Math.Clamp(featKm + 1.5, 3, 60) : Math.Clamp(Math.Max(featKm, fieldKm) + 15, 40, 250);
            var markers = new List<MapMarker>();
            foreach (var p in m.Map?.Points ?? new List<MapPoint>())
                markers.Add(new MapMarker(p.Lat, p.Lon, p.Name, p.Kind switch
                {
                    "start" => MarkerKind.Start, "end" => MarkerKind.End, "aaa" => MarkerKind.Aaa, _ => MarkerKind.Feature,
                }));
            foreach (var s in m.Sites.GroupBy(s => s.Name).Select(g => g.First()))
                markers.Add(new MapMarker(s.Lat, s.Lon, s.Name, MarkerKind.Target));
            foreach (var a in many ? new List<AirfieldEntry>() : fields)
                markers.Add(new MapMarker(a.Lat, a.Lon, a.Name,
                    a.Side == "red" ? MarkerKind.Red : a.Side == "blue" ? MarkerKind.Blue : MarkerKind.Neutral));
            try
            {
                var map = await _overview.GetOverviewAsync(m.Name, lat, lon, radiusKm, markers, cache, ct);
                result[m] = map with { ImagePath = Rel(relTo, map.ImagePath) };
                Log?.Invoke($"Overview: {m.Name} ({radiusKm:0} km)");
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { Log?.Invoke($"Overview for {m.Name} NOT fetched: {ex.Message}"); }
            Step();
        }
        return result;
    }

    /// <summary>Great-circle distance in km.</summary>
    private static double Distance(double lat1, double lon1, double lat2, double lon2)
    {
        double r = Math.PI / 180, dLat = (lat2 - lat1) * r, dLon = (lon2 - lon1) * r;
        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) + Math.Cos(lat1 * r) * Math.Cos(lat2 * r) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 6371 * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    private static string Rel(string dir, string path) => Path.GetRelativePath(dir, path).Replace('\\', '/');
    private static string Safe(string s) => string.Concat(s.Where(ch => char.IsLetterOrDigit(ch) || ch is ' ' or '-' or '_')).Trim();

    /// <summary>2026-12-08: book.json -- what each chapter file was built from (its fingerprint) and when.</summary>
    /// <summary>
    /// 2026-12-12: a mission's fingerprint for the "book out of date" check -- only what the book is ABOUT (name, type,
    /// texts, slots, places), not the threats and airfield owners the catalog records afresh every session.
    /// </summary>
    public static string SourceHash(MissionEntry m)
    {
        var key = new
        {
            m.Name, m.Type, m.Difficulty, m.Briefing, m.Success, m.Slots, m.Places, m.SitePick,
            Loadouts = m.SlotLoadouts.Select(l => l == null ? "" : string.Join(",", l.Pylons.Select(p => p.CLSID))), // 2026-12-12
            // 2026-12-12: and what the book SHOWS for them (Weapons.json) -- a new / changed Weapons.json makes the book stale
            Weapons = m.SlotLoadouts.Select(l => l == null || Rendering.HtmlBookRenderer.Weapons == null ? "" : Rendering.HtmlBookRenderer.Weapons.Summary(l)),
            Sites = m.Sites.Select(s => new { s.Name, Lat = Math.Round(s.Lat, 4), Lon = Math.Round(s.Lon, 4), s.Region, s.Kind }),
        };
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(key))))[..16];
    }

    /// <summary>2026-12-12 (George): which parts of a chapter's catalog entry changed -- "Briefing, Sites (airfields: owners /
    /// roles)" -- or what else made it rewrite (layout: its number / neighbours / pictures / the renderer).</summary>
    private static string WhyChanged(string? oldEntry, string newEntry, bool layoutOnly)
    {
        if (string.IsNullOrEmpty(oldEntry)) return "first build with change tracking";
        if (layoutOnly) return "layout (number, neighbours, pictures or a new Mission Book)";
        try
        {
            using var a = JsonDocument.Parse(oldEntry);
            using var bdoc = JsonDocument.Parse(newEntry);
            var parts = new List<string>();
            foreach (var p in bdoc.RootElement.EnumerateObject())
            {
                string before = a.RootElement.TryGetProperty(p.Name, out var o) ? o.GetRawText() : "";
                if (before == p.Value.GetRawText()) continue;
                if (p.Name == "Sites" && o.ValueKind == JsonValueKind.Array && p.Value.ValueKind == JsonValueKind.Array)
                {
                    // the places themselves, or only what the catalog records about their airfields this session
                    static string Strip(JsonElement arr) => string.Join("|", arr.EnumerateArray().Select(s =>
                        string.Join(",", s.EnumerateObject().Where(q => q.Name != "Airfields").Select(q => q.Name + "=" + q.Value.GetRawText()))));
                    parts.Add(Strip(o) == Strip(p.Value) ? "Sites (airfields: owners / roles)" : "Sites");
                }
                else parts.Add(p.Name);
            }
            return parts.Count > 0 ? string.Join(", ", parts) : "layout (number, neighbours, pictures or a new Mission Book)";
        }
        catch (JsonException) { return "unknown"; }
    }

    /// <summary>2026-12-12 (George): what counts as YOUR edit (the amber banner): the mission's own .lua file (Root\DynamicTheatre\
    /// &lt;Map&gt;\Commands\Player\&lt;File&gt;), its slots / loadouts / weapons, name, type, difficulty, success text. NOT what play
    /// changes (the picked place in the briefing, the places on each side, airfield owners): those chapters update by themselves.</summary>
    public const int EditVersion = 6; // 2026-12-26: 6 = completed missions frozen; 2026-12-25: 3 = the Fly button, 4 = Select for next flight, 5 = CODE ERROR (an older book's pages cannot choose a flight: the banner asks for one build)
    public static string EditHash(MissionEntry m, string map)
    {
        string fileHash = "";
        try
        {
            string path = Path.Combine(GslRoot.Find(), "DynamicTheatre", map, "Commands", "Player", m.File);
            if (m.File.Length > 0 && File.Exists(path)) fileHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)))[..16];
        }
        catch (IOException) { /* being saved: counted as changed next time */ }
        var key = new
        {
            m.Name, m.Type, m.Difficulty, m.Slots, File = fileHash, // 2026-12-13: not Success -- a random scenario changes it each load (Yacht Rendezvous)
            Loadouts = m.SlotLoadouts.Select(l => l == null ? "" : string.Join(",", l.Pylons.Select(p => p.CLSID))),
            Weapons = m.SlotLoadouts.Select(l => l == null || Rendering.HtmlBookRenderer.Weapons == null ? "" : Rendering.HtmlBookRenderer.Weapons.Summary(l)),
        };
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(key))))[..16];
    }

    /// <summary>2026-12-12: the book in bookDir against the catalog. Unknown: built by a Mission Book before 1.3 (no
    /// record of what it was built from).</summary>
    public sealed record BookStatus(bool Built, bool Unknown, string BuiltAt, List<string> New, List<string> Changed, List<string> Removed)
    {
        public bool Stale => Built && !Unknown && New.Count + Changed.Count + Removed.Count > 0;
    }

    /// <summary>2026-12-19 (George): the BUILT chapter of a mission (its file, from book.json); null = not built yet.</summary>
    public static string? ChapterPath(string bookDir, string mission)
    {
        var manifest = BookManifest.Load(Path.Combine(bookDir, "book.json"));
        if (!manifest.Chapters.TryGetValue(mission, out var c) || string.IsNullOrEmpty(c.File)) return null;
        string path = Path.Combine(bookDir, ChapterFolder, c.File);
        return File.Exists(path) ? path : null;
    }

    public static BookStatus StatusOf(MissionCatalog catalog, string bookDir)
    {
        bool built = File.Exists(Path.Combine(bookDir, MasterName + ".html"));
        var manifest = BookManifest.Load(Path.Combine(bookDir, "book.json"));
        if (!built || manifest.Source.Count == 0 || manifest.EditVersion != EditVersion) // (an older book: no edit record)
            return new BookStatus(built, built, manifest.BuiltAt, new(), new(), new());
        var now = new Dictionary<string, string>();
        foreach (var m in catalog.Missions) now[m.Name] = EditHash(m, catalog.Map);
        return new BookStatus(true, false, manifest.BuiltAt,
            now.Keys.Where(n => !manifest.Source.ContainsKey(n)).ToList(),
            now.Where(kv => manifest.Source.TryGetValue(kv.Key, out var h) && h != kv.Value).Select(kv => kv.Key).ToList(),
            manifest.Source.Keys.Where(n => !now.ContainsKey(n)).ToList());
    }

    private sealed class BookManifest
    {
        public string? Cover { get; set; }
        /// <summary>2026-12-12: mission -> SourceHash when its chapter was built; BuiltAt: the last whole build.</summary>
        public Dictionary<string, string> Source { get; set; } = new();
        public string BuiltAt { get; set; } = "";
        public int EditVersion { get; set; } // 2026-12-12: 2 = Source holds EditHash (mission file + slots), not SourceHash; 3: see EditVersion above
        public Dictionary<string, Chapter> Chapters { get; set; } = new();

        public sealed class Chapter
        {
            public string File { get; set; } = "";
            public string Hash { get; set; } = "";
            public string Built { get; set; } = "";
            public string? Entry { get; set; } // 2026-12-12: the catalog entry it was built from (what changed, next time)
            public string Why { get; set; } = "";
            public string Status { get; set; } = ""; // 2026-12-13: the Status panel it was built with
        }

        public static BookManifest Load(string path)
        {
            try { return File.Exists(path) ? JsonSerializer.Deserialize<BookManifest>(File.ReadAllText(path)) ?? new() : new(); }
            catch (JsonException) { return new(); } // a broken manifest: every chapter is rebuilt
        }

        public void Save(string path) =>
            File.WriteAllText(path, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }
}
