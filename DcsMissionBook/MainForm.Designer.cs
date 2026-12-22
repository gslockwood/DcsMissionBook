namespace DcsMissionBook;

partial class MainForm
{
    private System.ComponentModel.IContainer? components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null)) components.Dispose();
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        _web = new Microsoft.Web.WebView2.WinForms.WebView2();
        menuMain = new MenuStrip();
        menuFile = new ToolStripMenuItem();
        menuFileLoadCatalog = new ToolStripMenuItem();
        menuFileBooksFolder = new ToolStripMenuItem();
        menuFileOpenFolder = new ToolStripMenuItem();
        menuFileSettings = new ToolStripMenuItem();
        menuFileSep1 = new ToolStripSeparator();
        menuFileExit = new ToolStripMenuItem();
        menuBook = new ToolStripMenuItem();
        menuBookBuild = new ToolStripMenuItem();
        menuBookSep2 = new ToolStripSeparator();
        menuBookPdfPlain = new ToolStripMenuItem();
        menuBookPdfColour = new ToolStripMenuItem();
        menuBookZip = new ToolStripMenuItem();
        menuBookSep3 = new ToolStripSeparator();
        menuBookIssue = new ToolStripMenuItem();
        menuCampaigns = new ToolStripMenuItem();
        menuCampaignsNew = new ToolStripMenuItem();
        menuCampaignsCopy = new ToolStripMenuItem();
        menuCampaignsEdit = new ToolStripMenuItem();
        menuCampaignsSep1 = new ToolStripSeparator();
        menuData = new ToolStripMenuItem(); // 2026-12-21 (George): DATA menu -- back up / restore / reset
        menuDataSep1 = new ToolStripSeparator();
        menuDataMissions = new ToolStripMenuItem();
        menuDataCampaigns = new ToolStripMenuItem();
        menuDataBackupNow = new ToolStripMenuItem();
        menuDataRestore = new ToolStripMenuItem();
        menuResetBackup = new ToolStripMenuItem();
        menuResetMission = new ToolStripMenuItem();
        menuResetCampaign = new ToolStripMenuItem();
        menuResetNextFlight = new ToolStripMenuItem();
        menuCampaignsFolder = new ToolStripMenuItem();
        menuHelp = new ToolStripMenuItem();
        menuHelpAbout = new ToolStripMenuItem();
        _barView = new ClickThroughToolStrip();
        labelMap = new ToolStripLabel();
        _map = new ToolStripComboBox();
        labelBook = new ToolStripLabel();
        _book = new ToolStripComboBox();
        _barFly = new ClickThroughToolStrip();
        labelFly = new ToolStripLabel();
        labelPlay = new ToolStripLabel();
        buttonNextSession = new ToolStripButton();
        _bar = new ClickThroughToolStrip();
        buttonContents = new GreenFlashSoftware.WinForms.ToggleButton(); // 2026-12-21 (George): a toggle (ON = the view shown)
        hostContents = new ToolStripControlHost(buttonContents);
        buttonBattlefield = new GreenFlashSoftware.WinForms.ToggleButton(); // 2026-12-21 (George): a toggle (ON = the view shown)
        hostBattlefield = new ToolStripControlHost(buttonBattlefield);
        barSep2 = new ToolStripSeparator();
        labelMission = new ToolStripLabel();
        _missions = new ToolStripComboBox();
        labelSite = new ToolStripLabel();
        _sites = new ToolStripComboBox();
        buttonIntel = new GreenFlashSoftware.WinForms.ToggleButton(); // 2026-12-21 (George): a toggle (ON = the view shown)
        hostIntel = new ToolStripControlHost(buttonIntel);
        buttonChapter = new GreenFlashSoftware.WinForms.ToggleButton(); // 2026-12-21 (George): a toggle (ON = the view shown)
        hostChapter = new ToolStripControlHost(buttonChapter);
        stripStatus = new StatusStrip();
        _status = new ToolStripStatusLabel();
        _progress = new ToolStripProgressBar();
        _cancel = new ToolStripButton();
        _banner = new Panel();
        _bannerText = new Label();
        _bannerBuild = new Button();
        _bannerTip = new ToolTip(components);
        _settle = new System.Windows.Forms.Timer(components);
        ((System.ComponentModel.ISupportInitialize)_web).BeginInit();
        menuMain.SuspendLayout();
        _barView.SuspendLayout();
        _barFly.SuspendLayout();
        _bar.SuspendLayout();
        stripStatus.SuspendLayout();
        _banner.SuspendLayout();
        SuspendLayout();
        //
        // _web
        //
        _web.AllowExternalDrop = true;
        _web.CreationProperties = null;
        _web.DefaultBackgroundColor = Color.White;
        _web.Dock = DockStyle.Fill;
        _web.Name = "_web";
        _web.TabIndex = 0;
        _web.ZoomFactor = 1D;
        //
        // menuMain
        //
        menuMain.Items.AddRange(new ToolStripItem[] { menuFile, menuBook, menuCampaigns, menuData, menuHelp });
        menuMain.Name = "menuMain";
        menuMain.TabIndex = 4;
        //
        // menuFile
        //
        menuFile.DropDownItems.AddRange(new ToolStripItem[] { menuFileLoadCatalog, menuFileBooksFolder, menuFileOpenFolder, menuFileSettings, menuFileSep1, menuFileExit });
        menuFile.Name = "menuFile";
        menuFile.Text = "&File";
        menuFileLoadCatalog.Name = "menuFileLoadCatalog";
        menuFileLoadCatalog.Text = "&Load catalog...";
        menuFileLoadCatalog.Click += menuFileLoadCatalog_Click;
        menuFileBooksFolder.Name = "menuFileBooksFolder";
        menuFileBooksFolder.Text = "&Books folder (one subfolder per map)...";
        menuFileBooksFolder.Click += menuFileBooksFolder_Click;
        menuFileOpenFolder.Name = "menuFileOpenFolder";
        menuFileOpenFolder.Text = "Open this map's book folder in &Explorer";
        menuFileOpenFolder.Click += menuFileOpenFolder_Click;
        menuFileSettings.Name = "menuFileSettings";
        menuFileSettings.Text = "&Settings...";
        menuFileSettings.Click += menuFileSettings_Click;
        menuFileSep1.Name = "menuFileSep1";
        menuFileExit.Name = "menuFileExit";
        menuFileExit.Text = "E&xit";
        menuFileExit.Click += menuFileExit_Click;
        //
        // menuBook
        //
        menuBook.DropDownItems.AddRange(new ToolStripItem[] { menuBookBuild, menuBookSep2,
            menuBookPdfPlain, menuBookPdfColour, menuBookZip, menuBookSep3, menuBookIssue });
        menuBook.Name = "menuBook";
        menuBook.Text = "&Book";
        menuBookBuild.Name = "menuBookBuild";
        menuBookBuild.Text = "&Build Mission Book";
        menuBookBuild.Click += menuBookBuild_Click;
        menuBookSep2.Name = "menuBookSep2";
        menuBookPdfPlain.Name = "menuBookPdfPlain";
        menuBookPdfPlain.Text = "Export whole book as &PDF (plain)...";
        menuBookPdfPlain.Click += menuBookPdfPlain_Click;
        menuBookPdfColour.Name = "menuBookPdfColour";
        menuBookPdfColour.Text = "Export whole book as PDF (&colour, like the book)...";
        menuBookPdfColour.Click += menuBookPdfColour_Click;
        menuBookZip.Name = "menuBookZip";
        menuBookZip.Text = "Export book as .&zip...";
        menuBookZip.Click += menuBookZip_Click;
        menuBookSep3.Name = "menuBookSep3";
        menuBookIssue.Name = "menuBookIssue";
        menuBookIssue.Text = "Issue the &Original (HTML + PDF)...";
        menuBookIssue.Click += menuBookIssue_Click;
        //
        // menuCampaigns -- 2026-12-19 (George): campaign files of the map shown (moved from the launcher's New / Edit)
        //
        menuCampaigns.DropDownItems.AddRange(new ToolStripItem[] { menuCampaignsNew, menuCampaignsCopy, menuCampaignsEdit, menuCampaignsSep1, menuCampaignsFolder });
        menuCampaigns.Name = "menuCampaigns";
        menuCampaigns.Text = "&Campaigns";
        menuCampaigns.DropDownOpening += menuCampaigns_DropDownOpening;
        menuCampaignsNew.Name = "menuCampaignsNew";
        menuCampaignsNew.Text = "&New campaign...";
        menuCampaignsNew.Click += menuCampaignsNew_Click;
        menuCampaignsCopy.Name = "menuCampaignsCopy";
        menuCampaignsCopy.Text = "New campaign &from the one shown...";
        menuCampaignsCopy.Click += menuCampaignsCopy_Click;
        menuCampaignsEdit.Name = "menuCampaignsEdit";
        menuCampaignsEdit.Text = "&Edit the campaign shown...";
        menuCampaignsEdit.Click += menuCampaignsEdit_Click;
        menuCampaignsSep1.Name = "menuCampaignsSep1";
        menuCampaignsFolder.Name = "menuCampaignsFolder";
        menuCampaignsFolder.Text = "Open the campaigns &folder";
        menuCampaignsFolder.Click += menuCampaignsFolder_Click;
        //
        // menuData -- 2026-12-21 (George): DATA -- Missions (one mission) and Campaigns (the whole campaign save)
        //
        menuData.DropDownItems.AddRange(new ToolStripItem[] { menuResetBackup, menuDataSep1, menuDataMissions, menuDataCampaigns });
        menuData.Name = "menuData";
        menuData.Text = "&Data";
        menuDataSep1.Name = "menuDataSep1";
        menuDataMissions.DropDownItems.AddRange(new ToolStripItem[] { menuResetMission, menuResetNextFlight });
        menuDataMissions.Name = "menuDataMissions";
        menuDataMissions.Text = "&Missions";
        menuDataCampaigns.DropDownItems.AddRange(new ToolStripItem[] { menuDataBackupNow, menuDataRestore, menuResetCampaign });
        menuDataCampaigns.Name = "menuDataCampaigns";
        menuDataCampaigns.Text = "&Campaigns";
        menuDataBackupNow.Name = "menuDataBackupNow";
        menuDataBackupNow.Text = "&Back up the save now";
        menuDataBackupNow.Click += menuDataBackupNow_Click;
        menuDataRestore.Name = "menuDataRestore";
        menuDataRestore.Text = "&Restore a backup...";
        menuDataRestore.Click += menuDataRestore_Click;
        menuResetBackup.Checked = true;
        menuResetBackup.CheckOnClick = true;
        menuResetBackup.CheckState = CheckState.Checked;
        menuResetBackup.Name = "menuResetBackup";
        menuResetBackup.Text = "Back up &first (a dated .bak copy before any change)";
        menuResetMission.Name = "menuResetMission";
        menuResetMission.Text = "Reset the &mission picked...";
        menuResetMission.Click += menuResetMission_Click;
        menuResetCampaign.Name = "menuResetCampaign";
        menuResetCampaign.Text = "Reset the &campaign shown...";
        menuResetCampaign.Click += menuResetCampaign_Click;
        menuResetNextFlight.Name = "menuResetNextFlight";
        menuResetNextFlight.Text = "Clear the &next-flight choice...";
        menuResetNextFlight.Click += menuResetNextFlight_Click;
        //
        // menuHelp
        //
        menuHelp.DropDownItems.AddRange(new ToolStripItem[] { menuHelpAbout });
        menuHelp.Name = "menuHelp";
        menuHelp.Text = "&Help";
        menuHelpAbout.Name = "menuHelpAbout";
        menuHelpAbout.Text = "&About DCS Mission Book";
        menuHelpAbout.Click += menuHelpAbout_Click;
        //
        // _bar
        //
        _bar.GripStyle = ToolStripGripStyle.Hidden;
        _bar.ImageScalingSize = new Size(16, 16);
        _bar.Items.AddRange(new ToolStripItem[] { labelMission, _missions, labelSite, _sites, hostChapter, hostIntel }); // 2026-12-19: row 3, ONE mission
        _bar.Name = "_bar";
        _bar.Padding = new Padding(6, 4, 6, 4);
        _bar.TabIndex = 2;
        //
        // _barView -- 2026-12-19 (George): row 1, VIEW: what the window shows (never your next flight)
        //
        _barView.GripStyle = ToolStripGripStyle.Hidden;
        _barView.Items.AddRange(new ToolStripItem[] { labelMap, _map, labelBook, _book, barSep2, hostContents, hostBattlefield });
        _barView.Name = "_barView";
        _barView.Padding = new Padding(6, 4, 6, 4);
        _barView.TabIndex = 5;
        labelMap.Name = "labelMap";
        labelMap.Text = "Map:";
        _map.AutoSize = false;
        _map.DropDownStyle = ComboBoxStyle.DropDownList;
        _map.Name = "_map";
        _map.Size = new Size(150, 23);
        _map.ToolTipText = "The map whose book is shown (your next flight does not change)";
        _map.SelectedIndexChanged += _map_SelectedIndexChanged;
        labelBook.Margin = new Padding(16, 1, 0, 2);
        labelBook.Name = "labelBook";
        labelBook.Text = "Book:";
        _book.AutoSize = false;
        _book.DropDownStyle = ComboBoxStyle.DropDownList;
        _book.Name = "_book";
        _book.Size = new Size(260, 23);
        _book.ToolTipText = "Missions (every mission) or a campaign's book (its stages, in order)";
        _book.SelectedIndexChanged += _book_SelectedIndexChanged;
        //
        // _barFly -- 2026-12-19 (George): row 2, NEXT FLIGHT on the map shown
        //
        _barFly.GripStyle = ToolStripGripStyle.Hidden;
        _barFly.Items.AddRange(new ToolStripItem[] { labelFly, labelPlay, buttonNextSession });
        _barFly.Name = "_barFly";
        _barFly.Padding = new Padding(6, 4, 6, 4);
        _barFly.TabIndex = 6;
        labelFly.Name = "labelFly";
        labelFly.Text = "Next flight:";
        labelPlay.Name = "labelPlay";
        labelPlay.Text = "";
        buttonNextSession.Margin = new Padding(12, 1, 0, 2);
        buttonNextSession.Name = "buttonNextSession";
        buttonNextSession.Text = "Change...";
        buttonNextSession.ToolTipText = "This map's play mode and campaign, your aircraft and where it starts (from the next mission load)";
        buttonNextSession.Click += buttonNextSession_Click;
        buttonContents.Name = "buttonContents";
        buttonContents.AutoSize = true;
        buttonContents.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        hostContents.Margin = new Padding(3, 2, 3, 2);
        buttonContents.Text = "Contents";
        hostContents.ToolTipText = "The book's table of contents (the book chosen in the View row)";
        buttonContents.Click += buttonContents_Click;
        buttonBattlefield.Name = "buttonBattlefield";
        buttonBattlefield.AutoSize = true;
        buttonBattlefield.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        hostBattlefield.Margin = new Padding(3, 2, 3, 2);
        buttonBattlefield.Text = "Battlefield Summary";
        hostBattlefield.ToolTipText = "The war now: every mission's progress, what covers it, what to do first (live while DCS runs)";
        buttonBattlefield.Click += buttonBattlefield_Click;
        barSep2.Name = "barSep2";
        labelMission.Name = "labelMission";
        labelMission.Text = "Mission:";
        _missions.AutoSize = false;
        _missions.DropDownStyle = ComboBoxStyle.DropDownList;
        _missions.Name = "_missions";
        _missions.Size = new Size(260, 23);
        _missions.SelectedIndexChanged += _missions_SelectedIndexChanged;
        labelSite.Name = "labelSite";
        labelSite.Text = "Site:";
        _sites.AutoSize = false;
        _sites.DropDownStyle = ComboBoxStyle.DropDownList;
        _sites.Name = "_sites";
        _sites.Size = new Size(220, 23);
        _sites.SelectedIndexChanged += _sites_SelectedIndexChanged;
        buttonIntel.Name = "buttonIntel";
        buttonIntel.AutoSize = true;
        buttonIntel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        hostIntel.Margin = new Padding(3, 2, 3, 2);
        buttonIntel.Text = "Intel Update";
        hostIntel.ToolTipText = "The picked mission's current status: its site, targets left, threats near it, airfields";
        buttonIntel.Click += buttonIntel_Click;
        buttonChapter.Name = "buttonChapter";
        buttonChapter.AutoSize = true;
        buttonChapter.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        hostChapter.Margin = new Padding(3, 2, 3, 2);
        buttonChapter.Text = "Briefing";
        hostChapter.ToolTipText = "The picked mission's briefing: its Mission Book chapter (what the mission is; rewritten from the catalog)";
        buttonChapter.Click += buttonChapter_Click;
        //
        // stripStatus
        //
        stripStatus.Items.AddRange(new ToolStripItem[] { _status, _progress, _cancel });
        stripStatus.Name = "stripStatus";
        stripStatus.TabIndex = 3;
        _status.Name = "_status";
        _status.Spring = true;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        _progress.AutoSize = false;
        _progress.Name = "_progress";
        _progress.Size = new Size(240, 16);
        _progress.Visible = false;
        _cancel.DisplayStyle = ToolStripItemDisplayStyle.Text;
        _cancel.Name = "_cancel";
        _cancel.Text = "Cancel";
        _cancel.Visible = false;
        _cancel.Click += _cancel_Click;
        //
        // _banner (2026-12-12: the "book out of date" banner, amber, under the toolbar)
        //
        _banner.BackColor = Color.FromArgb(199, 124, 2);
        _banner.Controls.Add(_bannerText);
        _banner.Controls.Add(_bannerBuild);
        _banner.Dock = DockStyle.Top;
        _banner.Name = "_banner";
        _banner.Padding = new Padding(12, 6, 8, 6);
        _banner.Size = new Size(1264, 46);
        _banner.TabIndex = 1;
        _banner.Visible = false;
        _bannerText.AutoEllipsis = true;
        _bannerText.Dock = DockStyle.Fill;
        _bannerText.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _bannerText.ForeColor = Color.White;
        _bannerText.Name = "_bannerText";
        _bannerText.TabIndex = 0;
        _bannerText.TextAlign = ContentAlignment.MiddleLeft;
        _bannerBuild.AutoSize = true;
        _bannerBuild.BackColor = Color.White;
        _bannerBuild.Dock = DockStyle.Right;
        _bannerBuild.FlatStyle = FlatStyle.Flat;
        _bannerBuild.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _bannerBuild.ForeColor = Color.FromArgb(20, 35, 58);
        _bannerBuild.Name = "_bannerBuild";
        _bannerBuild.TabIndex = 1;
        _bannerBuild.Text = "Build now";
        _bannerBuild.UseVisualStyleBackColor = false;
        _bannerBuild.Click += _bannerBuild_Click;
        //
        // _bannerTip (2026-12-12: the banner's full list -- the line is short)
        //
        _bannerTip.AutoPopDelay = 30000;
        _bannerTip.InitialDelay = 500;
        _bannerTip.ReshowDelay = 100;
        //
        // _settle (2026-12-08: DCS writes in bursts -- act 1.5 s after the last change)
        //
        _settle.Interval = 1500;
        _settle.Tick += _settle_Tick;
        //
        // MainForm
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1560, 1361); // 2026-12-19: was 1264 -- the toolbar's last button was cut off
        Controls.Add(_web);
        Controls.Add(_banner);
        Controls.Add(_bar);
        Controls.Add(_barFly);
        Controls.Add(_barView);
        Controls.Add(stripStatus);
        Controls.Add(menuMain);
        MainMenuStrip = menuMain;
        Name = "MainForm";
        Text = "DCS Mission Book";
        FormClosed += MainForm_FormClosed;
        Shown += MainForm_Shown;
        ((System.ComponentModel.ISupportInitialize)_web).EndInit();
        menuMain.ResumeLayout(false);
        menuMain.PerformLayout();
        _barView.ResumeLayout(false);
        _barView.PerformLayout();
        _barFly.ResumeLayout(false);
        _barFly.PerformLayout();
        _bar.ResumeLayout(false);
        _bar.PerformLayout();
        stripStatus.ResumeLayout(false);
        stripStatus.PerformLayout();
        _banner.ResumeLayout(false);
        _banner.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Microsoft.Web.WebView2.WinForms.WebView2 _web;
    private MenuStrip menuMain;
    private ToolStripMenuItem menuFile;
    private ToolStripMenuItem menuFileLoadCatalog;
    private ToolStripMenuItem menuFileBooksFolder;
    private ToolStripMenuItem menuFileOpenFolder;
    private ToolStripMenuItem menuFileSettings;
    private ToolStripSeparator menuFileSep1;
    private ToolStripMenuItem menuFileExit;
    private ToolStripMenuItem menuBook;
    private ToolStripMenuItem menuBookBuild;
    private ToolStripSeparator menuBookSep2;
    private ToolStripMenuItem menuBookPdfPlain;
    private ToolStripMenuItem menuBookPdfColour;
    private ToolStripMenuItem menuBookZip;
    private ToolStripSeparator menuBookSep3;
    private ToolStripMenuItem menuBookIssue;
    private ToolStripMenuItem menuCampaigns;
    private ToolStripMenuItem menuCampaignsNew;
    private ToolStripMenuItem menuCampaignsCopy;
    private ToolStripMenuItem menuCampaignsEdit;
    private ToolStripSeparator menuCampaignsSep1;
    private ToolStripMenuItem menuCampaignsFolder;
    private ToolStripMenuItem menuData;
    private ToolStripSeparator menuDataSep1;
    private ToolStripMenuItem menuDataMissions;
    private ToolStripMenuItem menuDataCampaigns;
    private ToolStripMenuItem menuDataBackupNow;
    private ToolStripMenuItem menuDataRestore;
    private ToolStripMenuItem menuResetBackup;
    private ToolStripMenuItem menuResetMission;
    private ToolStripMenuItem menuResetCampaign;
    private ToolStripMenuItem menuResetNextFlight;
    private ToolStripMenuItem menuHelp;
    private ToolStripMenuItem menuHelpAbout;
    private ClickThroughToolStrip _bar;
    private ClickThroughToolStrip _barView;
    private ToolStripLabel labelMap;
    private ToolStripComboBox _map;
    private ToolStripLabel labelBook;
    private ToolStripComboBox _book;
    private ClickThroughToolStrip _barFly;
    private ToolStripLabel labelFly;
    private ToolStripLabel labelPlay;
    private ToolStripButton buttonNextSession;
    private GreenFlashSoftware.WinForms.ToggleButton buttonContents;
    private ToolStripControlHost hostContents;
    private GreenFlashSoftware.WinForms.ToggleButton buttonBattlefield;
    private ToolStripControlHost hostBattlefield;
    private ToolStripSeparator barSep2;
    private ToolStripLabel labelMission;
    private ToolStripComboBox _missions;
    private ToolStripLabel labelSite;
    private ToolStripComboBox _sites;
    private GreenFlashSoftware.WinForms.ToggleButton buttonIntel;
    private ToolStripControlHost hostIntel;
    private GreenFlashSoftware.WinForms.ToggleButton buttonChapter;
    private ToolStripControlHost hostChapter;
    private StatusStrip stripStatus;
    private ToolStripStatusLabel _status;
    private ToolStripProgressBar _progress;
    private ToolStripButton _cancel;
    private Panel _banner;
    private Label _bannerText;
    private Button _bannerBuild;
    private ToolTip _bannerTip;
    private System.Windows.Forms.Timer _settle;
}
