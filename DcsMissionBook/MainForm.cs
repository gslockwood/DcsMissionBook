using GreenFlashSoftware.DcsMissionBook;
using GreenFlashSoftware.WinForms;
using GreenFlashSoftware.DcsMissionBook.Imagery;
using GreenFlashSoftware.DcsMissionBook.Model;
using GreenFlashSoftware.DcsMissionBook.Rendering;
using System.Text.Json;
using System.Text.Json.Nodes;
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
public partial class MainForm : SelfPositioningForm // 2026-12-19: remembers where it was (CommonGFSLibraries)
{
    private readonly AppSettings _settings = AppSettings.Load();
    private readonly EsriSatelliteImageService _images = new();
    private readonly EsriOverviewMapService _overview = new();
    private readonly BookBuilder _builder;
    private string? _lastActive; // 2026-12-08: the mission DCS was flying at the last look (Follow DCS switches when it changes)
    private (string? Mission, int Done) _winBaseline; // 2026-12-20: its "Completed" milestones when it became active (a new one = won)
    private FileSystemWatcher? _watcher;
    private FileSystemWatcher? _nextWatcher; // 2026-12-25 (George): NextFlight.json -- the Lua writes it too (a threat fix, "Used")
    private bool _catalogChanged; // 2026-12-08: DCS rewrote MissionCatalog.json -> reload it at the next settle tick
    private bool _saveChanged;    // 2026-12-16 (George): DCS wrote the campaign save (a win, a landing) -> the book's Status updates
    private enum View { None, Book, Battlefield, Intel }
    // 2026-12-21 (George): what is shown -- setting it lights that view's toggle button (SyncViewButtons)
    private View _viewNow = View.None;
    private View _view { get => _viewNow; set { _viewNow = value; SyncViewButtons(); } }
    private GreenFlashSoftware.WinForms.ToggleButton[] _viewButtons = Array.Empty<GreenFlashSoftware.WinForms.ToggleButton>();
    private CancellationTokenSource? _cts;
    private MissionCatalog? _catalog;
    // 2026-12-11: one catalog per map (Data\Catalogs\<Map>.json, the Lua writes it beside the live one) and one book per
    // map (OutputDir\<Map>\). _live = the live catalog (what DCS loaded last): the kneeboard always follows it.
    private MissionCatalog? _live;
    private List<string> _maps = new(); // 2026-12-19: the maps with a catalog (the View row's Map list)
    private bool _fillingMaps, _fillingBook; // 2026-12-19: filling the View row's lists is not a pick
    private bool _fillingMissions, _fillingSites; // 2026-12-19: ... nor filling the Mission / Site lists (no page opens)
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
        // 2026-12-21 (George): the VIEW toggle buttons -- one shared Click turns the clicked one ON and every other one off
        _viewButtons = new[] { buttonContents, buttonBattlefield, buttonIntel, buttonChapter };
        foreach( var b in _viewButtons ) b.Click += ViewButton_Click;
        Text = "DCS Mission Book - " + (typeof(MainForm).Assembly.GetName().Version?.ToString(3) ?? "?"); // 2026-12-11: the csproj <Version>
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); // 2026-12-09: MissionBook.ico (the exe's icon)
        _builder = new BookBuilder(new HtmlBookRenderer(), _images, _overview);
        // 2026-12-19 (George): the info bar -- its buttons LOOK like buttons, the next-session line stands out
        foreach( var bar in new ToolStrip[] { _barView, _barFly, _bar } ) // 2026-12-19: three rows -- View, Next flight, Pages
        {
            bar.Renderer = new InfoBarRenderer();
            foreach( ToolStripItem it in bar.Items )
                if( it is ToolStripButton b ) { b.Padding = new Padding(8, 2, 8, 2); b.Margin = new Padding(3, 2, 3, 2); }
        }
        labelFly.Font = new Font(_bar.Font, FontStyle.Bold);
        labelMission.Font = new Font(_bar.Font, FontStyle.Bold); // 2026-12-19: row 3 = one mission
        labelPlay.Font = new Font(_bar.Font, FontStyle.Bold);
        labelPlay.ForeColor = Color.FromArgb(20, 35, 58);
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
    private async void menuFileSettings_Click(object? sender, EventArgs e) => await ShowSettingsAsync(); // 2026-12-19
    private async void buttonNextSession_Click(object? sender, EventArgs e) => await ShowNextSessionAsync(); // 2026-12-19
    private async void menuBookBuild_Click(object? sender, EventArgs e) => await BuildAsync(null); // 2026-12-12: builds what changed, then shows it
    // 2026-12-13 (George): two books -- every mission, or the campaign's stages in order (read-only)
    // 2026-12-19 (George): the VIEW row -- a map / a book picked changes only what is shown (never your next flight)
    private async void _map_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if( _fillingMaps || _map.SelectedItem is not string mp ) return;
        ShowMap(mp);
        await FollowPlayModeAsync(); // that map's book as its play mode says (Next flight > Change...)
    }
    private async void _book_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if( _fillingBook || _book.SelectedItem is not string b ) return;
        await SwitchBookAsync(b.StartsWith(CampaignPrefix, StringComparison.Ordinal) ? b[CampaignPrefix.Length..] : null);
    }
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
    // 2026-12-19 (George): the Mission / Site lists NAVIGATE -- a mission picked opens its page of the kind shown (an Intel
    // Update stays an Intel Update; anything else: its briefing); a site picked opens that site's Intel Update
    private async void _missions_SelectedIndexChanged(object? sender, EventArgs e)
    {
        FillSites();
        if( _fillingMissions || _cts != null || _missions.SelectedItem is not string name ) return;
        if( _catalog is { Map.Length: > 0 } ) { _settings.MissionByMap[_catalog.Map] = name; _settings.Save(); } // 2026-12-19
        if( _view == View.Intel ) await BuildIntelAsync();
        else await ShowBriefingAsync(name);
    }
    private async void _sites_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if( _fillingSites || _cts != null ) return;
        await BuildIntelAsync();
    }
    private async void buttonContents_Click(object? sender, EventArgs e) => await ShowContentsAsync();

    /// <summary>2026-12-21 (George): the shared Click of the view buttons -- the clicked one ON, every other one off.</summary>
    private void ViewButton_Click(object? sender, EventArgs e) => SetViewButton(sender as GreenFlashSoftware.WinForms.ToggleButton);
    private void SetViewButton(GreenFlashSoftware.WinForms.ToggleButton? on)
    {
        foreach( var b in _viewButtons ) b.On = b == on;
    }
    /// <summary>2026-12-21 (George): what the window shows -> its button ON. Called whenever _view is set (every page the
    /// CODE opens: Follow DCS, a mission picked, a won briefing...) and after every page load (links inside the pages).</summary>
    private void SyncViewButtons()
    {
        string file = Path.GetFileNameWithoutExtension(_web.CoreWebView2?.Source is string s && Uri.TryCreate(s, UriKind.Absolute, out var u) ? u.LocalPath : "");
        SetViewButton(_viewNow switch
        {
            View.Battlefield => buttonBattlefield,
            View.Intel       => buttonIntel,
            View.Book        => file == BookBuilder.MasterName ? buttonContents : buttonChapter,
            _                => null
        });
    }

    // 2026-12-19 (George): CAMPAIGNS menu -- the campaign files of the map shown; "the campaign shown" = the one in the Book
    // list (Missions shown: those items are greyed). Moved from the launcher (New / Edit campaign).
    private void menuCampaigns_DropDownOpening(object? sender, EventArgs e)
    {
        string map = _catalog?.Map ?? "";
        string? c = _campaignBook ? _campaign : null;
        menuCampaignsNew.Enabled = menuCampaignsFolder.Enabled = map.Length > 0;
        menuCampaignsNew.Text = map.Length > 0 ? $"&New campaign for {map}..." : "&New campaign...";
        menuCampaignsCopy.Enabled = menuCampaignsEdit.Enabled = c != null;
        menuCampaignsCopy.Text = c != null ? $"New campaign &from \"{c}\"..." : "New campaign &from the one shown (pick it in the Book list)";
        menuCampaignsEdit.Text = c != null ? $"&Edit \"{c}\"..." : "&Edit the campaign shown (pick it in the Book list)";
    }
    private void menuCampaignsNew_Click(object? sender, EventArgs e) => NewCampaign(null);
    private void menuCampaignsCopy_Click(object? sender, EventArgs e) => NewCampaign(_campaignBook ? _campaign : null);
    private void menuCampaignsEdit_Click(object? sender, EventArgs e) => EditCampaign();
    private void menuCampaignsFolder_Click(object? sender, EventArgs e)
    {
        if( _catalog is null ) return;
        string dir = Path.Combine(GslRoot.Find(), "DynamicTheatre", _catalog.Map, "Campaigns");
        Directory.CreateDirectory(dir);
        OpenFolder(dir);
    }

    /// <summary>A new campaign for the map shown: a copy of copyFrom's Campaign.lua (none: a starter file), an empty save
    /// (its first session starts the war fresh). Opens the new Campaign.lua in the editor.</summary>
    private void NewCampaign(string? copyFrom)
    {
        if( _catalog is null ) return;
        string map = _catalog.Map;
        string copyText = copyFrom != null && File.Exists(CampaignPlan.CampaignLua(GslRoot.Find(), map, copyFrom))
            ? $"a copy of '{copyFrom}'s settings" : "a starter settings file";
        using var dlg = new GreenFlashSoftware.WinForms.PromptForm("New campaign",
            $"Name of the new {map} campaign (letters, digits, - and _).\r\nIt starts with {copyText}:");
        if( dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dlg.Value) ) return;
        string name = dlg.Value.Trim();
        string lua;
        try { lua = CampaignPlan.NewCampaign(GslRoot.Find(), map, name, copyFrom); }
        catch( Exception ex ) when( ex is IOException or UnauthorizedAccessException )
        {
            MessageBox.Show(this, ex.Message, "Campaign not created", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        FillBooks(); // (it is in the Book list now)
        _status.Text = $"Campaign '{name}' created for {map} -- its first session starts the war fresh. Play it: Next flight > Change...";
        OpenInEditor(lua);
    }

    /// <summary>Opens the campaign shown's Campaign.lua in the editor; none yet: offers a starter file.</summary>
    private void EditCampaign()
    {
        if( _catalog is null || !_campaignBook || _campaign is null ) return;
        string root = GslRoot.Find(), lua = CampaignPlan.CampaignLua(root, _catalog.Map, _campaign);
        if( !File.Exists(lua) )
        {
            if( MessageBox.Show(this, $"'{_campaign}' has no Campaign.lua yet -- it uses Theatre.lua as it is.\r\n\r\n" +
                    "Create a starter file to edit (nothing in it changes the campaign until you uncomment a setting)?",
                    "Edit campaign", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes ) return;
            try { CampaignPlan.WriteStarter(root, _catalog.Map, _campaign); }
            catch( Exception ex ) when( ex is IOException or UnauthorizedAccessException )
            {
                MessageBox.Show(this, ex.Message, "Campaign.lua not created", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
        }
        OpenInEditor(lua);
    }

    /// <summary>Opens a file for editing: Notepad++ when it is installed; otherwise Windows' editor for its type (the "edit"
    /// verb -- never "open": a .lua could be run); no editor registered: Notepad. (From the launcher, 2026-12-19.)</summary>
    private static void OpenInEditor(string file)
    {
        string notepadPP = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Notepad++", "notepad++.exe");
        if( File.Exists(notepadPP) )
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(notepadPP, $"\"{file}\"") { UseShellExecute = false });
            return;
        }
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(file) { UseShellExecute = true, Verb = "edit" }); }
        catch( System.ComponentModel.Win32Exception )
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("notepad.exe", $"\"{file}\"") { UseShellExecute = true });
        }
    }

    /// <summary>2026-12-19: the mission's BUILT chapter, at once (the Briefing button rewrites it first); not built yet: built.</summary>
    private async Task ShowBriefingAsync(string mission)
    {
        string? chapter = BookBuilder.ChapterPath(BookDir, mission);
        if( chapter is null ) { await BuildAsync(mission); return; }
        await ShowAsync(chapter);
        _view = View.Book;
    }

    /// <summary>2026-12-19 (George): the book's table of contents (the master page); no book yet: the page that says so.</summary>
    private async Task ShowContentsAsync()
    {
        if( _catalog is null ) { _status.Text = "Load a catalog first."; return; }
        string master = Path.Combine(BookDir, BookBuilder.MasterName + ".html");
        if( File.Exists(master) ) { await ShowAsync(master); _view = View.Book; }
        else { await ShowNoBookAsync(_catalog.Map, _catalog.Missions.Count, BookDir); _view = View.None; }
    }
    private void MainForm_Shown(object? sender, EventArgs e) => StartUp();
    private void MainForm_FormClosed(object? sender, FormClosedEventArgs e) { _watcher?.Dispose(); _nextWatcher?.Dispose(); _settle.Dispose(); _images.Dispose(); _overview.Dispose(); }

    private const string CampaignPrefix = "Campaign: ";

    /// <summary>2026-12-19 (George): the Book list -- "Missions" + each campaign of the map shown (Theatre.lua's own +
    /// Campaigns\*), the one shown selected. (Was the Book menu's Missions book / Campaign book.)</summary>
    private void FillBooks()
    {
        List<string> names;
        try { names = _catalog is null ? new() : CampaignPlan.List(GslRoot.Find(), _catalog.Map); }
        catch( Exception ex ) { names = new(); _status.Text = "Campaigns not read: " + ex.Message; }
        _fillingBook = true;
        _book.Items.Clear();
        _book.Items.Add("Missions");
        foreach( var n in names ) _book.Items.Add(CampaignPrefix + n);
        _book.SelectedItem = _campaignBook && _campaign != null ? CampaignPrefix + _campaign : "Missions";
        if( _book.SelectedIndex < 0 ) _book.SelectedIndex = 0;
        _fillingBook = false;
    }

    private async void _settle_Tick(object? sender, EventArgs e)
    {
        _settle.Stop();
        if( _catalogChanged && _cts is null ) { _catalogChanged = false; _saveChanged = false; LiveCatalogChanged(); } // (that also updates the book)
        else if( _saveChanged && _cts is null )
        {
            _saveChanged = false;
            await AutoUpdateBookAsync(); // 2026-12-16: only the chapters whose Status changed
            if( await ShowWonBriefingAsync() ) return; // 2026-12-20: the mission flown was just won -> its briefing
        }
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

    /// <summary>2026-12-19 (George): File > Settings (was Tools > Preferences + the DCS options of Tools > DCS Settings) --
    /// the folders and Follow DCS (the app's settings) and the DCS options (Saved Games\DCS\GreenFlashSoftware\Settings.json,
    /// read by the Lua at the next mission load). Reloads the catalog if its path changed, refreshes the live page.</summary>
    private async Task ShowSettingsAsync()
    {
        string file = Path.Combine(GslRoot.GreenFlashDir, "Settings.json");
        var cur = new Dictionary<string, JsonElement>();
        try { if( File.Exists(file) ) cur = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(File.ReadAllText(file)) ?? new(); }
        catch( Exception ) { /* unreadable: start from defaults */ }
        using var f = new SettingsForm(_settings, cur);
        if( f.ShowDialog(this) != DialogResult.OK ) return;
        string oldCatalog = _settings.CatalogPath;
        f.ApplyTo(_settings);
        _settings.Save();
        try
        {
            Directory.CreateDirectory(GslRoot.GreenFlashDir);
            File.WriteAllText(file, JsonSerializer.Serialize(f.DcsValues(), new JsonSerializerOptions { WriteIndented = true }));
            _status.Text = "Settings saved -- the DCS options apply from the next mission load.";
        }
        catch( Exception ex ) { MessageBox.Show(this, ex.Message, "DCS options not saved", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        if( !string.Equals(oldCatalog, _settings.CatalogPath, StringComparison.OrdinalIgnoreCase) ) LoadCatalog(_settings.CatalogPath, quiet: false);
        await RefreshAsync(); // (the paths change the Battlefield and Intel pages)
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
            // 2026-12-19 (George): another map -> the OTHER map's campaign book is not this map's: back to its Missions book
            // FIRST (it used to be reset after the page was chosen: the Gulf showed "no book yet" -- it looked for the
            // Caucasus campaign's book in the Gulf folder). FollowPlayModeAsync then opens this map's campaign book if its mode says.
            if( oldMap != null && !string.Equals(oldMap, _catalog.Map, StringComparison.OrdinalIgnoreCase) )
            {
                _campaignBook = false;
                _campaign = null;
                _campaignCat = null;
            }
            // 2026-12-11: a catalog for ANOTHER map: the page shown belongs to the old map -- replaced by a note
            // 2026-12-19 (George): also at START -- the book shows by itself (no "View" any more)
            if( oldMap is null || !string.Equals(oldMap, _catalog.Map, StringComparison.OrdinalIgnoreCase) )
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
                    _ = ShowNoBookAsync(_catalog.Map, _catalog.Missions.Count, BookDir);
                    _view = View.None;
                }
            }
            if( (oldMap is null || !string.Equals(oldMap, _catalog.Map, StringComparison.OrdinalIgnoreCase))
                && _settings.MissionByMap.TryGetValue(_catalog.Map, out var remembered) ) keep = remembered; // 2026-12-19
            _fillingMissions = true; // 2026-12-19: (re)filling the list opens no page
            _missions.Items.Clear();
            foreach( var m in _catalog.Missions ) _missions.Items.Add(m.Name);
            if( keep != null && _missions.Items.Contains(keep) ) _missions.SelectedItem = keep;
            else if( _missions.Items.Count > 0 ) _missions.SelectedIndex = 0;
            _fillingMissions = false;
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
        WatchNextFlight(); // 2026-12-25
        string? path = _settings.Map.Length > 0 ? MapCatalogPath(_settings.Map) : null;
        if( _live != null && string.Equals(_live.Map, _settings.Map, StringComparison.OrdinalIgnoreCase) ) path = _settings.CatalogPath;
        LoadCatalog(path != null && File.Exists(path) ? path : _settings.CatalogPath, quiet: true);
        _ = FollowPlayModeAsync(); // 2026-12-19 (George): the book the map's play mode says (Next flight > Change...)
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
    private async Task SwitchBookAsync(string? campaign)
    {
        if( _cts != null ) { _status.Text = "Busy -- wait for the current job to finish, or Cancel it."; FillBooks(); return; }
        _campaignBook = campaign != null;
        _campaign = campaign;
        _campaignCat = null;
        FillBooks(); // 2026-12-19: the View row's Book list shows it
        if( _campaignBook && RefreshCampaign() is { Stages.Count: 0 } )
            _status.Text = $"Campaign '{campaign}': no stages found (Conquest off, or none listed) -- the book has no missions.";
        UpdateBanner();
        await BuildAsync(null); // builds what changed (all of it, the first time), then shows it
    }

    /// <summary>2026-12-19 (George): NEXT FLIGHT > Change... -- what you fly next ON THE MAP SHOWN: its play mode and campaign
    /// (Data\PlayMode.json, one choice per map) and the aircraft / start / land base (NextFlight.json). The map itself is
    /// picked in the View row. Was Tools > DCS Settings (2026-12-16); the launcher no longer chooses the play mode.</summary>
    private async Task ShowNextSessionAsync()
    {
        Dictionary<string, object?> nf;
        try { nf = ReadNextFlightFields(); }
        catch( IOException ex ) { MessageBox.Show(this, ex.Message, "Next flight", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; } // 2026-12-25
        var modes = ReadPlayModes();
        string map0 = _catalog?.Map ?? _settings.Map;
        if( map0.Length == 0 ) { _status.Text = "No map shown yet -- DCS writes the catalog at the first session."; return; }
        using var dlg = new NextFlightForm(map0,
            m => modes.TryGetValue(m, out var v) ? v : ("Missions", ""),
            m => { try { return CampaignPlan.List(GslRoot.Find(), m); } catch( Exception ) { return new List<string>(); } },
            BasesFor, NfText(nf, "LandBase", ""), NfText(nf, "LandBaseMap", ""), NfText(nf, "Start", "Land"),
            ReadUniversalAircraft(), NfText(nf, "Side", "blue"), NfText(nf, "Aircraft", "FA-18C_hornet"),
            CarriersFor, NfText(nf, "Carrier", ""), NfText(nf, "CarrierMap", "")); // 2026-12-23: which carrier
        if( dlg.ShowDialog(this) != DialogResult.OK ) return;
        try
        {
            WritePlayMode(dlg.Map, dlg.Mode, dlg.Campaign);
            var nf2 = ReadNextFlightFields();
            if( dlg.LandBase.Length > 0 ) { nf2["LandBase"] = dlg.LandBase; nf2["LandBaseMap"] = dlg.Map; }
            else { nf2.Remove("LandBase"); nf2.Remove("LandBaseMap"); }
            nf2["Start"] = dlg.Start;
            if( dlg.Start == "Carrier" && dlg.Carrier.Length > 0 ) { nf2["Carrier"] = dlg.Carrier; nf2["CarrierMap"] = dlg.Map; }
            else { nf2.Remove("Carrier"); nf2.Remove("CarrierMap"); } // 2026-12-23: none = the side's default carrier
            nf2["Side"] = dlg.Side;
            nf2["Aircraft"] = dlg.Aircraft;
            WriteNextFlightFields(nf2);
            _settings.PlayerSide = dlg.Side; // (the Battlefield's "hostile" is the other side)
            _settings.Save();
            _status.Text = $"Next flight saved -- {dlg.Map}, {dlg.Mode} mode: it applies from the next mission load.";
        }
        catch( Exception ex ) { MessageBox.Show(this, ex.Message, "Next flight not saved", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        UpdatePlayLabel();
        await FollowPlayModeAsync(); // ... and the play mode
        // 2026-12-25 (George): the page shown was made for the aircraft / side before -> as a click on Briefing
        if( _cts is null && _missions.SelectedItem is string shown ) await BuildAsync(shown); // (what that click does)
    }

    /// <summary>2026-12-19 (George): the book shown follows the next session's choice for the map shown -- Campaign mode: that
    /// campaign's Campaign book; Missions / Practice: the Missions book. (Book > Missions / Campaign book still browse freely.)</summary>
    private async Task FollowPlayModeAsync()
    {
        if( _catalog is null ) return;
        var (mode, campaign) = ReadPlayModes().TryGetValue(_catalog.Map, out var v) ? v : ("Missions", "");
        string? want = mode == "Campaign" && campaign.Length > 0 ? campaign : null;
        if( want is null ? !_campaignBook : _campaignBook && string.Equals(_campaign, want, StringComparison.OrdinalIgnoreCase) ) return;
        await SwitchBookAsync(want);
    }

    /// <summary>2026-12-24: a NextFlight.json field that is an object, as an editable copy (empty when missing).</summary>
    private static JsonObject NfObject(Dictionary<string, object?> nf, string key) =>
        nf.TryGetValue(key, out var v) && v is JsonElement { ValueKind: JsonValueKind.Object } el
            && JsonNode.Parse(el.GetRawText()) is JsonObject o ? o
        : v is JsonObject put ? (JsonObject)put.DeepClone() // 2026-12-25: already changed in memory (several settings in one click)
        : new JsonObject();

    private static string NfText(Dictionary<string, object?> nf, string key, string def) =>
        nf.TryGetValue(key, out var v) && v is JsonElement el && el.ValueKind == JsonValueKind.String ? el.GetString() ?? def
        : v is JsonElement num && num.ValueKind == JsonValueKind.Number ? num.GetRawText() // 2026-12-23: e.g. "LaserCode": 1688
        : v is int i ? i.ToString() : v as string ?? def;

    /// <summary>2026-12-23 (George): every valid carrier of a side = BasicCarrier.lua's CARRIER_CONFIGS (Name, Side; Jets = false
    /// = no jets, e.g. the LHA / LHD) -- shown "CVN-75 Harry S. Truman  [CVN_75]"; the Lua gives the player's carrier that type.
    /// 2026-12-23: only the types THIS DCS has (UnitTypes.json, <see cref="InstalledUnitTypes"/>).</summary>
    private List<string> CarriersFor(string map, string side)
    {
        try
        {
            string file = Path.Combine(GslRoot.Find(), "BasicCarrier.lua");
            if( !File.Exists(file) ) return new();
            HashSet<string>? installed = InstalledUnitTypes();
            var list = new List<string>();
            foreach( System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(file),
                @"\[""(\w+)""\]\s*=\s*\{([^}]*)\}") )
            {
                string body = m.Groups[2].Value;
                string? name = System.Text.RegularExpressions.Regex.Match(body, @"Name\s*=\s*""([^""]+)""") is { Success: true } n ? n.Groups[1].Value : null;
                string? sd = System.Text.RegularExpressions.Regex.Match(body, @"Side\s*=\s*""(\w+)""") is { Success: true } s ? s.Groups[1].Value : null;
                if( name is null || !string.Equals(sd, side, StringComparison.OrdinalIgnoreCase) ) continue;
                if( System.Text.RegularExpressions.Regex.IsMatch(body, @"Jets\s*=\s*false") ) continue;
                if( installed != null && !installed.Contains(m.Groups[1].Value) ) continue; // 2026-12-23: not in this DCS
                list.Add($"{name}  [{m.Groups[1].Value}]");
            }
            return list;
        }
        catch( Exception ) { return new(); }
    }

    /// <summary>2026-12-23 (George): every unit type THIS DCS knows (core, modules, mods) -- UnitTypes.json, which the
    /// DT_UnitTypes hook rewrites at every DCS start: Saved Games\DCS\GreenFlashSoftware\Data\ (installed), else
    /// Saved Games\DCS\DynamicTheatre\ (development). null = no file (the hook not installed): nothing is filtered.</summary>
    private static HashSet<string>? InstalledUnitTypes()
    {
        try
        {
            var dcs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Saved Games", "DCS");
            var path = Path.Combine(dcs, "GreenFlashSoftware", "Data", "UnitTypes.json");
            if( !File.Exists(path) ) path = Path.Combine(dcs, "DynamicTheatre", "UnitTypes.json");
            if( !File.Exists(path) || JsonNode.Parse(File.ReadAllText(path))?["Units"] is not JsonArray units ) return null;
            var set = new HashSet<string>(StringComparer.Ordinal);
            foreach( var u in units )
                if( (string?)u?["Type"] is { Length: > 0 } t ) set.Add(t);
            return set.Count > 0 ? set : null;
        }
        catch( Exception ) { return null; }
    }

    /// <summary>2026-12-19: our side's airfields on a map (its catalog: the one shown, else Data\Catalogs\&lt;Map&gt;.json).</summary>
    private List<string> BasesFor(string map)
    {
        MissionCatalog? c = _catalog != null && string.Equals(_catalog.Map, map, StringComparison.OrdinalIgnoreCase) ? _catalog : null;
        try { if( c is null && File.Exists(MapCatalogPath(map)) ) c = MissionCatalog.Load(MapCatalogPath(map)); }
        catch( Exception ) { /* unreadable: no bases offered */ }
        return (c?.Airbases ?? new()).Where(ab => string.Equals(ab.Side, _settings.PlayerSide, StringComparison.OrdinalIgnoreCase))
            .Select(ab => ab.Name).ToList();
    }

    /// <summary>2026-12-19 (George): Data\PlayMode.json, ONE CHOICE PER MAP -- { "Maps": { "&lt;Map&gt;": { "Mode", "Campaign" } } }
    /// (CSG_Bootstrap.lua reads the entry of the map DCS loads). The launcher's old one-map form { Map, Campaign, Mode } is read too.</summary>
    private string PlayModePath => Path.Combine(DataDir, "PlayMode.json");

    private Dictionary<string, (string Mode, string Campaign)> ReadPlayModes()
    {
        var d = new Dictionary<string, (string Mode, string Campaign)>(StringComparer.OrdinalIgnoreCase);
        try
        {
            if( !File.Exists(PlayModePath) || JsonNode.Parse(File.ReadAllText(PlayModePath)) is not JsonObject root ) return d;
            if( root["Maps"] is JsonObject maps )
            {
                foreach( var kv in maps )
                    if( kv.Value is JsonObject e )
                        d[kv.Key] = ((string?)e["Mode"] ?? "Missions", (string?)e["Campaign"] ?? "");
            }
            else if( (string?)root["Map"] is { Length: > 0 } m ) d[m] = ((string?)root["Mode"] ?? "Missions", (string?)root["Campaign"] ?? "");
        }
        catch( Exception ) { /* unreadable: every map in Missions mode */ }
        return d;
    }

    private void WritePlayMode(string map, string mode, string campaign)
    {
        var all = ReadPlayModes();
        all[map] = (mode, campaign);
        var maps = new JsonObject();
        foreach( var kv in all.OrderBy(k => k.Key) )
        {
            var e = new JsonObject { ["Mode"] = kv.Value.Mode };
            if( kv.Value.Mode == "Campaign" && kv.Value.Campaign.Length > 0 ) e["Campaign"] = kv.Value.Campaign;
            maps[kv.Key] = e;
        }
        string tmp = PlayModePath + ".tmp"; // (DCS never reads half a file)
        File.WriteAllText(tmp, new JsonObject { ["Maps"] = maps }.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        File.Move(tmp, PlayModePath, true);
    }

    /// <summary>2026-12-19: the toolbar line -- what the next session flies: map, play mode (campaign), aircraft and start.</summary>
    private void UpdatePlayLabel()
    {
        string map = _catalog?.Map ?? _settings.Map;
        if( map.Length == 0 ) { labelPlay.Text = "(no map yet)"; return; }
        var (mode, campaign) = ReadPlayModes().TryGetValue(map, out var v) ? v : ("Missions", "");
        Dictionary<string, object?> nf;
        try { nf = ReadNextFlightFields(); }
        catch( IOException ex ) { _status.Text = ex.Message; return; } // 2026-12-25: (the line keeps what it said)
        string start = NfText(nf, "Start", "Land") == "Carrier" ? "from the carrier"
            : string.Equals(NfText(nf, "LandBaseMap", ""), map, StringComparison.OrdinalIgnoreCase) && NfText(nf, "LandBase", "").Length > 0
                ? "from " + NfText(nf, "LandBase", "") : "from land";
        string mission = NfText(nf, "Mission", "");
        // 2026-12-19 (George): the choice stays until he changes it (a flight no longer uses it up)
        bool picked = mission.Length > 0 && string.Equals(NfText(nf, "Map", ""), map, StringComparison.OrdinalIgnoreCase);
        string slot = NfText(nf, "Slot", "");
        string next = picked ? $"{mission}{(slot.Length > 0 ? " (" + slot + ")" : "")}" : "";
        // 2026-12-19 (George): a THREAT-FIX return (the Lua: WriteThreatReturn -- By = "Threat fix: <fix> first") -- the fix
        // mission is flown FIRST, then this one: "Threat SEAD first, then Island Strike Package"
        if( picked && nf.TryGetValue("ThreatFix", out var tf) && tf is JsonElement tfe && tfe.ValueKind == JsonValueKind.True )
        {
            string by = NfText(nf, "By", "");
            string fix = by.StartsWith("Threat fix: ", StringComparison.Ordinal) ? by["Threat fix: ".Length..] : by;
            if( fix.EndsWith(" first", StringComparison.Ordinal) ) fix = fix[..^" first".Length];
            if( fix.Length > 0 ) next = $"{fix} first, then {next}";
        }
        labelPlay.Text = $"{map}  \u00B7  {mode} mode{(mode == "Campaign" && campaign.Length > 0 ? " (" + campaign + ")" : "")}" +
                         (next.Length > 0 ? $"  \u00B7  {next}" : "") +
                         $"  \u00B7  {NfText(nf, "Aircraft", "FA-18C_hornet")} {start}";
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
        HtmlBookRenderer.Stages = null;
        if( _campaignBook ) // the campaign's own save; 2026-12-25: + its stages (the Fly button: only on missions open now)
        {
            RefreshCampaign();
            HtmlBookRenderer.Progress = _campaignPlan?.Save;
            HtmlBookRenderer.Stages = _campaignPlan?.Stages;
            return;
        }
        try { HtmlBookRenderer.Progress = _catalog is null ? null : LoadCampaign(_catalog).save; }
        catch( Exception ex ) { HtmlBookRenderer.Progress = null; _status.Text = "Campaign save not read (no Status panels): " + ex.Message; }
    }

    /// <summary>2026-12-12 (George): PLAY changed the catalog (a pick, a side, the place a briefing names) -- the chapters it
    /// touched are rebuilt by themselves. YOUR edits (a mission file, slots, a new Mission Book: the amber banner) wait for
    /// Build.</summary>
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

    /// <summary>The maps: every Data\Catalogs\&lt;Map&gt;.json and the live map (the View row lists them).</summary>
    private void FillMaps()
    {
        var maps = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        if( Directory.Exists(CatalogsDir) )
            foreach( string f in Directory.GetFiles(CatalogsDir, "*.json") ) maps.Add(Path.GetFileNameWithoutExtension(f));
        if( _live is { Map.Length: > 0 } ) maps.Add(_live.Map);
        if( _catalog is { Map.Length: > 0 } ) maps.Add(_catalog.Map);
        _maps = maps.ToList();
        _fillingMaps = true; // 2026-12-19: the View row's Map list
        _map.Items.Clear();
        foreach( string m in _maps ) _map.Items.Add(m);
        if( _catalog != null ) _map.SelectedItem = _maps.FirstOrDefault(m => string.Equals(m, _catalog.Map, StringComparison.OrdinalIgnoreCase));
        _fillingMaps = false;
        FillBooks();
        UpdatePlayLabel();
    }

    /// <summary>A map picked (the View row): its catalog (the live one if DCS loaded that map last -- the newest), remembered.</summary>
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
            if( !st.Built ) text = $"No {_catalog.Map} book yet -- Build now makes it.";
            else if( st.Unknown ) text = $"The {_catalog.Map} book was built by an older Mission Book: it cannot tell what changed since. Build it once.";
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
                // 2026-12-23 (George): the Original Issue PDFs sit in their own "<Map> Original Issue <date>" folder -- look in
                // every folder under the books folder (Docs\Book), not only at the top of this map's book folder
                string? booksDir = Directory.GetParent(BookDir)?.FullName ?? BookDir;
                var original = Directory.Exists(booksDir)
                    ? Directory.GetFiles(booksDir, $"Original Issue {_catalog.Map}*.pdf", SearchOption.AllDirectories)
                        .Select(f => new FileInfo(f)).OrderByDescending(f => f.LastWriteTime).FirstOrDefault()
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
        // 2026-12-19 (George): ALL three rows (View, Next flight, Pages) and the banner's Build button -- the Map / Book lists
        // stayed live while a book was building (only the Pages row was disabled); one long job at a time
        foreach( var bar in new ToolStrip?[] { _barView, _barFly, _bar } ) if( bar != null ) bar.Enabled = !on;
        if( MainMenuStrip != null ) MainMenuStrip.Enabled = !on;
        _bannerBuild.Enabled = !on;
        _bannerBuild.Visible = !on; // 2026-12-23 (George): hidden while a build runs (disabled, it still looked clickable)
        UseWaitCursor = on;           // the wait cursor everywhere (Cancel still clicks)
        _cancel.Text = on ? "Cancel the build" : "Cancel";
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
            {
                _fillingMissions = true; // (this Intel Update opens below -- the pick itself opens nothing)
                _missions.SelectedItem = active; // (FillSites resets the site list to "Game's pick")
                _fillingMissions = false;
            }
            if( active != null && active != _lastActive ) // 2026-12-20: its wins so far -- a new one later means it was won now
                _winBaseline = (active, save.Milestones.GetValueOrDefault(active)?.Count(e => e.Event == "Completed") ?? 0);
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
        _fillingSites = true; // 2026-12-19: filling the list opens no page
        _sites.Items.Clear();
        _sites.Items.Add("Game's pick");
        var m = _catalog?.Missions.FirstOrDefault(x => x.Name == _missions.SelectedItem as string);
        if( m != null )
            for( int i = 0; i < m.Sites.Count; i++ ) _sites.Items.Add($"Site {i + 1}: {m.Sites[i].Name}");
        _sites.SelectedIndex = 0;
        _sites.Enabled = _sites.Items.Count > 2;
        _fillingSites = false;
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
        _watcher.Renamed += (s, e) => changed(s, e); // 2026-12-19 (George): the Lua saves via .tmp + rename -- a rename was never seen
        _watcher.EnableRaisingEvents = true;
    }

    /// <summary>2026-12-20 (George): Follow DCS -- the mission DCS was flying has a NEW "Completed" milestone in the save
    /// (written after the safe landing) -> its briefing, as the Briefing button shows it (the chapter rewritten: its Status).
    /// True if shown.</summary>
    private async Task<bool> ShowWonBriefingAsync()
    {
        var (mission, before) = _winBaseline;
        if( !_settings.FollowDcs || mission is null || _catalog is null || _cts != null ) return false;
        int now;
        try { now = LoadCampaign().save.Milestones.GetValueOrDefault(mission)?.Count(e => e.Event == "Completed") ?? 0; }
        catch( Exception ) { return false; } // (caught mid-write: the next change looks again)
        if( now <= before ) return false;
        _winBaseline = (mission, now);
        if( _missions.Items.Contains(mission) ) { _fillingMissions = true; _missions.SelectedItem = mission; _fillingMissions = false; }
        await BuildAsync(mission);
        return true;
    }

    /// <summary>2026-12-08: rebuilds the live page on screen (the Book is pre-mission: not rebuilt).</summary>
    private async Task RefreshAsync()
    {
        if( _cts != null ) { _settle.Start(); return; } // a book build is running: refresh after it
        await UpdateKneeboardAsync(); // 2026-12-09: whatever the app shows, the kneeboard follows the mission being flown
        // 2026-12-20 (George): a mission DCS starts opens its Intel Update from ANY page (was: not from the book)
        if( _settings.FollowDcs && ActiveMissionChanged() ) { await BuildIntelAsync(quiet: true); return; }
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
        // 2026-12-11: play modes -- the catalog names the save (Saves\<map>\<campaign>\<Mode>.json); Practice has none
        string savePath = SavePathFor(cat); // 2026-12-21: one place (Reset uses it too)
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
        // 2026-12-12 (George): a mission page's settings and its Fly button (2026-12-25) -> NextFlight.json; each page shows the next flight
        _web.CoreWebView2.WebMessageReceived += OnWebMessage;
        _web.CoreWebView2.NavigationCompleted += (_, _) => { SyncViewButtons(); UpdatePlayLabel(); _ = ShowNextFlightAsync(); }; // 2026-12-21: + the view buttons
    }

    /// <summary>2026-12-21: the campaign save the catalog names (Saves\<map>\<campaign>\<Mode>.json), else the old name.</summary>
    private string SavePathFor(MissionCatalog cat)
    {
        string campaign = string.Concat(cat.Campaign.Select(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_' ? ch : '_'));
        return !string.IsNullOrEmpty(cat.SaveFile)
            ? Path.Combine(DataDir, cat.SaveFile.Replace('/', Path.DirectorySeparatorChar))
            : Path.Combine(DataDir, $"Persistence_{cat.Map}_{campaign}.json");
    }

    // ---------------------------------------------------------------------------------------------------------------
    // 2026-12-21 (George): the DATA menu -- one mission, the whole campaign, or the next-flight choice. "Back up first"
    // (ticked by default): a copy beside the file, <file>.<yyyyMMdd-HHmmss>.bak. DCS holds the save while a mission is
    // loaded and would write it back -- the confirmation says so.
    // ---------------------------------------------------------------------------------------------------------------
    private bool ConfirmReset(string what)
    {
        bool dcs = System.Diagnostics.Process.GetProcessesByName("DCS").Length > 0;
        string text = what + (menuResetBackup.Checked ? "\n\nA dated .bak copy is made first." : "\n\nNO backup is made (Back up first is off).")
            + (dcs ? "\n\nDCS is running: be sure NO mission is loaded (DCS would write the old data back)." : "");
        return MessageBox.Show(this, text, "Reset", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) == DialogResult.OK;
    }

    /// <summary>The dated copy (when Back up first is ticked); false: the copy failed (nothing is reset).</summary>
    private bool BackUp(string path)
    {
        if( !menuResetBackup.Checked || !File.Exists(path) ) return true;
        try { File.Copy(path, $"{path}.{DateTime.Now:yyyyMMdd-HHmmss}.bak"); return true; }
        catch( Exception ex ) { MessageBox.Show(this, "Backup failed -- nothing reset:\n" + ex.Message, "Reset"); return false; }
    }

    private async void menuResetMission_Click(object? sender, EventArgs e)
    {
        if( _catalog is null || _missions.SelectedItem is not string mission ) { _status.Text = "Pick a mission first (Mission list)."; return; }
        string path = SavePathFor(_catalog);
        if( !File.Exists(path) ) { _status.Text = $"No save for this campaign -- '{mission}' has nothing to reset."; return; }
        if( !ConfirmReset($"Reset '{mission}' in the {_catalog.Map} campaign '{_catalog.Campaign}'?\n\nIts won / in-progress status, " +
                "milestones, pilot records and chosen place are cleared, so it can be flown again. Destroyed targets STAY destroyed.") ) return;
        if( !BackUp(path) ) return;
        try
        {
            var root = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
            int removed = 0;
            foreach( string key in new[] { "Missions", "Progress", "Milestones", "PicksDone", "Sites", "Played" } )
                if( root[key] is JsonObject o && o.Remove(mission) ) removed++;
            if( root["Played"] is JsonObject played ) // Played: pilot -> mission -> record
                foreach( var pilot in played.Select(kv => kv.Value).OfType<JsonObject>().ToList() )
                    if( pilot.Remove(mission) ) removed++;
            File.WriteAllText(path, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            _status.Text = removed > 0 ? $"'{mission}' reset ({removed} entries cleared)." : $"'{mission}' had nothing saved -- unchanged.";
            await BuildAsync(null); // its chapter changes (fly-next choices back)
        }
        catch( Exception ex ) { MessageBox.Show(this, "Reset failed:\n" + ex.Message, "Reset"); }
    }

    private async void menuResetCampaign_Click(object? sender, EventArgs e)
    {
        if( _catalog is null ) { _status.Text = "Load a catalog first."; return; }
        string path = SavePathFor(_catalog);
        if( !File.Exists(path) ) { _status.Text = "This campaign has no save -- it is already at the start."; return; }
        if( !ConfirmReset($"Start the {_catalog.Map} campaign '{_catalog.Campaign}' OVER?\n\nIts save is deleted: every mission, " +
                "destroyed target and captured base goes back to the start at the next mission load.") ) return;
        if( !BackUp(path) ) return;
        try { File.Delete(path); _status.Text = $"Campaign '{_catalog.Campaign}' reset."; await BuildAsync(null); }
        catch( Exception ex ) { MessageBox.Show(this, "Reset failed:\n" + ex.Message, "Reset"); }
    }

    /// <summary>2026-12-21 (George): Data > Campaigns > Back up the save now -- a dated copy, nothing else changes (safe
    /// mid-mission: the Lua saves by .tmp + rename, so the copy is the last complete save).</summary>
    private void menuDataBackupNow_Click(object? sender, EventArgs e)
    {
        if( _catalog is null ) { _status.Text = "Load a catalog first."; return; }
        string path = SavePathFor(_catalog);
        if( !File.Exists(path) ) { _status.Text = "This campaign has no save yet -- nothing to back up."; return; }
        try { string bak = $"{path}.{DateTime.Now:yyyyMMdd-HHmmss}.bak"; File.Copy(path, bak); _status.Text = "Backed up: " + Path.GetFileName(bak); }
        catch( Exception ex ) { MessageBox.Show(this, "Backup failed:\n" + ex.Message, "Back up"); }
    }

    /// <summary>2026-12-21 (George): Data > Campaigns > Restore a backup -- a .bak of THIS campaign's save becomes the live
    /// save (the current one backed up first, if ticked).</summary>
    private async void menuDataRestore_Click(object? sender, EventArgs e)
    {
        if( _catalog is null ) { _status.Text = "Load a catalog first."; return; }
        string path = SavePathFor(_catalog);
        using var dlg = new OpenFileDialog { Title = $"Restore the {_catalog.Map} campaign '{_catalog.Campaign}' from a backup",
            InitialDirectory = Path.GetDirectoryName(path), Filter = $"Backups of {Path.GetFileName(path)}|{Path.GetFileName(path)}.*.bak|All backups (*.bak)|*.bak" };
        if( dlg.ShowDialog(this) != DialogResult.OK ) return;
        if( !ConfirmReset($"Restore the {_catalog.Map} campaign '{_catalog.Campaign}' from\n{Path.GetFileName(dlg.FileName)}?\n\n" +
                "The whole campaign goes back to that backup (every mission, target and base).") ) return;
        if( !BackUp(path) ) return;
        try { File.Copy(dlg.FileName, path, overwrite: true); _status.Text = "Restored from " + Path.GetFileName(dlg.FileName) + "."; await BuildAsync(null); }
        catch( Exception ex ) { MessageBox.Show(this, "Restore failed:\n" + ex.Message, "Restore"); }
    }

    private void menuResetNextFlight_Click(object? sender, EventArgs e)
    {
        if( !File.Exists(NextFlightFile) ) { _status.Text = "No next-flight choice to clear."; return; }
        // 2026-12-25 (George): the settings remembered per mission STAY (the whole file was deleted) -- unless it is unreadable
        Dictionary<string, object?>? keep = null;
        try { keep = ReadNextFlightFields().Where(kv => RememberedFields.Contains(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value); }
        catch( IOException ) { /* unreadable: only deleting it helps */ }
        if( !ConfirmReset(keep != null
                ? "Clear the next flight (mission, loadout, aircraft, start)?\n\nThe settings remembered for each mission stay."
                : "NextFlight.json cannot be read. Delete it?\n\nThe next flight AND the settings remembered for each mission are lost.") ) return;
        if( !BackUp(NextFlightFile) ) return;
        try
        {
            if( keep != null ) WriteNextFlightFields(keep); else File.Delete(NextFlightFile);
            _status.Text = "Next-flight choice cleared.";
            UpdatePlayLabel();
            _ = ShowNextFlightAsync();
        }
        catch( Exception ex ) { MessageBox.Show(this, "Clear failed:\n" + ex.Message, "Reset"); }
    }

    /// <summary>2026-12-12: Saved Games\DCS\GreenFlashSoftware\NextFlight.json { Map, Mission, Slot, Chosen } -- read by
    /// PlayerMissions when the player takes a slot (it writes "Used"). 2026-12-25 (George): Map / Mission / Slot change ONLY with
    /// the Fly button (and the Lua's threat-fix return); + Missions { "&lt;map&gt;": { "&lt;mission&gt;": { Loadout, Wingman,
    /// TwoHarpoons, LaserCode, LaserBy, Choices } } } = the settings remembered per mission (the Lua: MissionLib.BookSettings).</summary>
    private static string NextFlightFile => Path.Combine(GslRoot.GreenFlashDir, "NextFlight.json");

    /// <summary>The fields that are remembered settings, not the next flight. Missions = 2026-12-25; the others are the older
    /// ones (one per kind, for both maps): still read where a mission has nothing newer, never written any more.</summary>
    private static readonly string[] RememberedFields = { "Missions", "Wingmen", "WingmanTwoHarpoons", "Choices", "LaserCode", "LaserBy", "LaserMission" };

    /// <summary>2026-12-17: NextFlight.json as name -> value (empty: no file), so each part keeps the other's fields.
    /// 2026-12-25 (George): a file that cannot be read (DCS is writing it) is tried again, then an IOException -- it used to
    /// count as EMPTY, and the next save wiped every other setting. Never save after a failed read.</summary>
    private static Dictionary<string, object?> ReadNextFlightFields()
    {
        for( int attempt = 1; ; attempt++ )
        {
            try
            {
                if( !File.Exists(NextFlightFile) ) return new();
                var d = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(File.ReadAllText(NextFlightFile))
                    ?? throw new JsonException("it holds no settings");
                return d.ToDictionary(kv => kv.Key, kv => (object?)kv.Value);
            }
            catch( Exception ex ) when( ex is IOException or UnauthorizedAccessException or JsonException )
            {
                if( attempt >= 5 ) throw new IOException("NextFlight.json cannot be read, so nothing was saved. Try again; if it stays, use " +
                    "Data > Clear the next-flight choice. (" + ex.Message + ")", ex);
                Thread.Sleep(40);
            }
        }
    }

    /// <summary>2026-12-17: writes NextFlight.json (deleted when nothing is left in it). 2026-12-25: through a .tmp, then renamed
    /// -- DCS never reads half a file; tried again while DCS has it open.</summary>
    private static void WriteNextFlightFields(Dictionary<string, object?> d)
    {
        Directory.CreateDirectory(GslRoot.GreenFlashDir);
        if( d.Count == 0 ) { if( File.Exists(NextFlightFile) ) File.Delete(NextFlightFile); return; }
        string tmp = NextFlightFile + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(d, new JsonSerializerOptions { WriteIndented = true }));
        for( int attempt = 1; ; attempt++ )
        {
            try { File.Move(tmp, NextFlightFile, true); return; }
            catch( Exception ex ) when( ex is IOException or UnauthorizedAccessException && attempt < 5 ) { Thread.Sleep(40); }
        }
    }

    /// <summary>2026-12-25: the Lua changed NextFlight.json (or this app did) -> the toolbar line and the page show it.</summary>
    private void WatchNextFlight()
    {
        if( _nextWatcher != null || !Directory.Exists(GslRoot.GreenFlashDir) ) return;
        _nextWatcher = new FileSystemWatcher(GslRoot.GreenFlashDir, Path.GetFileName(NextFlightFile))
            { NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName, SynchronizingObject = this };
        FileSystemEventHandler changed = (_, _) => { UpdatePlayLabel(); _ = ShowNextFlightAsync(); };
        _nextWatcher.Changed += changed;
        _nextWatcher.Created += changed;
        _nextWatcher.Renamed += (s, e) => changed(s, e);
        _nextWatcher.EnableRaisingEvents = true;
    }

    /// <summary>2026-12-25 (George): the settings REMEMBERED for a mission of the map shown -- its own block, and where that has
    /// nothing: the older fields, and the loadout of the next flight. Fields: see NextFlightFile.</summary>
    private JsonObject SettingsOf(Dictionary<string, object?> nf, string mission)
    {
        var s = (NfObject(nf, "Missions")[_catalog?.Map ?? ""] as JsonObject)?[mission]?.DeepClone() as JsonObject ?? new JsonObject();
        if( !s.ContainsKey("Loadout") && IsNextFlight(nf, mission) && NfText(nf, "Slot", "") is { Length: > 0 } slot ) s["Loadout"] = slot;
        if( !s.ContainsKey("Wingman") && NfObject(nf, "Wingmen")[mission] is { } w ) s["Wingman"] = w.DeepClone();
        if( !s.ContainsKey("TwoHarpoons") && NfObject(nf, "WingmanTwoHarpoons")[mission] is { } two ) s["TwoHarpoons"] = two.DeepClone();
        if( !s.ContainsKey("Choices") && NfObject(nf, "Choices")[mission] is { } c ) s["Choices"] = c.DeepClone();
        if( !s.ContainsKey("LaserBy") && NfText(nf, "LaserMission", "") == mission )
        {
            if( int.TryParse(NfText(nf, "LaserCode", ""), out int code) ) s["LaserCode"] = code;
            s["LaserBy"] = NfText(nf, "LaserBy", "Preflight");
        }
        return s;
    }

    /// <summary>Is this mission (of the map shown) the next flight?</summary>
    private bool IsNextFlight(Dictionary<string, object?> nf, string mission) => mission.Length > 0 && NfText(nf, "Mission", "") == mission
        && string.Equals(NfText(nf, "Map", ""), _catalog?.Map ?? "", StringComparison.OrdinalIgnoreCase);

    /// <summary>2026-12-25 (George): one setting of a mission changed on its page -> remembered, at once. It never makes the
    /// mission the next flight; when it IS the next flight, a new loadout is that flight's too (Slot).</summary>
    private void Remember(string mission, Action<JsonObject> change, string said)
    {
        if( mission.Length == 0 || _catalog is null ) return;
        var d = ReadNextFlightFields();
        bool next = IsNextFlight(d, mission);
        PutSettings(d, mission, change);
        WriteNextFlightFields(d);
        _status.Text = said + (next ? "  (your next flight)" : $"  Remembered -- press Select for next flight to fly {mission} next.");
        UpdatePlayLabel();
        _ = ShowNextFlightAsync();
    }

    private void PutSettings(Dictionary<string, object?> d, string mission, Action<JsonObject> change)
    {
        var s = SettingsOf(d, mission);
        change(s);
        var all = NfObject(d, "Missions");
        if( all[_catalog!.Map] is not JsonObject map ) { map = new JsonObject(); all[_catalog.Map] = map; }
        map[mission] = s;
        d["Missions"] = all;
        if( IsNextFlight(d, mission) && (string?)s["Loadout"] is { Length: > 0 } loadout ) d["Slot"] = loadout;
    }

    /// <summary>2026-12-25: what the next session of the map shown plays (Data\PlayMode.json): its mode, campaign, save, and
    /// in Campaign mode the stages. Save null: not known (the catalog is from another mode's session).</summary>
    private (string Mode, string Campaign, CampaignSave? Save, List<CampaignStage>? Stages) NextPlay()
    {
        var (mode, campaign) = ReadPlayModes().TryGetValue(_catalog!.Map, out var v) ? v : ("Missions", "");
        if( mode == "Campaign" && campaign.Length > 0 )
        {
            var plan = CampaignPlan.Load(GslRoot.Find(), DataDir, _catalog.Map, campaign);
            return (mode, campaign, plan.Save, plan.Stages);
        }
        string path = SavePathFor(_catalog);
        return (mode, campaign, mode != "Practice" && _catalog.Mode == mode && File.Exists(path) ? CampaignSave.Load(path) : null, null);
    }

    /// <summary>2026-12-26 (George): what stops a mission (of the map shown) from being the next flight: the play mode / campaign,
    /// NoFlyReason, the side, the loadout. ONE check for the button (FlyAsync) and for every page shown (ShowNextFlightAsync).
    /// Nothing is written. Loadout: the one remembered, or the only one. Closed: NoFlyReason or our own ground (DCS picks another
    /// mission). 2026-12-26 (George): + our own ground (MissionEntry.OwnGround, the Lua's answer) -- Power Plant Strike said "Ready to
    /// Fly" and DCS refused it. Only from a catalog of the same play mode: another campaign has other owners.</summary>
    private (List<string> Missing, string Loadout, string? Closed) FlyCheck(MissionEntry m, Dictionary<string, object?> nf)
    {
        var missing = new List<string>();
        var play = NextPlay();
        string? closed = HtmlBookRenderer.NoFlyReason(m, play.Save, play.Stages);
        if( closed is null && !string.IsNullOrEmpty(m.OwnGround) && _catalog!.Mode == play.Mode )
            closed = $"Its target is on our own ground: {m.OwnGround} was ours in the last DCS session.";
        if( _campaignBook && (play.Mode != "Campaign" || !string.Equals(play.Campaign, _campaign, StringComparison.OrdinalIgnoreCase)) )
            missing.Add($"The next session on {_catalog!.Map} is not the campaign '{_campaign}' ({play.Mode} mode): choose it in Next flight > Change...");
        else if( closed != null ) missing.Add(closed);
        string side = NfText(nf, "Side", "blue");
        if( m.Side.Length > 0 && !string.Equals(m.Side, side, StringComparison.OrdinalIgnoreCase) )
            missing.Add($"This is a {m.Side} mission and you fly for {side}: change your side in Next flight > Change...");
        string loadout = (string?)SettingsOf(nf, m.Name)["Loadout"] ?? "";
        if( !m.Slots.Contains(loadout) ) loadout = m.Slots.Count == 1 ? m.Slots[0] : "";
        if( loadout.Length == 0 && m.Slots.Count > 0 ) missing.Add("Pick a loadout.");
        return (missing, loadout, closed);
    }

    /// <summary>2026-12-25 (George): the FLY button -- the only thing that sets the next flight. Checks everything it needs;
    /// something missing: the page says what, nothing is written. changes: the settings changed on the next flight's own page
    /// since it was chosen (they wait for this click).</summary>
    private async Task FlyAsync(string mission, bool laserBad, JsonElement changes)
    {
        var m = _catalog?.Missions.FirstOrDefault(x => x.Name == mission);
        if( _catalog is null || m is null ) { _status.Text = $"'{mission}' is not in the catalog shown."; return; }
        var missing = new List<string>();
        string note = "", loadout = "";
        try
        {
            var d = ReadNextFlightFields();
            if( changes.ValueKind == JsonValueKind.Array ) // (in memory: written below, only if nothing is missing)
                foreach( var c in changes.EnumerateArray() )
                    if( SettingOf(c) is { } set && set.Mission == mission ) PutSettings(d, mission, set.Change);
            (missing, loadout, _) = FlyCheck(m, d); // 2026-12-26: shared with ShowNextFlightAsync
            if( laserBad ) missing.Add("The fixed laser code is not valid for this loadout.");
            if( missing.Count == 0 )
            {
                foreach( var k in new[] { "Used", "ThreatFix", "By" } ) d.Remove(k); // 2026-12-17: + the Lua threat-fix return
                d["Map"] = _catalog.Map;
                d["Mission"] = mission;
                d["Slot"] = loadout;
                d["Chosen"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                PutSettings(d, mission, s => s["Loadout"] = loadout);
                WriteNextFlightFields(d);
                // (not a stop: which aircraft may take another type's loadout is the Lua's business)
                string type = m.SlotLoadouts.ElementAtOrDefault(m.Slots.IndexOf(loadout))?.Aircraft ?? "", mine = NfText(d, "Aircraft", "FA-18C_hornet");
                if( type.Length > 0 && !string.Equals(type, mine, StringComparison.OrdinalIgnoreCase) ) note = $"Note: this loadout is for the {type}; you chose the {mine}.";
            }
        }
        catch( Exception ex ) { missing.Add("Not saved: " + ex.Message); }
        _status.Text = missing.Count > 0 ? $"Next flight not changed -- {missing[0]}" : $"Next flight: {mission} -- {loadout}. {note}";
        UpdatePlayLabel();
        if( missing.Count == 0 ) await RunScriptAsync("if(window.mbSaved)mbSaved();"); // (else its changes stay waiting on the page)
        await ShowNextFlightAsync();
        await RunScriptAsync($"if(window.mbFlyMsg)mbFlyMsg({JsonSerializer.Serialize(mission)},{JsonSerializer.Serialize(missing.Count > 0 ? string.Join("\n", missing) : note)});");
    }

    /// <summary>2026-12-25 (George): a page's message -> the setting it changes: which mission, the change, what to say. Null: not
    /// a setting. REMEMBERED at once (Remember) -- the next flight's own page sends its changes with the button (FlyAsync).</summary>
    private static (string Mission, Action<JsonObject> Change, string Said)? SettingOf(JsonElement r)
    {
        string Text(string key) => r.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
        bool True(string key) => r.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.True;
        bool Has(string key) => r.TryGetProperty(key, out _);
        if( Has("Loadout") )
        {
            string loadout = Text("Loadout"), lm = Text("LoadoutMission");
            return (lm, s => s["Loadout"] = loadout, $"{lm}: {loadout}.");
        }
        if( Has("Wingman") ) // 2026-12-24: { Wingman: true | false, WingmanMission }
        {
            bool with = True("Wingman");
            string wm = Text("WingmanMission");
            return (wm, s => s["Wingman"] = with, with ? $"Wingman: an AI #2 flies {wm} with you." : $"Wingman: you fly {wm} alone.");
        }
        if( Has("TwoHarpoons") ) // 2026-12-25: { TwoHarpoons: true | false, WingmanMission }
        {
            bool two = True("TwoHarpoons");
            string hm = Text("WingmanMission");
            return (hm, s => s["TwoHarpoons"] = two, two ? $"Wingman: two Harpoons per order on {hm}." : $"Wingman: one Harpoon per order on {hm}.");
        }
        if( Has("Choice") ) // 2026-12-25: a mission's own choice (a radio group box) -- { Choice: "<Key>", ChoiceValue, ChoiceMission }
        {
            string key = Text("Choice"), value = Text("ChoiceValue"), cm = Text("ChoiceMission");
            if( key.Length == 0 ) return null;
            return (cm, s =>
            {
                if( s["Choices"] is not JsonObject mine ) { mine = new JsonObject(); s["Choices"] = mine; }
                mine[key] = value;
            }, $"{cm}: {key} = {value}.");
        }
        if( Has("Laser") ) // 2026-12-23: { Laser: "1688" | "" (Random), LaserBy: "Preflight" | "Radio", LaserMission }
        {
            string lm = Text("LaserMission");
            bool byRadio = Text("LaserBy") == "Radio", fixedCode = int.TryParse(Text("Laser"), out int code);
            return (lm, s =>
            {
                s["LaserCode"] = fixedCode ? code : "Random"; // (2026-12-25: said, not left out: the older LaserCode is then not used)
                s["LaserBy"] = byRadio ? "Radio" : "Preflight";
            }, $"Laser code {(fixedCode ? code.ToString() : "Random")} for {lm}, " +
                (byRadio ? "given by the designator on the radio." : "in the briefing (preflight)."));
        }
        return null;
    }

    private async void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            using var doc = JsonDocument.Parse(e.WebMessageAsJson);
            var r = doc.RootElement;
            string Text(string key) => r.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
            bool True(string key) => r.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.True;
            bool Has(string key) => r.TryGetProperty(key, out _);
            if( Has("Fly") ) { await FlyAsync(Text("Fly"), True("LaserBad"), r.TryGetProperty("Changes", out var ch) ? ch : default); return; } // 2026-12-25 (George)
            if( SettingOf(r) is { } set ) Remember(set.Mission, set.Change, set.Said); // everything else on a mission page is a setting
            else if( Has("Mission") ) // a page built before the Fly button (its circle was the choice)
                _status.Text = "This page is from an older Mission Book -- nothing was changed. Build the book once.";
        }
        catch( Exception ex ) { _status.Text = "Not saved: " + ex.Message; }
    }

    private async Task RunScriptAsync(string script)
    {
        try { await _web.CoreWebView2.ExecuteScriptAsync(script); }
        catch { /* no page yet, or a page without the script */ }
    }

    /// <summary>The page shown: the settings remembered for its missions, and the next flight (the bar under the header, the
    /// Fly button of that mission). 2026-12-25: was the loadout tick and one call per setting. 2026-12-26 (George): the next
    /// flight is checked as the button does (FlyCheck): not valid any more = its button is on again and its page says why. It only
    /// READS NextFlight.json.</summary>
    private async Task ShowNextFlightAsync()
    {
        if( _catalog is null ) return;
        Dictionary<string, object?> nf;
        try { nf = ReadNextFlightFields(); }
        catch( IOException ) { return; } // (caught mid-write: the page keeps what it shows; the watcher comes again)
        var all = new JsonObject();
        foreach( var m in _catalog.Missions ) all[m.Name] = SettingsOf(nf, m.Name);
        await RunScriptAsync($"if(window.mbSettings)mbSettings({all.ToJsonString()});");
        string mission = NfText(nf, "Mission", ""), map = NfText(nf, "Map", ""), slot = NfText(nf, "Slot", ""), text, why = "";
        bool here = IsNextFlight(nf, mission);
        if( mission.Length == 0 ) text = "Next flight: none chosen -- DCS picks a mission.";
        else
        {
            text = $"Next flight: {mission}{(slot.Length > 0 ? " \u2014 " + slot : "")}{(here ? "" : $" (on {map})")}";
            if( nf.TryGetValue("ThreatFix", out var tf) && tf is JsonElement { ValueKind: JsonValueKind.True } )
                text += $"  ({NfText(nf, "By", "after its threat fix")})"; // (the Lua: "Threat fix: Threat SEAD first")
            try // won, or not open: the Lua picks another one -- say so
            {
                if( here && _catalog.Missions.FirstOrDefault(x => x.Name == mission) is { } m )
                {
                    var (missing, _, closed) = FlyCheck(m, nf);
                    if( missing.Count == 0 && slot.Length > 0 && !m.Slots.Contains(slot) ) missing.Add($"Its loadout '{slot}' is not in this mission any more.");
                    why = string.Join("\n", missing);
                    if( closed != null ) text += $" -- {closed} DCS picks another one: choose a mission and press Select for next flight.";
                }
            }
            catch( Exception ex ) { why = "This choice could not be checked: " + ex.Message; } // (the save caught mid-write)
        }
        await RunScriptAsync($"if(window.mbNext)mbNext({JsonSerializer.Serialize(here ? mission : "")},{JsonSerializer.Serialize(text)},{JsonSerializer.Serialize(why)});");
    }

    /// <summary>2026-12-19: the page for a map with no book yet.</summary>
    private async Task ShowNoBookAsync(string map, int missions, string dir)
    {
        try
        {
            await InitWebAsync();
            _web.NavigateToString($"<html><body style='font-family:Segoe UI;margin:40px;color:#14233A'><h2>{map} " +
                $"({missions} missions)</h2><p>No {map} book has been built yet.</p><p><b>Build now</b> (the amber bar above), " +
                $"or <b>Book &rarr; Build Mission Book</b>, makes it (in its own folder: {dir}).</p></body></html>");
        }
        catch( Exception ex ) when( ex is InvalidOperationException or System.Runtime.InteropServices.COMException ) { /* browser not ready */ }
    }

    private async Task ShowAsync(string file)
    {
        await InitWebAsync();
        _web.CoreWebView2.Navigate(new Uri(file).AbsoluteUri);
    }
}

/// <summary>2026-12-19 (George): the info bar's look -- a pale band; its buttons always drawn as buttons (white, rounded,
/// a border; lighter when hovered, darker when pressed) -- a plain ToolStripButton looks like a label until hovered.</summary>
internal sealed class InfoBarRenderer : ToolStripProfessionalRenderer
{
    private static readonly Color Band = Color.FromArgb(232, 236, 242), Line = Color.FromArgb(200, 206, 214),
        Edge = Color.FromArgb(120, 134, 156), Hover = Color.FromArgb(220, 230, 244), Down = Color.FromArgb(196, 210, 228);

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        using var b = new SolidBrush(Band);
        e.Graphics.FillRectangle(b, e.AffectedBounds);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        using var p = new Pen(Line);
        e.Graphics.DrawLine(p, 0, e.ToolStrip.Height - 1, e.ToolStrip.Width, e.ToolStrip.Height - 1);
    }

    protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
    {
        var r = new Rectangle(1, 1, e.Item.Width - 3, e.Item.Height - 3);
        using var path = new System.Drawing.Drawing2D.GraphicsPath();
        const int d = 8; // corner diameter
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var fill = new SolidBrush(!e.Item.Enabled ? Band : e.Item.Pressed ? Down : e.Item.Selected ? Hover : Color.White);
        using var pen = new Pen(Edge);
        g.FillPath(fill, path);
        g.DrawPath(pen, path);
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
