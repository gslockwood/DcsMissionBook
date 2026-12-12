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
/// the Intel Update to the mission being flown. (Code-only form: no designer file.)
/// </summary>
public sealed class MainForm : Form
{
    private readonly AppSettings _settings = AppSettings.Load();
    private readonly EsriSatelliteImageService _images = new();
    private readonly EsriOverviewMapService _overview = new();
    private readonly BookBuilder _builder;
    private readonly WebView2 _web = new() { Dock = DockStyle.Fill };
    private readonly ToolStripComboBox _missions = new() { DropDownStyle = ComboBoxStyle.DropDownList, AutoSize = false, Width = 260 };
    // 2026-12-08: which site the Intel Update shows ("Game's pick" or one candidate), live refresh
    private readonly ToolStripComboBox _sites = new() { DropDownStyle = ComboBoxStyle.DropDownList, AutoSize = false, Width = 220 };
    private string? _lastActive; // 2026-12-08: the mission DCS was flying at the last look (Follow DCS switches when it changes)
    private readonly System.Windows.Forms.Timer _settle = new() { Interval = 1500 };
    private FileSystemWatcher? _watcher;
    private bool _catalogChanged; // 2026-12-08: DCS rewrote MissionCatalog.json -> reload it at the next settle tick
    private enum View { None, Book, Battlefield, Intel }
    private View _view = View.None;
    private readonly ToolStripStatusLabel _status = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    // 2026-12-08: progress + Cancel for the book build (no wait cursor; the toolbar is disabled meanwhile)
    private readonly ToolStripProgressBar _progress = new() { Visible = false, AutoSize = false, Size = new Size(240, 16) };
    private readonly ToolStripButton _cancel = new("Cancel") { Visible = false };
    private ToolStrip? _bar;
    private CancellationTokenSource? _cts;
    private MissionCatalog? _catalog;

    public MainForm()
    {
        Text = "DCS Mission Book";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); // 2026-12-09: MissionBook.ico (the exe's icon)
        Width = 1280; Height = 1400;
        _builder = new BookBuilder(new HtmlBookRenderer(), _images, _overview);
        _builder.Log += line => BeginInvoke(new Action(() => _status.Text = line));
        _builder.Progress += (done, total) => BeginInvoke(new Action(() =>
        {
            _progress.Maximum = Math.Max(1, total);
            _progress.Value = Math.Min(done, _progress.Maximum);
        }));

        // 2026-12-08: the toolbar, most used first -- the campaign (Battlefield) | one mission (pick it, its site, its Intel
        // Update, its chapter) | the whole book. "Mission Book" updates the changed chapters, then opens the contents.
        var bar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, Padding = new Padding(6, 4, 6, 4), ImageScalingSize = new Size(16, 16) };
        _bar = bar;
        var field = new ToolStripButton("Battlefield") { ToolTipText = "Every mission: progress, what covers it, what to do first" };
        var intel = new ToolStripButton("Intel Update") { ToolTipText = "The picked mission today: its site, targets left, threats, airfields" };
        var one = new ToolStripButton("Chapter") { ToolTipText = "The picked mission's Mission Book chapter (rewritten from the catalog)" };
        var book = new ToolStripButton("Build Mission Book") { ToolTipText = "Builds the book -- rewrites only the chapters that changed -- then opens the contents" };
        bar.Items.AddRange(new ToolStripItem[]
        {
            field,
            new ToolStripSeparator(),
            new ToolStripLabel("Mission:"), _missions, new ToolStripLabel("Site:"), _sites, intel, one,
            new ToolStripSeparator(),
            book,
        });
        // 2026-12-08: the menu -- File (catalog, output folder, exit), Tools (Preferences), Help (About)
        var menu = new MenuStrip();
        var fileMenu = new ToolStripMenuItem("&File");
        fileMenu.DropDownItems.Add("&Load catalog...", null, (_, _) => PickCatalog());
        fileMenu.DropDownItems.Add("&Output folder...", null, (_, _) => PickOutput());
        fileMenu.DropDownItems.Add("Open output folder in &Explorer", null, (_, _) => OpenFolder(_settings.OutputDir));
        fileMenu.DropDownItems.Add(new ToolStripSeparator());
        fileMenu.DropDownItems.Add("E&xit", null, (_, _) => Close());
        var toolsMenu = new ToolStripMenuItem("&Tools");
        toolsMenu.DropDownItems.Add("&Preferences...", null, async (_, _) => await ShowPreferencesAsync());
        // 2026-12-08: Book -- update / open it, and the two ways to share it (one PDF; a .zip of the HTML book)
        var bookMenu = new ToolStripMenuItem("&Book");
        bookMenu.DropDownItems.Add("&Build Mission Book", null, async (_, _) => await BuildAsync(null));
        bookMenu.DropDownItems.Add(new ToolStripSeparator());
        bookMenu.DropDownItems.Add("Export whole book as &PDF (plain)...", null, async (_, _) => await ExportPdfAsync(colour: false));
        bookMenu.DropDownItems.Add("Export whole book as PDF (&colour, like the book)...", null, async (_, _) => await ExportPdfAsync(colour: true));
        bookMenu.DropDownItems.Add("Export book as .&zip...", null, async (_, _) => await ExportZipAsync());
        var helpMenu = new ToolStripMenuItem("&Help");
        helpMenu.DropDownItems.Add("&About DCS Mission Book", null, (_, _) => { using var f = new AboutForm(_settings); f.ShowDialog(this); });
        menu.Items.AddRange(new ToolStripItem[] { fileMenu, bookMenu, toolsMenu, helpMenu });
        MainMenuStrip = menu;
        var strip = new StatusStrip();
        strip.Items.Add(_status);
        strip.Items.Add(_progress);
        strip.Items.Add(_cancel);
        _cancel.Click += (_, _) => _cts?.Cancel();
        Controls.Add(_web); Controls.Add(bar); Controls.Add(strip); Controls.Add(menu); // (added last = docked topmost)

        book.Click += async (_, _) => await BuildAsync(null);
        one.Click += async (_, _) => await BuildAsync(_missions.SelectedItem as string);
        intel.Click += async (_, _) => await BuildIntelAsync();
        field.Click += async (_, _) => await BuildBattlefieldAsync();
        _missions.SelectedIndexChanged += (_, _) => FillSites();
        _settle.Tick += async (_, _) =>
        {
            _settle.Stop();
            if( _catalogChanged && _cts is null ) { _catalogChanged = false; LoadCatalog(_settings.CatalogPath, quiet: true); }
            await RefreshAsync();
        };
        Shown += (_, _) => LoadCatalog(_settings.CatalogPath, quiet: true);
        FormClosed += (_, _) => { _watcher?.Dispose(); _settle.Dispose(); _images.Dispose(); _overview.Dispose(); };
    }

    private void PickCatalog()
    {
        using var dlg = new OpenFileDialog { Filter = "Mission catalog (*.json)|*.json", FileName = _settings.CatalogPath };
        if( dlg.ShowDialog(this) != DialogResult.OK ) return;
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
            _catalog = MissionCatalog.Load(path);
            _missions.Items.Clear();
            foreach( var m in _catalog.Missions ) _missions.Items.Add(m.Name);
            if( keep != null && _missions.Items.Contains(keep) ) _missions.SelectedItem = keep;
            else if( _missions.Items.Count > 0 ) _missions.SelectedIndex = 0;
            _status.Text = $"Catalog: {_catalog.Missions.Count} missions ({_catalog.Map}, exported {_catalog.Exported})";
            Watch(Path.GetDirectoryName(path));
        }
        catch( Exception ex )
        {
            _catalog = null;
            _status.Text = "No catalog: " + ex.Message;
            if( !quiet ) MessageBox.Show(this, ex.Message, "Catalog not loaded", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task BuildAsync(string? missionName)
    {
        if( _catalog is null ) { _status.Text = "Load a catalog first."; return; }
        var only = missionName is null ? null : _catalog.Missions.FirstOrDefault(m => m.Name == missionName);
        _cts = new CancellationTokenSource();
        Busy(true);
        try
        {
            string file = await _builder.BuildBookAsync(_catalog, _settings.OutputDir, only, _cts.Token);
            await ShowAsync(file);
            _view = View.Book;
        }
        catch( OperationCanceledException ) { _status.Text = "Build cancelled (the pictures fetched so far stay cached)."; }
        catch( Exception ex ) { MessageBox.Show(this, ex.Message, "Build failed", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        finally
        {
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
            string file = await _builder.BuildIntelAsync(intel, _settings.OutputDir);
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
        if( _catalog is null || string.IsNullOrWhiteSpace(_settings.KneeboardDir) ) return;
        try
        {
            var (save, threats) = LoadCampaign();
            string? active = threats?.Active?.Mission;
            var m = active is null ? null : _catalog.Missions.FirstOrDefault(x => x.Name == active);
            if( m is null ) return;
            var intel = GreenFlashSoftware.DcsMissionBook.Battlefield.BattlefieldBuilder.BuildIntel(_catalog, save, threats, m, _settings.PlayerSide, -1);
            await _builder.BuildKneeboardAsync(m, intel, _settings.OutputDir, _settings.KneeboardDir);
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
    private (CampaignSave save, ThreatSnapshot? threats) LoadCampaign()
    {
        string dir = Path.GetDirectoryName(_settings.CatalogPath) ?? ".";
        string campaign = string.Concat(_catalog!.Campaign.Select(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_' ? ch : '_'));
        // 2026-12-11: play modes -- the catalog names the save (Saves\<map>\<campaign>\<Mode>.json); Practice has none
        string savePath = !string.IsNullOrEmpty(_catalog.SaveFile)
            ? Path.Combine(dir, _catalog.SaveFile.Replace('/', Path.DirectorySeparatorChar))
            : Path.Combine(dir, $"Persistence_{_catalog.Map}_{campaign}.json");
        var save = _catalog.Mode == "Practice" || !File.Exists(savePath) ? new CampaignSave() : CampaignSave.Load(savePath);
        string threatsPath = Path.Combine(dir, "Threats.json");
        ThreatSnapshot? threats = File.Exists(threatsPath) ? ThreatSnapshot.Load(threatsPath) : null;
        if( threats is null ) _status.Text = "No Threats.json yet (DCS writes it while a session runs) -- progress only.";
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
            string file = await _builder.BuildBattlefieldAsync(_catalog, save, threats, _settings.OutputDir, _settings.PlayerSide);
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
        using var dlg = new SaveFileDialog { Filter = "PDF (*.pdf)|*.pdf", FileName = BookBuilder.MasterName + (colour ? " (colour)" : "") + ".pdf", InitialDirectory = _settings.OutputDir };
        if( dlg.ShowDialog(this) != DialogResult.OK ) return;
        _cts = new CancellationTokenSource();
        Busy(true);
        try
        {
            string page = await _builder.BuildPrintAsync(_catalog, _settings.OutputDir, _cts.Token, colour);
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
        using var dlg = new SaveFileDialog { Filter = "Zip (*.zip)|*.zip", FileName = BookBuilder.MasterName + ".zip", InitialDirectory = _settings.OutputDir };
        if( dlg.ShowDialog(this) != DialogResult.OK ) return;
        _cts = new CancellationTokenSource();
        Busy(true);
        try { await _builder.ExportZipAsync(_settings.OutputDir, dlg.FileName, _cts.Token); }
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
    }

    private async Task ShowAsync(string file)
    {
        await InitWebAsync();
        _web.CoreWebView2.Navigate(new Uri(file).AbsoluteUri);
    }
}
