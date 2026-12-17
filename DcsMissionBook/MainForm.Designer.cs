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
        menuFileSep1 = new ToolStripSeparator();
        menuFileExit = new ToolStripMenuItem();
        menuBook = new ToolStripMenuItem();
        menuBookBuild = new ToolStripMenuItem();
        menuBookSep1 = new ToolStripSeparator();
        menuBookMissions = new ToolStripMenuItem();
        menuBookCampaign = new ToolStripMenuItem();
        menuBookCampaignNone = new ToolStripMenuItem();
        menuBookSep2 = new ToolStripSeparator();
        menuBookPdfPlain = new ToolStripMenuItem();
        menuBookPdfColour = new ToolStripMenuItem();
        menuBookZip = new ToolStripMenuItem();
        menuBookSep3 = new ToolStripSeparator();
        menuBookIssue = new ToolStripMenuItem();
        menuTools = new ToolStripMenuItem();
        menuToolsPreferences = new ToolStripMenuItem();
        menuToolsDcsSettings = new ToolStripMenuItem();
        menuHelp = new ToolStripMenuItem();
        menuHelpAbout = new ToolStripMenuItem();
        _bar = new ClickThroughToolStrip();
        labelMap = new ToolStripLabel();
        _map = new ToolStripComboBox();
        barSep1 = new ToolStripSeparator();
        buttonBattlefield = new ToolStripButton();
        barSep2 = new ToolStripSeparator();
        labelMission = new ToolStripLabel();
        _missions = new ToolStripComboBox();
        labelSite = new ToolStripLabel();
        _sites = new ToolStripComboBox();
        buttonIntel = new ToolStripButton();
        buttonChapter = new ToolStripButton();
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
        menuMain.Items.AddRange(new ToolStripItem[] { menuFile, menuBook, menuTools, menuHelp });
        menuMain.Name = "menuMain";
        menuMain.TabIndex = 4;
        //
        // menuFile
        //
        menuFile.DropDownItems.AddRange(new ToolStripItem[] { menuFileLoadCatalog, menuFileBooksFolder, menuFileOpenFolder, menuFileSep1, menuFileExit });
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
        menuFileSep1.Name = "menuFileSep1";
        menuFileExit.Name = "menuFileExit";
        menuFileExit.Text = "E&xit";
        menuFileExit.Click += menuFileExit_Click;
        //
        // menuBook
        //
        menuBook.DropDownItems.AddRange(new ToolStripItem[] { menuBookBuild, menuBookSep1, menuBookMissions, menuBookCampaign, menuBookSep2,
            menuBookPdfPlain, menuBookPdfColour, menuBookZip, menuBookSep3, menuBookIssue });
        menuBook.Name = "menuBook";
        menuBook.Text = "&Book";
        menuBookBuild.Name = "menuBookBuild";
        menuBookBuild.Text = "&Build / View Mission Book";
        menuBookBuild.Click += menuBookBuild_Click;
        menuBookSep1.Name = "menuBookSep1";
        menuBookMissions.Checked = true;
        menuBookMissions.CheckState = CheckState.Checked;
        menuBookMissions.Name = "menuBookMissions";
        menuBookMissions.Text = "&Missions book (every mission)";
        menuBookMissions.Click += menuBookMissions_Click;
        menuBookCampaign.DropDownItems.AddRange(new ToolStripItem[] { menuBookCampaignNone });
        menuBookCampaign.Name = "menuBookCampaign";
        menuBookCampaign.Text = "&Campaign book (the stages, in order)";
        menuBookCampaign.DropDownOpening += menuBookCampaign_DropDownOpening;
        menuBookCampaignNone.Name = "menuBookCampaignNone";
        menuBookCampaignNone.Text = "(none)";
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
        // menuTools
        //
        menuTools.DropDownItems.AddRange(new ToolStripItem[] { menuToolsPreferences, menuToolsDcsSettings });
        menuTools.Name = "menuTools";
        menuTools.Text = "&Tools";
        menuToolsPreferences.Name = "menuToolsPreferences";
        menuToolsPreferences.Text = "&Preferences...";
        menuToolsPreferences.Click += menuToolsPreferences_Click;
        menuToolsDcsSettings.Name = "menuToolsDcsSettings";
        menuToolsDcsSettings.Text = "&DCS Settings (next mission load)...";
        menuToolsDcsSettings.Click += menuToolsDcsSettings_Click;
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
        _bar.Items.AddRange(new ToolStripItem[] { labelMap, _map, barSep1, buttonBattlefield, barSep2, labelMission, _missions, labelSite, _sites, buttonIntel, buttonChapter });
        _bar.Name = "_bar";
        _bar.Padding = new Padding(6, 4, 6, 4);
        _bar.TabIndex = 2;
        labelMap.Name = "labelMap";
        labelMap.Text = "Map:";
        _map.AutoSize = false;
        _map.DropDownStyle = ComboBoxStyle.DropDownList;
        _map.Name = "_map";
        _map.Size = new Size(130, 23);
        _map.SelectedIndexChanged += _map_SelectedIndexChanged;
        barSep1.Name = "barSep1";
        buttonBattlefield.Name = "buttonBattlefield";
        buttonBattlefield.Text = "Battlefield";
        buttonBattlefield.ToolTipText = "Every mission: progress, what covers it, what to do first";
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
        buttonIntel.Name = "buttonIntel";
        buttonIntel.Text = "Intel Update";
        buttonIntel.ToolTipText = "The picked mission today: its site, targets left, threats, airfields";
        buttonIntel.Click += buttonIntel_Click;
        buttonChapter.Name = "buttonChapter";
        buttonChapter.Text = "Chapter";
        buttonChapter.ToolTipText = "The picked mission's Mission Book chapter (rewritten from the catalog)";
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
        _bannerBuild.Text = "Build / View now";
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
        ClientSize = new Size(1264, 1361);
        Controls.Add(_web);
        Controls.Add(_banner);
        Controls.Add(_bar);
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
    private ToolStripSeparator menuFileSep1;
    private ToolStripMenuItem menuFileExit;
    private ToolStripMenuItem menuBook;
    private ToolStripMenuItem menuBookBuild;
    private ToolStripSeparator menuBookSep1;
    private ToolStripMenuItem menuBookMissions;
    private ToolStripMenuItem menuBookCampaign;
    private ToolStripMenuItem menuBookCampaignNone;
    private ToolStripSeparator menuBookSep2;
    private ToolStripMenuItem menuBookPdfPlain;
    private ToolStripMenuItem menuBookPdfColour;
    private ToolStripMenuItem menuBookZip;
    private ToolStripSeparator menuBookSep3;
    private ToolStripMenuItem menuBookIssue;
    private ToolStripMenuItem menuTools;
    private ToolStripMenuItem menuToolsPreferences;
    private ToolStripMenuItem menuToolsDcsSettings;
    private ToolStripMenuItem menuHelp;
    private ToolStripMenuItem menuHelpAbout;
    private ClickThroughToolStrip _bar;
    private ToolStripLabel labelMap;
    private ToolStripComboBox _map;
    private ToolStripSeparator barSep1;
    private ToolStripButton buttonBattlefield;
    private ToolStripSeparator barSep2;
    private ToolStripLabel labelMission;
    private ToolStripComboBox _missions;
    private ToolStripLabel labelSite;
    private ToolStripComboBox _sites;
    private ToolStripButton buttonIntel;
    private ToolStripButton buttonChapter;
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
