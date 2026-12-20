namespace DcsMissionBook;

partial class SettingsForm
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
        groupFolders = new GroupBox();
        labelCatalog = new Label();
        textCatalog = new TextBox();
        buttonCatalog = new Button();
        labelOutput = new Label();
        textOutput = new TextBox();
        buttonOutput = new Button();
        labelKneeboard = new Label();
        textKneeboard = new TextBox();
        buttonKneeboard = new Button();
        groupDcs = new GroupBox();
        labelSkill = new Label();
        comboSkill = new ComboBox();
        checkWingman = new CheckBox();
        checkSquadrons = new CheckBox();
        checkAuftrag = new CheckBox();
        groupBook = new GroupBox();
        checkFollow = new CheckBox();
        buttonOk = new Button();
        buttonCancel = new Button();
        groupFolders.SuspendLayout();
        groupDcs.SuspendLayout();
        groupBook.SuspendLayout();
        SuspendLayout();
        //
        // groupFolders
        //
        groupFolders.Controls.AddRange(new Control[] { labelCatalog, textCatalog, buttonCatalog, labelOutput, textOutput, buttonOutput, labelKneeboard, textKneeboard, buttonKneeboard });
        groupFolders.Location = new Point(12, 12);
        groupFolders.Name = "groupFolders";
        groupFolders.Size = new Size(656, 124);
        groupFolders.TabIndex = 0;
        groupFolders.TabStop = false;
        groupFolders.Text = "Folders";
        //
        // labelCatalog
        //
        labelCatalog.AutoSize = true;
        labelCatalog.Location = new Point(12, 28);
        labelCatalog.Name = "labelCatalog";
        labelCatalog.TabIndex = 0;
        labelCatalog.Text = "Mission catalog";
        //
        // textCatalog
        //
        textCatalog.Location = new Point(180, 24);
        textCatalog.Name = "textCatalog";
        textCatalog.Size = new Size(384, 23);
        textCatalog.TabIndex = 1;
        //
        // buttonCatalog
        //
        buttonCatalog.Location = new Point(572, 23);
        buttonCatalog.Name = "buttonCatalog";
        buttonCatalog.Size = new Size(72, 27);
        buttonCatalog.TabIndex = 2;
        buttonCatalog.Text = "Browse...";
        buttonCatalog.UseVisualStyleBackColor = true;
        buttonCatalog.Click += buttonCatalog_Click;
        //
        // labelOutput
        //
        labelOutput.AutoSize = true;
        labelOutput.Location = new Point(12, 60);
        labelOutput.Name = "labelOutput";
        labelOutput.TabIndex = 3;
        labelOutput.Text = "Output folder (book, pages)";
        //
        // textOutput
        //
        textOutput.Location = new Point(180, 56);
        textOutput.Name = "textOutput";
        textOutput.Size = new Size(384, 23);
        textOutput.TabIndex = 4;
        //
        // buttonOutput
        //
        buttonOutput.Location = new Point(572, 55);
        buttonOutput.Name = "buttonOutput";
        buttonOutput.Size = new Size(72, 27);
        buttonOutput.TabIndex = 5;
        buttonOutput.Text = "Browse...";
        buttonOutput.UseVisualStyleBackColor = true;
        buttonOutput.Click += buttonOutput_Click;
        //
        // labelKneeboard
        //
        labelKneeboard.AutoSize = true;
        labelKneeboard.Location = new Point(12, 92);
        labelKneeboard.Name = "labelKneeboard";
        labelKneeboard.TabIndex = 6;
        labelKneeboard.Text = "Kneeboard folder (DT: tabs)";
        //
        // textKneeboard
        //
        textKneeboard.Location = new Point(180, 88);
        textKneeboard.Name = "textKneeboard";
        textKneeboard.Size = new Size(384, 23);
        textKneeboard.TabIndex = 7;
        //
        // buttonKneeboard
        //
        buttonKneeboard.Location = new Point(572, 87);
        buttonKneeboard.Name = "buttonKneeboard";
        buttonKneeboard.Size = new Size(72, 27);
        buttonKneeboard.TabIndex = 8;
        buttonKneeboard.Text = "Browse...";
        buttonKneeboard.UseVisualStyleBackColor = true;
        buttonKneeboard.Click += buttonKneeboard_Click;
        //
        // groupDcs
        //
        groupDcs.Controls.AddRange(new Control[] { labelSkill, comboSkill, checkWingman, checkSquadrons, checkAuftrag });
        groupDcs.Location = new Point(12, 144);
        groupDcs.Name = "groupDcs";
        groupDcs.Size = new Size(656, 148);
        groupDcs.TabIndex = 1;
        groupDcs.TabStop = false;
        groupDcs.Text = "DCS options (read at the next mission load)";
        //
        // labelSkill
        //
        labelSkill.AutoSize = true;
        labelSkill.Location = new Point(12, 29);
        labelSkill.Name = "labelSkill";
        labelSkill.TabIndex = 0;
        labelSkill.Text = "Airboss skill:";
        //
        // comboSkill
        //
        comboSkill.DropDownStyle = ComboBoxStyle.DropDownList;
        comboSkill.Items.AddRange(new object[] { "(as Theatre.lua)", "Flight Student", "Naval Aviator", "TOPGUN Graduate" });
        comboSkill.Location = new Point(112, 25);
        comboSkill.Name = "comboSkill";
        comboSkill.Size = new Size(220, 23);
        comboSkill.TabIndex = 1;
        //
        // checkWingman
        //
        checkWingman.AutoSize = true;
        checkWingman.Location = new Point(12, 60);
        checkWingman.Name = "checkWingman";
        checkWingman.TabIndex = 2;
        checkWingman.Text = "AI wingman by default (grey = as Theatre.lua)";
        checkWingman.UseVisualStyleBackColor = true;
        checkWingman.ThreeState = true;
        checkWingman.CheckState = CheckState.Indeterminate;
        //
        // checkSquadrons
        //
        checkSquadrons.AutoSize = true;
        checkSquadrons.Location = new Point(12, 88);
        checkSquadrons.Name = "checkSquadrons";
        checkSquadrons.TabIndex = 3;
        checkSquadrons.Text = "Carrier squadrons fly (grey = as each carrier's file)";
        checkSquadrons.UseVisualStyleBackColor = true;
        checkSquadrons.ThreeState = true;
        checkSquadrons.CheckState = CheckState.Indeterminate;
        //
        // checkAuftrag
        //
        checkAuftrag.AutoSize = true;
        checkAuftrag.Location = new Point(12, 116);
        checkAuftrag.Name = "checkAuftrag";
        checkAuftrag.TabIndex = 4;
        checkAuftrag.Text = "Show AUFTRAG messages on screen (off: the log only)";
        checkAuftrag.UseVisualStyleBackColor = true;
        //
        // groupBook
        //
        groupBook.Controls.AddRange(new Control[] { checkFollow });
        groupBook.Location = new Point(12, 300);
        groupBook.Name = "groupBook";
        groupBook.Size = new Size(656, 56);
        groupBook.TabIndex = 2;
        groupBook.TabStop = false;
        groupBook.Text = "Book";
        //
        // checkFollow
        //
        checkFollow.AutoSize = true;
        checkFollow.Location = new Point(12, 24);
        checkFollow.Name = "checkFollow";
        checkFollow.TabIndex = 0;
        checkFollow.Text = "Follow DCS: when DCS starts a different mission, show its Intel Update";
        checkFollow.UseVisualStyleBackColor = true;
        //
        // buttonOk
        //
        buttonOk.Location = new Point(492, 370);
        buttonOk.Name = "buttonOk";
        buttonOk.Size = new Size(85, 27);
        buttonOk.TabIndex = 3;
        buttonOk.Text = "OK";
        buttonOk.UseVisualStyleBackColor = true;
        buttonOk.DialogResult = DialogResult.OK;
        buttonOk.Click += buttonOk_Click;
        //
        // buttonCancel
        //
        buttonCancel.Location = new Point(583, 370);
        buttonCancel.Name = "buttonCancel";
        buttonCancel.Size = new Size(85, 27);
        buttonCancel.TabIndex = 4;
        buttonCancel.Text = "Cancel";
        buttonCancel.UseVisualStyleBackColor = true;
        buttonCancel.DialogResult = DialogResult.Cancel;
        //
        // SettingsForm
        //
        AcceptButton = buttonOk;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        CancelButton = buttonCancel;
        ClientSize = new Size(680, 410);
        Controls.Add(groupFolders);
        Controls.Add(groupDcs);
        Controls.Add(groupBook);
        Controls.Add(buttonOk);
        Controls.Add(buttonCancel);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "SettingsForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Settings";
        groupFolders.ResumeLayout(false);
        groupFolders.PerformLayout();
        groupDcs.ResumeLayout(false);
        groupDcs.PerformLayout();
        groupBook.ResumeLayout(false);
        groupBook.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private GroupBox groupFolders;
    private Label labelCatalog;
    private TextBox textCatalog;
    private Button buttonCatalog;
    private Label labelOutput;
    private TextBox textOutput;
    private Button buttonOutput;
    private Label labelKneeboard;
    private TextBox textKneeboard;
    private Button buttonKneeboard;
    private GroupBox groupDcs;
    private Label labelSkill;
    private ComboBox comboSkill;
    private CheckBox checkWingman;
    private CheckBox checkSquadrons;
    private CheckBox checkAuftrag;
    private GroupBox groupBook;
    private CheckBox checkFollow;
    private Button buttonOk;
    private Button buttonCancel;
}
