using GreenFlashSoftware.DcsMissionBook;
using GreenFlashSoftware.DcsMissionBook.Imagery;
using GreenFlashSoftware.DcsMissionBook.Model;
using GreenFlashSoftware.DcsMissionBook.Rendering;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace DcsMissionBook;

/// <summary>
/// The viewer: the Mission Book (all missions or the one picked), the Battlefield, and the Intel Update for the mission
/// picked -- built from the catalog, the campaign save and Threats.json. The result shows in the browser pane.
/// 2026-12-08: it can run beside DCS -- the Data folder is watched and the Battlefield / Intel Update on screen is
/// rebuilt when the Lua writes Threats.json (every 2 min, also mid-sortie) or the campaign save. "Follow DCS" switches
/// the Intel Update to the mission being flown.
/// 2026-12-17: a designer form -- the menus, toolbar, banner, browser pane and status bar are in MainForm.Designer.cs.
/// </summary>
public partial class MainForm : Form
{
    private readonly AppSettings _settings = AppSettings.Load();
    private readonly EsriSatelliteImageService _images = new();
    private readonly EsriOverviewMapService _overview = new();
    private readonly BookBuilder _builder;
    private string? _lastActive; // 2026-12-08: the mission DCS was flying at the last look (Follow DCS switches when it changes)
    private FileSystemWatcher? _watcher;
    private bool _catalogChanged; // 2026-12-08: DCS rewrote MissionCatalog.json -> reload it at the next settle tick
    private bool _saveChanged;    // 2026-12-16 (George): DCS wrote the campaign save (a win, a landing) -> the book's Status updates
    private enum View { None, Book, Battlefield, Intel }
    private View _view = View.None;
    private CancellationTokenSource? _cts;
    private MissionCatalog? _catalog;
    // 2026-12-11: one catalog per map (Data\Catalogs\<Map>.json, the Lua writes it beside the live one) and one book per
    // map (OutputDir\<Map>\). _live = the live catalog (what DCS loaded last): the kneeboard always follows it.
    private MissionCatalog? _live;
    private bool _fillingMaps;
    private string DataDir => Path.GetDirectoryName(_settings.CatalogPath) ?? ".";
    private string CatalogsDir => Path.Combine(DataDir, "Catalogs");
    /// <summary>The shown map's book folder: OutputDir\&lt;Map&gt;.</summary>
    // 2026-12-13 (George): the CAMPAIGN book -- one campaign of the map (Book > Campaign book > <campaign>): its stage
    // missions in stage / step order, read-only, in its own folder (<map>\Campaign <name>\). Read straight from
    // Theatre.lua / Campaigns\<name>\Campaign.lua and the campaign's save (CampaignPlan) -- no DCS needed.
    private bool _campaignBook;
    private string? _campaign;
    private MissionCatalog? _campaignCat;
    private CampaignPlan.Result? _campaignPlan;
    private string BookDir => _campaignBook && _catalog != null && _campaign != null
        ? Path.Combine(BookDirOf(_catalog), "Campaign " + string.Concat(_campaign.Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch)))
        : BookDirOf(_catalog);
    private MissionCatalog? BookCatalog => _catalog is null || !_campaignBook ? _catalog : _campaignCat ?? RefreshCampaign();

    /// <summary>Reads the chosen campaign again (its Lua and its save) -> the Campaign book's catalog: the catalog's chapters
    /// in stage / step order (a stage mission not in this catalog: listed, no chapter).</summary>
    private MissionCatalog? RefreshCampaign()
    {
        if( _catalog is null || _campaign is null ) return _catalog;
        try
        {
            _campaignPlan = CampaignPlan.Load(GslRoot.Find(), DataDir, _catalog.Map, _campaign);
            var byName = _catalog.Missions.GroupBy(m => m.Name).ToDictionary(g => g.Key, g => g.First());
            var order = new List<MissionEntry>();
            foreach( var st in _campaignPlan.Stages )
                foreach( var step in st.Steps )
                    foreach( var n in step )
                        if( byName.TryGetValue(n, out var m) && !order.Contains(m) ) order.Add(m);
            _campaignCat = new MissionCatalog { Map = _catalog.Map, Campaign = _campaign, Exported = _catalog.Exported, ProgressFrom = _campaignPlan.SaveSource,
                Mode = "Campaign", SaveFile = _catalog.SaveFile, Missions = order, Loadouts = _catalog.Loadouts, Stages = _campaignPlan.Stages };
        }
        catch( Exception ex )
        {
            _status.Text = $"Campaign '{_campaign}' not read: {ex.Message}";
            _campaignCat = new MissionCatalog { Map = _catalog.Map, Campaign = _campaign, Exported = "not read", Mode = "Campaign" };
        }
        return _campaignCat;
    }
    private string BookDirOf(MissionCatalog? c) => c is null || c.Map.Length == 0 ? _settings.OutputDir : Path.Combine(_settings.OutputDir, c.Map);

    public MainForm()
    {
        InitializeComponent(); // 2026-12-17: menus, toolbar, banner, browser pane, status bar (MainForm.Designer.cs)
        Text = "DCS Mission Book - " + (typeof(MainForm).Assembly.GetName().Version?.ToString(3) ?? "?"); // 2026-12-11: the csproj <Version>
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); // 2026-12-09: MissionBook.ico (the exe's icon)
        _builder = new BookBuilder(new HtmlBookRenderer(), _images, _overview);
        _builder.MaxSiteMaps = HtmlBookRenderer.MaxSiteMaps = Math.Max(1, _settings.MaxSiteMaps); // 2026-12-12
        HtmlBookRenderer.Weapons = WeaponsDb.TryLoad(string.IsNullOrWhiteSpace(_settings.WeaponsPath)
            ? WeaponsDb.DefaultPath() : _settings.WeaponsPath); // 2026-12-12: the slots' weapons (null = names only)
        _builder.Log += line => BeginInvoke(new Action(() => _status.Text = line));
        _builder.Progress += (done, total) => BeginInvoke(new Action(() =>
        {
            _progress.Maximum = Math.Max(1, total);
            _progress.Value = Math.Min(done, _progress.Maximum);
        }));
    }

    // ------------------------------------------------------------------ 2026-12-17: the designer's event handlers
    // (were lambdas in the constructor; same calls)

    private void menuFileLoadCatalog_Click(object? sender, EventArgs e) => PickCatalog();
    private void menuFileBooksFolder_Click(object? sender, EventArgs e) => PickOutput();
    private void menuFileOpenFolder_Click(object? sender, EventArgs e) => OpenFolder(BookDir);
    private void menuFileExit_Click(object? sender, EventArgs e) => Close();
    private async void menuToolsPreferences_Click(object? sender, EventArgs e) => await ShowPreferencesAsync();
    private void menuToolsDcsSettings_Click(object? sender, EventArgs e) => ShowDcsSettings(); // 2026-12-16
    private async void menuBookBuild_Click(object? sender, EventArgs e) => await BuildAsync(null); // 2026-12-12: builds what changed, then shows it
    // 2026-12-13 (George): two books -- every mission, or the campaign's stages in order (read-only)
    private async void menuBookMissions_Click(object? sender, EventArgs e) => await SwitchBookAsync(null, menuBookMissions, menuBookCampaign);
    private async void menuBookPdfPlain_Click(object? sender, EventArgs e) => await ExportPdfAsync(colour: false);
    private async void menuBookPdfColour_Click(object? sender, EventArgs e) => await ExportPdfAsync(colour: true);
    private async void menuBookZip_Click(object? sender, EventArgs e) => await ExportZipAsync();
    private async void menuBookIssue_Click(object? sender, EventArgs e) => await IssueOriginalAsync(); // 2026-12-13
    private void menuHelpAbout_Click(object? sender, EventArgs e) { using var f = new AboutForm(_settings); f.ShowDialog(this); }
    private void _cancel_Click(object? sender, EventArgs e) => _cts?.Cancel();
    private async void _bannerBuild_Click(object? sender, EventArgs e) => await BuildAsync(null);
    private async void buttonChapter_Click(object? sender, EventArgs e) => await BuildAsync(_missions.SelectedItem as string);
    private async void buttonIntel_Click(object? sender, EventArgs e) => await BuildIntelAsync();
    private async void buttonBattlefield_Click(object? sender, EventArgs e) => await BuildBattlefieldAsync();
    private void _missions_SelectedIndexChanged(object? sender, EventArgs e) => FillSites();
    private void _map_SelectedIndexChanged(object? sender, EventArgs e) { if( !_fillingMaps && _map.SelectedItem is string mp ) ShowMap(mp); }
    private void MainForm_Shown(object? sender, EventArgs e) => StartUp();
    private void MainForm_FormClosed(object? sender, FormClosedEventArgs e) { _watcher?.Dispose(); _settle.Dispose(); _images.Dispose(); _overview.Dispose(); }

    /// <summary>The map's campaigns (Theatre.lua's own + Campaigns\*), listed when the Campaign book menu opens.</summary>
    private void menuBookCampaign_DropDownOpening(object? sender, EventArgs e)
    {
        menuBookCampaign.DropDownItems.Clear();
        List<string> names;
        try { names = _catalog is null ? new() : CampaignPlan.List(GslRoot.Find(), _catalog.Map); }
        catch( Exception ex ) { names = new(); _status.Text = "Campaigns not read: " + ex.Message; }
        if( names.Count == 0 ) menuBookCampaign.DropDownItems.Add(new ToolStripMenuItem("(no campaign for this map)") { Enabled = false });
        foreach( var n in names )
        {
            var item = new ToolStripMenuItem(n) { Checked = _campaignBook && n == _campaign };
            item.Click += async (_, _) => await SwitchBookAsync(n, menuBookMissions, menuBookCampaign);
            menuBookCampaign.DropDownItems.Add(item);
        }
    }

    private async void _settle_Tick(object? sender, EventArgs e)
    {
        _settle.Stop();
        if( _catalogChanged && _cts is null ) { _catalogChanged = false; _saveChanged = false; LiveCatalogChanged(); } // (that also updates the book)
        else if( _saveChanged && _cts is null ) { _saveChanged = false; _ = AutoUpdateBookAsync(); } // 2026-12-16: only the chapters whose Status changed
        await RefreshAsync();
    }

    private void PickCatalog()
    {
        using var dlg = new OpenFileDialog { Filter = "Mission catalog (*.json)|*.json", FileName = _settings.CatalogPath };
        if( dlg.ShowDialog(this) != DialogResult.OK ) return;
        // 2026-12-11: a map catalog (Data\Catalogs\<Map>.json) is shown, not made the live one
        if( string.Equals(Path.GetDirectoryName(dlg.FileName), CatalogsDir, StringComparison.OrdinalIgnoreCase) )
        {
            ShowMap(Path.GetFileNameWithoutExtension(dlg.FileName));
            return;
        }
        _settings.CatalogPath = dlg.FileName;
        _settings.Save();
        LoadCatalog(dlg.FileName, quiet: false);
    }

    /// <summary>2026-12-08: Tools > Preferences -- saves, reloads the catalog if its path changed, refreshes the live page.</summary>
    private async Task ShowPreferencesAsync()
    {
        using var f = new PreferencesForm(_settings);
        if( f.ShowDialog(this) != DialogResult.OK ) return;
        string oldCatalog = _settings.CatalogPath;
        f.ApplyTo(_settings);
        _settings.Save();
        _status.Text = "Preferences saved.";
        if( !string.Equals(oldCatalog, _settings.CatalogPath, StringComparison.OrdinalIgnoreCase) ) LoadCatalog(_settings.CatalogPath, quiet: false);
        await RefreshAsync(); // (player side / paths change the Battlefield and Intel pages)
    }

    private void OpenFolder(string dir)
    {
        if( !Directory.Exists(dir) ) { _status.Text = "No such folder yet: " + dir; return; }
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", $"\"{dir}\"") { UseShellExecute = true });
    }

    private void PickOutput()
    {
        using var dlg = new FolderBrowserDialog { SelectedPath = _settings.OutputDir };
        if( dlg.ShowDialog(this) != DialogResult.OK ) return;
        _settings.OutputDir = dlg.SelectedPath;
        _settings.Save();
        _status.Text = "Output: " + dlg.SelectedPath;
    }

    private void LoadCatalog(string path, bool quiet)
    {
        try
        {
            string? keep = _missions.SelectedItem as string; // 2026-12-08: a reload keeps the mission picked
            string? oldMap = _catalog?.Map;
            _catalog = MissionCatalog.Load(path);
            // 2026-12-11: a catalog for ANOTHER map: the page shown belongs to the old map -- replaced by a note
            if( oldMap != null && !string.Equals(oldMap, _catalog.Map, StringComparison.OrdinalIgnoreCase) && _view != View.None )
            {
                // 2026-12-18 (George): that map's OWN book when it was built (the banner says if it is out of date) -- the note
                // only when there is none yet
                string master = Path.Combine(BookDir, BookBuilder.MasterName + ".html");
                if( File.Exists(master) )
                {
                    _ = ShowAsync(master);
                    _view = View.Book;
                }
                else
                {
                    try
                    {
                        _web.NavigateToString($"<html><body style='font-family:Segoe UI;margin:40px;color:#14233A'><h2>{_catalog.Map} " +
                            $"({_catalog.Missions.Count} missions)</h2><p>No {_catalog.Map} book has been built yet (the page shown " +
                            $"before was for {oldMap}).</p><p><b>Book &rarr; Build / View Mission Book</b> builds it (in its own folder: " +
                            $"{BookDir}).</p></body></html>");
                    }
                    catch( InvalidOperationException ) { /* browser not ready: the status bar says it */ }
                    _view = View.None;
                }
            }
            _missions.Items.Clear();
            foreach( var m in _catalog.Missions ) _missions.Items.Add(m.Name);
            if( keep != null && _missions.Items.Contains(keep) ) _missions.SelectedItem = keep;
            else if( _missions.Items.Count > 0 ) _missions.SelectedIndex = 0;
            _status.Text = $"Catalog: {_catalog.Missions.Count} missions ({_catalog.Map}, exported {_catalog.Exported})";
            FillMaps();
            Watch(DataDir); // 2026-12-11: always the Lua's Data folder (a map catalog is in Data\Catalogs)
            _campaignCat = null; // 2026-12-13: the Campaign book reads its campaign again
            if( _campaignBook && oldMap != null && !string.Equals(oldMap, _catalog.Map, StringComparison.OrdinalIgnoreCase) ) _campaignBook = false; // (another map's campaign)
            UpdateBanner();
        }
        catch( Exception ex )
        {
            _catalog = null;
            _status.Text = "No catalog: " + ex.Message;
            if( !quiet ) MessageBox.Show(this, ex.Message, "Catalog not loaded", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    // ------------------------------------------------------------------------------------------- 2026-12-11: one book per map

    private string MapCatalogPath(string map) => Path.Combine(CatalogsDir, map + ".json");

    /// <summary>At start: the live catalog, then the map shown last time (Map setting), else the live one.</summary>
    private void StartUp()
    {
        LoadLive();
        string? path = _settings.Map.Length > 0 ? MapCatalogPath(_settings.Map) : null;
        if( _live != null && string.Equals(_live.Map, _settings.Map, StringComparison.OrdinalIgnoreCase) ) path = _settings.CatalogPath;
        LoadCatalog(path != null && File.Exists(path) ? path : _settings.CatalogPath, quiet: true);
    }

    /// <summary>The live catalog (what DCS loaded last). Its map's copy in Data\Catalogs is made here when missing (a
    /// catalog written before the Lua kept copies).</summary>
    private void LoadLive()
    {
        try
        {
            _live = File.Exists(_settings.CatalogPath) ? MissionCatalog.Load(_settings.CatalogPath) : null;
            if( _live is { Map.Length: > 0 } && !File.Exists(MapCatalogPath(_live.Map)) )
            {
                Directory.CreateDirectory(CatalogsDir);
                File.Copy(_settings.CatalogPath, MapCatalogPath(_live.Map));
            }
        }
        catch( Exception ex )
        {
            _live = null; // (caught mid-write: the next change loads it)
            _status.Text = "Live catalog not read: " + ex.Message;
        }
    }

    /// <summary>DCS wrote a new live catalog (a mission loaded): Follow DCS shows its map; otherwise the map shown
    /// stays (reloaded only if it IS that map) and the Map list is refreshed.</summary>
    private void LiveCatalogChanged()
    {
        LoadLive();
        if( _live is null ) return;
        if( _settings.FollowDcs || _catalog is null || string.Equals(_catalog.Map, _live.Map, StringComparison.OrdinalIgnoreCase) )
        {
            LoadCatalog(_settings.CatalogPath, quiet: true);
            _ = AutoUpdateBookAsync(); // 2026-12-12: play changes update the book by themselves
        }
        else
            FillMaps();
    }

    /// <summary>2026-12-13 (George): the Missions book (campaign null) or a campaign's Campaign book.</summary>
    private async Task SwitchBookAsync(string? campaign, ToolStripMenuItem missionsItem, ToolStripMenuItem campaignItem)
    {
        if( _cts != null ) { _status.Text = "Busy -- wait for the current job to finish, or Cancel it."; return; }
        _campaignBook = campaign != null;
        _campaign = campaign;
        _campaignCat = null;
        missionsItem.Checked = !_campaignBook;
        campaignItem.Checked = _campaignBook;
        if( _campaignBook && RefreshCampaign() is { Stages.Count: 0 } )
            _status.Text = $"Campaign '{campaign}': no stages found (Conquest off, or none listed) -- the book has no missions.";
        UpdateBanner();
        await BuildAsync(null); // builds what changed (all of it, the first time), then shows it
    }

    /// <summary>2026-12-16 (George): the DCS SETTINGS the Lua reads at mission load (CSG_Bootstrap: DT_SETTINGS) --
    /// Saved Games\DCS\GreenFlashSoftware\Settings.json. Pre-mission: they apply from the next mission load. A box left
    /// grey (not set) keeps Theatre.lua's value.</summary>
    private void ShowDcsSettings()
    {
        string file = Path.Combine(GslRoot.GreenFlashDir, "Settings.json");
        var cur = new Dictionary<string, JsonElement>();
        try { if( File.Exists(file) ) cur = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(File.ReadAllText(file)) ?? new(); }
        catch( Exception ) { /* unreadable: start from defaults */ }
        // 2026-12-17 (George): the land base -- our side's airfields when the catalog was written; kept in NextFlight.json
        var nf = ReadNextFlightFields();
        string lb0 = nf.TryGetValue("LandBase", out var lbv) && lbv is JsonElement lbe && lbe.ValueKind == JsonValueKind.String
            ? lbe.GetString() ?? "" : "";
        var bases = (_catalog?.Airbases ?? new())
            .Where(ab => string.Equals(ab.Side, _settings.PlayerSide, StringComparison.OrdinalIgnoreCase)).Select(ab => ab.Name);
        string st0 = nf.TryGetValue("Start", out var stv) && stv is JsonElement ste && ste.ValueKind == JsonValueKind.String
            ? ste.GetString() ?? "Land" : "Land"; // 2026-12-18: the start (no Universal slots in the .miz)
        string NfText(string nfKey, string nfDefault) => nf.TryGetValue(nfKey, out var nfVal) && nfVal is JsonElement nfEl
            && nfEl.ValueKind == JsonValueKind.String ? nfEl.GetString() ?? nfDefault : nfDefault;
        using var dlg = new DcsSettingsForm(cur, bases, lb0, st0, ReadUniversalAircraft(), NfText("Side", "blue"),
            NfText("Aircraft", "FA-18C_hornet")); // 2026-12-17: a designer form; 2026-12-18: + the aircraft
        if( dlg.ShowDialog(this) != DialogResult.OK ) return;
        try
        {
            Directory.CreateDirectory(GslRoot.GreenFlashDir);
            File.WriteAllText(file, JsonSerializer.Serialize(dlg.SettingsValues(), new JsonSerializerOptions { WriteIndented = true }));
            var nf2 = ReadNextFlightFields(); // the land base (NextFlight.json, read at your next slot pick)
            if( dlg.LandBase.Length > 0 ) { nf2["LandBase"] = dlg.LandBase; nf2["LandBaseMap"] = _catalog?.Map ?? ""; }
            else { nf2.Remove("LandBase"); nf2.Remove("LandBaseMap"); }
            nf2["Start"] = dlg.Start; // 2026-12-18: "Land" | "Carrier" (the Lua's direct spawn)
            nf2["Side"] = dlg.Side; // 2026-12-18: the aircraft (accumulatedTemplates.json <Side>.Clients.<Aircraft>)
            nf2["Aircraft"] = dlg.Aircraft;
            WriteNextFlightFields(nf2);
            _status.Text = "DCS settings saved -- they apply from the next mission load.";
        }
        catch( Exception ex ) { MessageBox.Show(this, ex.Message, "DCS settings not saved", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    /// <summary>2026-12-18 (George): the PLAYABLE AIRCRAFT -- accumulatedTemplates.json &lt;side&gt;.Clients.&lt;type&gt; holding
    /// "UniversalLand" and/or "UniversalCarrier" (the Lua's direct spawn); the JSON's own keys give the side and the type.
    /// Empty if unreadable (the form then offers the blue Hornet).</summary>
    private static List<(string Side, string Type, bool Land, bool Carrier)> ReadUniversalAircraft()
    {
        var list = new List<(string Side, string Type, bool Land, bool Carrier)>();
        try
        {
            string file = Path.Combine(GslRoot.Find(), "Data", "accumulatedTemplates.json");
            using var doc = JsonDocument.Parse(File.ReadAllText(file));
            foreach( var side in doc.RootElement.EnumerateObject() )
            {
                if( side.Value.ValueKind != JsonValueKind.Object || !side.Value.TryGetProperty("Clients", out var clients)
                    || clients.ValueKind != JsonValueKind.Object ) continue;
                foreach( var type in clients.EnumerateObject() )
                {
                    if( type.Value.ValueKind != JsonValueKind.Object ) continue;
                    bool land = type.Value.TryGetProperty("UniversalLand", out _);
                    bool carrier = type.Value.TryGetProperty("UniversalCarrier", out _);
                    if( land || carrier ) list.Add((side.Name, type.Name, land, carrier));
                }
            }
        }
        catch( Exception ) { /* unreadable: the form offers the blue Hornet */ }
        return list;
    }

    /// <summary>2026-12-13: the campaign save of the catalog's map / campaign / mode -> the chapters' Status panels.</summary>
    private void SetProgress()
    {
        HtmlBookRenderer.CampaignBook = _campaignBook; // 2026-12-13
        if( _campaignBook ) { RefreshCampaign(); HtmlBookRenderer.Progress = _campaignPlan?.Save; return; } // the campaign's own save
        try { HtmlBookRenderer.Progress = _catalog is null ? null : LoadCampaign(_catalog).save; }
        catch( Exception ex ) { HtmlBookRenderer.Progress = null; _status.Text = "Campaign save not read (no Status panels): " + ex.Message; }
    }

    /// <summary>2026-12-12 (George): PLAY changed the catalog (a pick, a side, the place a briefing names) -- the chapters it
    /// touched are rebuilt by themselves. YOUR edits (a mission file, slots, a new Mission Book: the amber banner) wait for
    /// Build / View.</summary>
    private async Task AutoUpdateBookAsync()
    {
        if( _catalog is null || _cts != null ) return;
        var st = BookBuilder.StatusOf(BookCatalog!, BookDir);
        if( !st.Built || st.Unknown || st.Stale ) return; // (no book yet, an older one, or edits: the banner says so)
        _cts = new CancellationTokenSource();
        Busy(true);
        try
        {
            SetProgress();
            await _builder.BuildBookAsync(BookCatalog!, BookDir, null, _cts.Token); // only the changed chapters are rewritten
            if( _view == View.Book ) _web.CoreWebView2?.Reload();
        }
        catch( OperationCanceledException ) { _status.Text = "Book update cancelled."; }
        catch( Exception ex ) { _status.Text = "Book not updated by itself: " + ex.Message; }
        finally
        {
            Busy(false);
            _cts?.Dispose();
            _cts = null;
            UpdateBanner();
        }
    }

    /// <summary>The Map list: every Data\Catalogs\&lt;Map&gt;.json and the live map; the map shown is selected.</summary>
    private void FillMaps()
    {
        var maps = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        if( Directory.Exists(CatalogsDir) )
            foreach( string f in Directory.GetFiles(CatalogsDir, "*.json") ) maps.Add(Path.GetFileNameWithoutExtension(f));
        if( _live is { Map.Length: > 0 } ) maps.Add(_live.Map);
        if( _catalog is { Map.Length: > 0 } ) maps.Add(_catalog.Map);
        _fillingMaps = true;
        _map.Items.Clear();
        foreach( string m in maps ) _map.Items.Add(m);
        if( _catalog != null ) _map.SelectedItem = maps.FirstOrDefault(m => string.Equals(m, _catalog.Map, StringComparison.OrdinalIgnoreCase));
        _fillingMaps = false;
    }

    /// <summary>A map picked in the list: its catalog (the live one if DCS loaded that map last -- the newest), remembered.</summary>
    private void ShowMap(string map)
    {
        if( _cts != null ) { _status.Text = "Busy -- wait for the current job to finish, or Cancel it."; FillMaps(); return; }
        string path = _live != null && string.Equals(_live.Map, map, StringComparison.OrdinalIgnoreCase) ? _settings.CatalogPath : MapCatalogPath(map);
        _settings.Map = map;
        _settings.Save();
        LoadCatalog(path, quiet: false);
    }

    /// <summary>2026-12-12: the amber banner -- no book yet, a book from an older Mission Book, or a book OUT OF DATE
    /// against the catalog (missions new / changed / gone since it was built). The Original Issue PDFs are never
    /// rebuilt by themselves: the banner says when the newest one is older than the changes.</summary>
    private void UpdateBanner()
    {
        string? text = null, tip = null;
        if( _catalog != null )
        {
            var st = BookBuilder.StatusOf(BookCatalog!, BookDir);
            if( !st.Built ) text = $"No {_catalog.Map} book yet -- Build / View makes it.";
            else if( st.Unknown ) text = $"The {_catalog.Map} book was built by an older Mission Book: it cannot tell what changed since. Build / View it once.";
            else if( st.Stale )
            {
                var parts = new List<string>();
                if( st.New.Count > 0 ) parts.Add($"{st.New.Count} new");
                if( st.Changed.Count > 0 ) parts.Add($"{st.Changed.Count} changed");
                if( st.Removed.Count > 0 ) parts.Add($"{st.Removed.Count} removed");
                // 2026-12-12: a SHORT line (it was cut off with many changes); the full list is the banner's tooltip
                text = $"{_catalog.Map} BOOK OUT OF DATE: {string.Join(", ", parts)} mission(s) since it was built {st.BuiltAt} -- hover for the list.";
                tip = string.Join("\n", st.New.Select(n => "new: " + n).Concat(st.Changed.Select(n => "edited: " + n))
                    .Concat(st.Removed.Select(n => "removed: " + n)));
                var original = Directory.Exists(BookDir)
                    ? Directory.GetFiles(BookDir, "*Original Issue*.pdf").Select(f => new FileInfo(f)).OrderByDescending(f => f.LastWriteTime).FirstOrDefault()
                    : null;
                if( original != null ) tip += $"\n\nThe Original Issue ({original.LastWriteTime:yyyy-MM-dd}) predates these changes -- issue a new one if they matter.";
            }
        }
        _banner.Visible = text != null;
        if( text != null ) _bannerText.Text = text;
        _bannerTip.SetToolTip(_bannerText, tip ?? text ?? "");
    }

    private async Task BuildAsync(string? missionName)
    {
        if( _catalog is null ) { _status.Text = "Load a catalog first."; return; }
        if( _cts != null ) { _status.Text = "Busy -- wait for the current job to finish, or Cancel it."; return; }
        var only = missionName is null ? null : _catalog.Missions.FirstOrDefault(m => m.Name == missionName);
        bool first = only is null && !BookBuilder.StatusOf(BookCatalog!, BookDir).Built; // 2026-12-13: this map's FIRST book
        bool ok = false;
        _cts = new CancellationTokenSource();
        Busy(true);
        try
        {
            SetProgress(); // 2026-12-13: the Status panels read the campaign save
            string file = await _builder.BuildBookAsync(BookCatalog!, BookDir, only, _cts.Token);
            await ShowAsync(file);
            _view = View.Book;
            ok = true;
        }
        catch( OperationCanceledException ) { _status.Text = "Build cancelled (the pictures fetched so far stay cached)."; }
        catch( Exception ex ) { MessageBox.Show(this, ex.Message, "Build failed", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        finally
        {
            Busy(false);
            _cts?.Dispose();
            _cts = null;
            UpdateBanner(); // 2026-12-12
        }
        // 2026-12-13 (George): the first book of a map -> its ORIGINAL ISSUE (HTML + PDF), in a folder the user picks
        if( first && ok && MessageBox.Show(this, $"This is the first {_catalog.Map} Mission Book.\n\nMake its Original Issue now " +
                "(the book as at the start: HTML + PDF, in a folder you pick)?", "Original Issue", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) == DialogResult.Yes )
            await IssueOriginalAsync();
    }

    /// <summary>2026-12-13 (George): the ORIGINAL ISSUE -- the whole book as at the start (no Status, no COMPLETED, no "fly
    /// next"), HTML and PDF, in &lt;folder&gt;\&lt;Map&gt; Original Issue &lt;date&gt;\. The live book is not touched.</summary>
    private async Task IssueOriginalAsync()
    {
        if( _catalog is null ) { _status.Text = "Load a catalog first."; return; }
        if( _cts != null ) { _status.Text = "Busy -- wait for the current job to finish, or Cancel it."; return; }
        using var dlg = new FolderBrowserDialog { Description = $"Folder for the {_catalog.Map} Original Issue (a subfolder is made in it)",
            InitialDirectory = Directory.GetParent(BookDir)?.FullName ?? BookDir, UseDescriptionForTitle = true };
        if( dlg.ShowDialog(this) != DialogResult.OK ) return;
        string date = DateTime.Now.ToString("yyyy-MM-dd");
        string outDir = Path.Combine(dlg.SelectedPath, $"{_catalog.Map}{(_campaignBook ? " Campaign" : "")} Original Issue {date}");
        _cts = new CancellationTokenSource();
        Busy(true);
        SetProgress(); // (Campaign book or not)
        var keep = HtmlBookRenderer.Progress;
        try
        {
            HtmlBookRenderer.OriginalIssue = true;
            HtmlBookRenderer.Progress = null;
            Directory.CreateDirectory(outDir);
            string master = await _builder.BuildBookAsync(BookCatalog!, outDir, null, _cts.Token);
            await InitWebAsync();
            foreach( bool colour in new[] { true, false } )
            {
                string pdf = Path.Combine(outDir, $"Original Issue {_catalog.Map} {date}{(colour ? "" : " (plain)")}.pdf");
                string page = await _builder.BuildPrintAsync(BookCatalog!, outDir, _cts.Token, colour);
                _status.Text = $"Original Issue: making the {(colour ? "colour" : "plain")} PDF...";
                if( !await NavigateAndWaitAsync(page) ) throw new InvalidOperationException("the print page did not load");
                await Task.Delay(800);
                if( !await PrintWithOutlineAsync(pdf) && !await PrintPlainAsync(pdf) ) throw new InvalidOperationException("WebView2 could not print the page");
            }
            // 2026-12-13 (George): back to the LIVE book (the Original stays in its folder: File > Open ... in Explorer)
            await ShowAsync(Path.Combine(BookDir, BookBuilder.MasterName + ".html"));
            _view = View.Book;
            _status.Text = $"Original Issue written: {outDir} (HTML book + colour and plain PDFs) -- showing the live book";
        }
        catch( OperationCanceledException ) { _status.Text = "Original Issue cancelled."; }
        catch( Exception ex ) { MessageBox.Show(this, ex.Message, "Original Issue not made", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        finally
        {
            HtmlBookRenderer.OriginalIssue = false;
            HtmlBookRenderer.Progress = keep;
            Busy(false);
            _cts?.Dispose();
            _cts = null;
        }
    }

    /// <summary>2026-12-08: a long build -- toolbar off, progress bar and Cancel on (and the reverse).</summary>
    private void Busy(bool on)
    {
        if( _bar != null ) _bar.Enabled = !on;
        if( MainMenuStrip != null ) MainMenuStrip.Enabled = !on; // (one long job at a time)
        _progress.Value = 0;
        _progress.Visible = on;
        _cancel.Visible = on;
    }

    /// <summary>2026-12-08: the Intel Update for the mission picked in the list -- from the catalog, the campaign save and
    /// Threats.json (no DCS needed).</summary>
    private async Task BuildIntelAsync(bool quiet = false)
    {
        if( _catalog is null ) { _status.Text = "Load a catalog first."; return; }
        try
        {
            var (save, threats) = LoadCampaign();
            // Follow DCS: when DCS starts a DIFFERENT mission, pick it (picking another one by hand stays until then)
            string? active = threats?.Active?.Mission;
            if( _settings.FollowDcs && active != null && active != _lastActive && _missions.Items.Contains(active) && !Equals(_missions.SelectedItem, active) )
                _missions.SelectedItem = active; // (FillSites resets the site list to "Game's pick")
            _lastActive = active;
            var m = _catalog.Missions.FirstOrDefault(x => x.Name == _missions.SelectedItem as string);
            if( m is null ) { _status.Text = "Pick a mission in the list first."; return; }
            int siteIndex = _sites.SelectedIndex - 1; // 0 = "Game's pick"
            var intel = GreenFlashSoftware.DcsMissionBook.Battlefield.BattlefieldBuilder.BuildIntel(_catalog, save, threats, m, _settings.PlayerSide, siteIndex);
            string file = await _builder.BuildIntelAsync(intel, BookDir);
            await ShowAsync(file);
            _view = View.Intel;
        }
        catch( Exception ex )
        {
            if( quiet ) _status.Text = "Intel Update not refreshed: " + ex.Message; // (a file caught mid-write: the next change retries)
            else MessageBox.Show(this, ex.Message, "Intel Update not built", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>2026-12-08: the Site list for the picked mission: "Game's pick", then each candidate site.</summary>
    private void FillSites()
    {
        _sites.Items.Clear();
        _sites.Items.Add("Game's pick");
        var m = _catalog?.Missions.FirstOrDefault(x => x.Name == _missions.SelectedItem as string);
        if( m != null )
            for( int i = 0; i < m.Sites.Count; i++ ) _sites.Items.Add($"Site {i + 1}: {m.Sites[i].Name}");
        _sites.SelectedIndex = 0;
        _sites.Enabled = _sites.Items.Count > 2;
    }

    /// <summary>2026-12-08: watches the Lua's Data folder for Threats.json and the campaign save.</summary>
    private void Watch(string? dir)
    {
        if( _watcher != null && string.Equals(_watcher.Path, dir, StringComparison.OrdinalIgnoreCase) ) return; // (a catalog reload: same folder)
        _watcher?.Dispose();
        _watcher = null;
        if( string.IsNullOrEmpty(dir) || !Directory.Exists(dir) ) return;
        _watcher = new FileSystemWatcher(dir, "*.json") { NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName, SynchronizingObject = this, IncludeSubdirectories = true }; // 2026-12-11: Saves\...
        FileSystemEventHandler changed = (_, e) =>
        {
            if( e.Name is null ) return;
            bool catalog = e.Name.Equals(Path.GetFileName(_settings.CatalogPath), StringComparison.OrdinalIgnoreCase);
            if( catalog ) _catalogChanged = true; // DCS exported a new catalog (session start)
            if( e.Name.StartsWith("Saves", StringComparison.OrdinalIgnoreCase) || e.Name.StartsWith("Persistence_", StringComparison.OrdinalIgnoreCase) )
                _saveChanged = true; // 2026-12-16: a win / landing saved -> the chapters' Status
            if( catalog || e.Name.Equals("Threats.json", StringComparison.OrdinalIgnoreCase) || e.Name.StartsWith("Persistence_", StringComparison.OrdinalIgnoreCase) || e.Name.StartsWith("Saves", StringComparison.OrdinalIgnoreCase) )
            { _settle.Stop(); _settle.Start(); } // one reload / rebuild after the writes settle
        };
        _watcher.Changed += changed;
        _watcher.Created += changed;
        _watcher.EnableRaisingEvents = true;
    }

    /// <summary>2026-12-08: rebuilds the live page on screen (the Book is pre-mission: not rebuilt).</summary>
    private async Task RefreshAsync()
    {
        if( _cts != null ) { _settle.Start(); return; } // a book build is running: refresh after it
        await UpdateKneeboardAsync(); // 2026-12-09: whatever the app shows, the kneeboard follows the mission being flown
        if( _settings.FollowDcs && _view != View.Book && ActiveMissionChanged() ) { await BuildIntelAsync(quiet: true); return; }
        if( _view == View.Battlefield ) await BuildBattlefieldAsync(quiet: true);
        else if( _view == View.Intel ) await BuildIntelAsync(quiet: true);
    }

    /// <summary>2026-12-09: the OpenKneeboard "DT: Intel" / "DT: Target Images" pictures for the mission DCS is flying
    /// (Threats.json Active; the game's site). Nothing when no mission is active or no kneeboard folder is set.</summary>
    private async Task UpdateKneeboardAsync()
    {
        // 2026-12-11: always the LIVE catalog (the map DCS is flying), whichever map's book is shown
        var cat = _live ?? _catalog;
        if( cat is null || string.IsNullOrWhiteSpace(_settings.KneeboardDir) ) return;
        try
        {
            var (save, threats) = LoadCampaign(cat);
            string? active = threats?.Active?.Mission;
            var m = active is null ? null : cat.Missions.FirstOrDefault(x => x.Name == active);
            if( m is null ) return;
            var intel = GreenFlashSoftware.DcsMissionBook.Battlefield.BattlefieldBuilder.BuildIntel(cat, save, threats, m, _settings.PlayerSide, -1);
            await _builder.BuildKneeboardAsync(m, intel, BookDirOf(cat), _settings.KneeboardDir);
        }
        catch( Exception ex ) { _status.Text = "Kneeboard not updated: " + ex.Message; } // (a file caught mid-write: the next change retries)
    }

    /// <summary>2026-12-08: Threats.json names a mission being flown that differs from the last look.</summary>
    private bool ActiveMissionChanged()
    {
        try
        {
            string path = Path.Combine(Path.GetDirectoryName(_settings.CatalogPath) ?? ".", "Threats.json");
            string? active = File.Exists(path) ? ThreatSnapshot.Load(path).Active?.Mission : null;
            return active != null && active != _lastActive;
        }
        catch( Exception ) { return false; } // (caught mid-write: the next change looks again)
    }

    /// <summary>The campaign save (Persistence_&lt;map&gt;_&lt;campaign&gt;.json) and Threats.json, found next to the catalog
    /// (all three in the Lua's Data folder). Threats null: none written yet (the next campaign save writes it).</summary>
    private (CampaignSave save, ThreatSnapshot? threats) LoadCampaign() => LoadCampaign(_catalog!);

    /// <summary>2026-12-11: for a given catalog. Threats.json is DCS's live snapshot: used only when it is for this
    /// catalog's map (another map's threats and active mission would be wrong here).</summary>
    private (CampaignSave save, ThreatSnapshot? threats) LoadCampaign(MissionCatalog cat)
    {
        string dir = DataDir;
        string campaign = string.Concat(cat.Campaign.Select(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_' ? ch : '_'));
        // 2026-12-11: play modes -- the catalog names the save (Saves\<map>\<campaign>\<Mode>.json); Practice has none
        string savePath = !string.IsNullOrEmpty(cat.SaveFile)
            ? Path.Combine(dir, cat.SaveFile.Replace('/', Path.DirectorySeparatorChar))
            : Path.Combine(dir, $"Persistence_{cat.Map}_{campaign}.json");
        var save = cat.Mode == "Practice" || !File.Exists(savePath) ? new CampaignSave() : CampaignSave.Load(savePath);
        string threatsPath = Path.Combine(dir, "Threats.json");
        ThreatSnapshot? threats = File.Exists(threatsPath) ? ThreatSnapshot.Load(threatsPath) : null;
        if( threats != null && threats.Map.Length > 0 && !string.Equals(threats.Map, cat.Map, StringComparison.OrdinalIgnoreCase) )
        {
            _status.Text = $"Threats.json is for {threats.Map} (DCS's last session), not {cat.Map} -- progress only.";
            threats = null;
        }
        else if( threats is null ) _status.Text = "No Threats.json yet (DCS writes it while a session runs) -- progress only.";
        return (save, threats);
    }

    /// <summary>The Battlefield: the campaign save (Persistence_&lt;map&gt;_&lt;campaign&gt;.json) and Threats.json are found next
    /// to the catalog (all three in the Lua's Data folder).</summary>
    private async Task BuildBattlefieldAsync(bool quiet = false)
    {
        if( _catalog is null ) { _status.Text = "Load a catalog first."; return; }
        try
        {
            var (save, threats) = LoadCampaign();
            string file = await _builder.BuildBattlefieldAsync(_catalog, save, threats, BookDir, _settings.PlayerSide);
            await ShowAsync(file);
            _view = View.Battlefield;
        }
        catch( Exception ex )
        {
            if( quiet ) _status.Text = "Battlefield not refreshed: " + ex.Message;
            else MessageBox.Show(this, ex.Message, "Battlefield not built", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>
    /// 2026-12-08: Book > Export whole book as PDF. The builder writes the print page (all chapters, smaller pictures);
    /// the browser pane loads it and prints it to PDF -- first through Chromium's printToPDF with a bookmark per heading,
    /// else WebView2's plain PrintToPdfAsync. The PDF then shows in the pane.
    /// </summary>
    private async Task ExportPdfAsync(bool colour)
    {
        if( _catalog is null ) { _status.Text = "Load a catalog first."; return; }
        using var dlg = new SaveFileDialog { Filter = "PDF (*.pdf)|*.pdf", FileName = BookBuilder.MasterName + " " + _catalog.Map + (colour ? " (colour)" : "") + ".pdf", InitialDirectory = BookDir };
        if( dlg.ShowDialog(this) != DialogResult.OK ) return;
        _cts = new CancellationTokenSource();
        Busy(true);
        try
        {
            SetProgress(); // 2026-12-13: Status panels / Campaign book
            string page = await _builder.BuildPrintAsync(BookCatalog!, BookDir, _cts.Token, colour);
            _status.Text = "Making the PDF -- the whole book takes a little while...";
            await InitWebAsync();
            if( !await NavigateAndWaitAsync(page) ) throw new InvalidOperationException("the print page did not load");
            await Task.Delay(800); // (pictures settle)
            bool outline = await PrintWithOutlineAsync(dlg.FileName);
            if( !outline && !await PrintPlainAsync(dlg.FileName) ) throw new InvalidOperationException("WebView2 could not print the page");
            double mb = new FileInfo(dlg.FileName).Length / 1048576.0;
            await ShowAsync(dlg.FileName);
            _view = View.Book;
            _status.Text = $"PDF written: {dlg.FileName} ({mb:0.#} MB{(outline ? ", with bookmarks" : ", no bookmarks")})";
        }
        catch( OperationCanceledException ) { _status.Text = "PDF cancelled."; }
        catch( Exception ex ) { MessageBox.Show(this, ex.Message, "PDF not made", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        finally
        {
            Busy(false);
            _cts?.Dispose();
            _cts = null;
        }
    }

    private async Task<bool> NavigateAndWaitAsync(string file)
    {
        var done = new TaskCompletionSource<bool>();
        void OnDone(object? s, CoreWebView2NavigationCompletedEventArgs e) => done.TrySetResult(e.IsSuccess);
        _web.CoreWebView2.NavigationCompleted += OnDone;
        try
        {
            _web.CoreWebView2.Navigate(new Uri(file).AbsoluteUri);
            return await done.Task;
        }
        finally { _web.CoreWebView2.NavigationCompleted -= OnDone; }
    }

    private const string PdfFooter =
        "<div style='font-size:8px;width:100%;text-align:center;color:#5A6472;font-family:Segoe UI,Arial'>" +
        "DynamicTheatre Mission Book &bull; printed <span class='date'></span> &bull; page <span class='pageNumber'></span> of <span class='totalPages'></span></div>";

    /// <summary>Chromium's Page.printToPDF (DevTools) with generateDocumentOutline: a bookmark per heading. False if this
    /// WebView2 runtime does not take it (the plain print is used then).</summary>
    private async Task<bool> PrintWithOutlineAsync(string pdf)
    {
        try
        {
            string args = JsonSerializer.Serialize(new
            {
                printBackground = true, preferCSSPageSize = true,
                paperWidth = 8.5, paperHeight = 11,
                displayHeaderFooter = true, headerTemplate = "<span></span>", footerTemplate = PdfFooter,
                generateTaggedPDF = true, generateDocumentOutline = true,
            });
            string json = await _web.CoreWebView2.CallDevToolsProtocolMethodAsync("Page.printToPDF", args);
            using var doc = JsonDocument.Parse(json);
            await File.WriteAllBytesAsync(pdf, Convert.FromBase64String(doc.RootElement.GetProperty("data").GetString() ?? ""));
            return true;
        }
        catch( Exception ex )
        {
            _status.Text = "PDF with bookmarks not available (" + ex.Message + ") -- printing without them...";
            return false;
        }
    }

    private async Task<bool> PrintPlainAsync(string pdf)
    {
        var ps = _web.CoreWebView2.Environment.CreatePrintSettings();
        ps.ShouldPrintBackgrounds = true;
        ps.PageWidth = 8.5;
        ps.PageHeight = 11;
        ps.ShouldPrintHeaderAndFooter = true;
        ps.HeaderTitle = "DynamicTheatre Mission Book";
        return await _web.CoreWebView2.PrintToPdfAsync(pdf, ps);
    }

    /// <summary>2026-12-08: Book > Export book as .zip -- the HTML book (master, chapters, pictures) in one file to share.</summary>
    private async Task ExportZipAsync()
    {
        if( _catalog is null ) { _status.Text = "Load a catalog first."; return; } // 2026-12-12
        using var dlg = new SaveFileDialog { Filter = "Zip (*.zip)|*.zip", FileName = BookBuilder.MasterName + " " + _catalog.Map + ".zip", InitialDirectory = BookDir };
        if( dlg.ShowDialog(this) != DialogResult.OK ) return;
        _cts = new CancellationTokenSource();
        Busy(true);
        try { await _builder.ExportZipAsync(BookDir, dlg.FileName, _cts.Token); }
        catch( OperationCanceledException ) { _status.Text = "Zip cancelled."; }
        catch( Exception ex ) { MessageBox.Show(this, ex.Message, "Zip not made", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        finally
        {
            Busy(false);
            _cts?.Dispose();
            _cts = null;
        }
    }

    /// <summary>2026-12-08: the browser pane WITHOUT graphics acceleration (--disable-gpu): these pages do not need the
    /// GPU, and beside DCS on a 6 GB card every MB of video memory counts. Created once.</summary>
    private Task? _webInit;
    private Task InitWebAsync() => _webInit ??= InitWebCoreAsync();
    private async Task InitWebCoreAsync()
    {
        var env = await CoreWebView2Environment.CreateAsync(null, null, new CoreWebView2EnvironmentOptions("--disable-gpu"));
        await _web.EnsureCoreWebView2Async(env);
        // 2026-12-12 (George): "fly this next" -- a chapter's slot radio button -> NextFlight.json; each page shows the choice
        _web.CoreWebView2.WebMessageReceived += OnWebMessage;
        _web.CoreWebView2.NavigationCompleted += (_, _) => _ = ShowNextFlightAsync();
    }

    /// <summary>2026-12-12: Saved Games\DCS\GreenFlashSoftware\NextFlight.json { Map, Mission, Slot, Chosen } -- read by
    /// PlayerMissions when the player takes a slot (used once: it writes "Used").</summary>
    private static string NextFlightFile => Path.Combine(GslRoot.GreenFlashDir, "NextFlight.json");

    /// <summary>2026-12-17: NextFlight.json as name -> value (empty if none / unreadable), so the mission choice (Map,
    /// Mission, Slot, Chosen, Used) and the land base (LandBase, LandBaseMap) each keep the other's fields.</summary>
    private static Dictionary<string, object?> ReadNextFlightFields()
    {
        try
        {
            if( !File.Exists(NextFlightFile) ) return new();
            var d = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(File.ReadAllText(NextFlightFile)) ?? new();
            return d.ToDictionary(kv => kv.Key, kv => (object?)kv.Value);
        }
        catch( Exception ) { return new(); }
    }

    /// <summary>2026-12-17: writes NextFlight.json (deleted when nothing is left in it).</summary>
    private static void WriteNextFlightFields(Dictionary<string, object?> d)
    {
        Directory.CreateDirectory(GslRoot.GreenFlashDir);
        if( d.Count == 0 ) { if( File.Exists(NextFlightFile) ) File.Delete(NextFlightFile); return; }
        File.WriteAllText(NextFlightFile, JsonSerializer.Serialize(d, new JsonSerializerOptions { WriteIndented = true }));
    }

    private void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            using var doc = JsonDocument.Parse(e.WebMessageAsJson);
            string mission = doc.RootElement.TryGetProperty("Mission", out var mm) ? mm.GetString() ?? "" : "";
            string slot = doc.RootElement.TryGetProperty("Slot", out var ss) ? ss.GetString() ?? "" : "";
            var d = ReadNextFlightFields(); // 2026-12-17: the land base stays whatever happens to the mission choice
            foreach( var k in new[] { "Map", "Mission", "Slot", "Chosen", "Used", "ThreatFix", "By" } ) d.Remove(k); // 2026-12-17: + the Lua threat-fix return
            if( mission.Length == 0 )
                _status.Text = "Next flight: no choice (DCS picks as usual).";
            else
            {
                d["Map"] = _catalog?.Map ?? "";
                d["Mission"] = mission;
                d["Slot"] = slot;
                d["Chosen"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                _status.Text = $"Next flight: {mission} -- {slot} (DCS uses it for your next slot).";
            }
            WriteNextFlightFields(d);
            _ = ShowNextFlightAsync();
        }
        catch( Exception ex ) { _status.Text = "Next flight not saved: " + ex.Message; }
    }

    /// <summary>Marks the current choice on the page shown (none if used, or for another map).</summary>
    private async Task ShowNextFlightAsync()
    {
        try
        {
            string mission = "", slot = "";
            if( File.Exists(NextFlightFile) )
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(NextFlightFile));
                var r = doc.RootElement;
                string map = r.TryGetProperty("Map", out var mp) ? mp.GetString() ?? "" : "";
                bool used = r.TryGetProperty("Used", out _);
                if( !used && (map.Length == 0 || _catalog == null || map == _catalog.Map) )
                {
                    mission = r.TryGetProperty("Mission", out var mm) ? mm.GetString() ?? "" : "";
                    slot = r.TryGetProperty("Slot", out var ss) ? ss.GetString() ?? "" : "";
                }
            }
            await _web.CoreWebView2.ExecuteScriptAsync(
                $"if(window.mbFlyShow)mbFlyShow({JsonSerializer.Serialize(mission)},{JsonSerializer.Serialize(slot)});");
        }
        catch { /* a page without the script, or the file caught mid-write */ }
    }

    private async Task ShowAsync(string file)
    {
        await InitWebAsync();
        _web.CoreWebView2.Navigate(new Uri(file).AbsoluteUri);
    }
}

/// <summary>2026-12-11: a ToolStrip that acts on the FIRST click even when the window is not active. WinForms' own
/// only activates the window then, so a toolbar button seemed to do nothing right after leaving DCS.
/// 2026-12-17: at namespace level (was nested in MainForm, private) so the designer can host it.</summary>
internal sealed class ClickThroughToolStrip : ToolStrip
{
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if( m.Msg == 0x21 && m.Result == (IntPtr)2 ) m.Result = (IntPtr)1; // WM_MOUSEACTIVATE: ACTIVATEANDEAT -> ACTIVATE
    }
}
