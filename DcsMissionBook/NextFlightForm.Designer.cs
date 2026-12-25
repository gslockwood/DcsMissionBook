namespace DcsMissionBook;

partial class NextFlightForm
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
        groupMode = new GroupBox();
        radioCampaign = new RadioButton();
        radioMissions = new RadioButton();
        radioPractice = new RadioButton();
        groupCampaign = new GroupBox();
        comboCampaign = new ComboBox();
        groupCoalition = new GroupBox();
        radioBlue = new RadioButton();
        radioRed = new RadioButton();
        groupSpawn = new GroupBox();
        labelAircraft = new Label();
        comboAircraft = new ComboBox();
        radioLand = new RadioButton();
        comboLandBase = new ComboBox();
        radioCarrier = new RadioButton();
        comboCarrier = new ComboBox(); // 2026-12-23 (George): which carrier
        labelNote = new Label();
        buttonOk = new Button();
        buttonCancel = new Button();
        groupMode.SuspendLayout();
        groupCampaign.SuspendLayout();
        groupCoalition.SuspendLayout();
        groupSpawn.SuspendLayout();
        SuspendLayout();
        //
        // groupMode
        //
        groupMode.Controls.AddRange(new Control[] { radioCampaign, radioMissions, radioPractice });
        groupMode.Location = new Point(12, 12);
        groupMode.Name = "groupMode";
        groupMode.Size = new Size(496, 58);
        groupMode.TabIndex = 1;
        groupMode.TabStop = false;
        groupMode.Text = "Play mode";
        //
        // radioCampaign
        //
        radioCampaign.AutoSize = true;
        radioCampaign.Location = new Point(12, 25);
        radioCampaign.Name = "radioCampaign";
        radioCampaign.TabIndex = 0;
        radioCampaign.TabStop = true;
        radioCampaign.Text = "Campaign";
        radioCampaign.UseVisualStyleBackColor = true;
        radioCampaign.CheckedChanged += radioCampaign_CheckedChanged;
        //
        // radioMissions
        //
        radioMissions.AutoSize = true;
        radioMissions.Location = new Point(120, 25);
        radioMissions.Name = "radioMissions";
        radioMissions.TabIndex = 1;
        radioMissions.TabStop = true;
        radioMissions.Text = "Missions";
        radioMissions.UseVisualStyleBackColor = true;
        //
        // radioPractice
        //
        radioPractice.AutoSize = true;
        radioPractice.Location = new Point(228, 25);
        radioPractice.Name = "radioPractice";
        radioPractice.TabIndex = 2;
        radioPractice.TabStop = true;
        radioPractice.Text = "Practice (nothing saved)";
        radioPractice.UseVisualStyleBackColor = true;
        //
        // groupCampaign
        //
        groupCampaign.Controls.AddRange(new Control[] { comboCampaign });
        groupCampaign.Location = new Point(12, 78);
        groupCampaign.Name = "groupCampaign";
        groupCampaign.Size = new Size(496, 58);
        groupCampaign.TabIndex = 2;
        groupCampaign.TabStop = false;
        groupCampaign.Text = "Campaign (Campaign mode)";
        //
        // comboCampaign
        //
        comboCampaign.DropDownStyle = ComboBoxStyle.DropDownList;
        comboCampaign.Location = new Point(12, 24);
        comboCampaign.Name = "comboCampaign";
        comboCampaign.Size = new Size(300, 23);
        comboCampaign.TabIndex = 0;
        //
        // groupCoalition
        //
        groupCoalition.Controls.AddRange(new Control[] { radioBlue, radioRed });
        groupCoalition.Location = new Point(12, 144);
        groupCoalition.Name = "groupCoalition";
        groupCoalition.Size = new Size(496, 54);
        groupCoalition.TabIndex = 3;
        groupCoalition.TabStop = false;
        groupCoalition.Text = "Coalition";
        groupCoalition.Enabled = false; // 2026-12-18: blue only for now (TODO RED PLAYER)
        //
        // radioBlue
        //
        radioBlue.AutoSize = true;
        radioBlue.Location = new Point(12, 23);
        radioBlue.Name = "radioBlue";
        radioBlue.TabIndex = 0;
        radioBlue.TabStop = true;
        radioBlue.Text = "Blue";
        radioBlue.UseVisualStyleBackColor = true;
        radioBlue.CheckedChanged += radioBlue_CheckedChanged;
        //
        // radioRed
        //
        radioRed.AutoSize = true;
        radioRed.Location = new Point(100, 23);
        radioRed.Name = "radioRed";
        radioRed.TabIndex = 1;
        radioRed.TabStop = true;
        radioRed.Text = "Red";
        radioRed.UseVisualStyleBackColor = true;
        //
        // groupSpawn
        //
        groupSpawn.Controls.AddRange(new Control[] { labelAircraft, comboAircraft, radioLand, comboLandBase, radioCarrier, comboCarrier });
        groupSpawn.Location = new Point(12, 206);
        groupSpawn.Name = "groupSpawn";
        groupSpawn.Size = new Size(496, 118);
        groupSpawn.TabIndex = 4;
        groupSpawn.TabStop = false;
        groupSpawn.Text = "Player Spawn Location";
        //
        // labelAircraft
        //
        labelAircraft.AutoSize = true;
        labelAircraft.Location = new Point(12, 29);
        labelAircraft.Name = "labelAircraft";
        labelAircraft.TabIndex = 0;
        labelAircraft.Text = "Aircraft:";
        //
        // comboAircraft
        //
        comboAircraft.DropDownStyle = ComboBoxStyle.DropDownList;
        comboAircraft.Location = new Point(96, 25);
        comboAircraft.Name = "comboAircraft";
        comboAircraft.Size = new Size(240, 23);
        comboAircraft.TabIndex = 1;
        comboAircraft.SelectedIndexChanged += comboAircraft_SelectedIndexChanged;
        //
        // radioLand
        //
        radioLand.AutoSize = true;
        radioLand.Location = new Point(12, 59);
        radioLand.Name = "radioLand";
        radioLand.TabIndex = 2;
        radioLand.TabStop = true;
        radioLand.Text = "Land";
        radioLand.UseVisualStyleBackColor = true;
        radioLand.CheckedChanged += radioLand_CheckedChanged;
        //
        // comboLandBase
        //
        comboLandBase.DropDownStyle = ComboBoxStyle.DropDownList;
        comboLandBase.Location = new Point(96, 56);
        comboLandBase.Name = "comboLandBase";
        comboLandBase.Size = new Size(280, 23);
        comboLandBase.TabIndex = 3;
        //
        // radioCarrier
        //
        radioCarrier.AutoSize = true;
        radioCarrier.Location = new Point(12, 88);
        radioCarrier.Name = "radioCarrier";
        radioCarrier.TabIndex = 4;
        radioCarrier.TabStop = true;
        radioCarrier.Text = "Carrier";
        radioCarrier.UseVisualStyleBackColor = true;
        //
        // comboCarrier -- 2026-12-23 (George): which of our side's carriers (BasicCarrier chiefs of the map)
        //
        comboCarrier.DropDownStyle = ComboBoxStyle.DropDownList;
        comboCarrier.Location = new Point(96, 86);
        comboCarrier.Name = "comboCarrier";
        comboCarrier.Size = new Size(280, 23);
        comboCarrier.TabIndex = 5;
        //
        // labelNote
        //
        labelNote.AutoSize = true;
        labelNote.Location = new Point(12, 334);
        labelNote.Name = "labelNote";
        labelNote.TabIndex = 5;
        labelNote.Text = "These apply from the next mission load, on this map.";
        labelNote.ForeColor = Color.DimGray;
        //
        // buttonOk
        //
        buttonOk.Location = new Point(332, 362);
        buttonOk.Name = "buttonOk";
        buttonOk.Size = new Size(85, 27);
        buttonOk.TabIndex = 6;
        buttonOk.Text = "OK";
        buttonOk.UseVisualStyleBackColor = true;
        buttonOk.DialogResult = DialogResult.OK;
        buttonOk.Click += buttonOk_Click;
        //
        // buttonCancel
        //
        buttonCancel.Location = new Point(423, 362);
        buttonCancel.Name = "buttonCancel";
        buttonCancel.Size = new Size(85, 27);
        buttonCancel.TabIndex = 7;
        buttonCancel.Text = "Cancel";
        buttonCancel.UseVisualStyleBackColor = true;
        buttonCancel.DialogResult = DialogResult.Cancel;
        //
        // NextFlightForm
        //
        AcceptButton = buttonOk;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        CancelButton = buttonCancel;
        ClientSize = new Size(520, 402);
        Controls.Add(groupMode);
        Controls.Add(groupCampaign);
        Controls.Add(groupCoalition);
        Controls.Add(groupSpawn);
        Controls.Add(labelNote);
        Controls.Add(buttonOk);
        Controls.Add(buttonCancel);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "NextFlightForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Next flight";
        groupMode.ResumeLayout(false);
        groupMode.PerformLayout();
        groupCampaign.ResumeLayout(false);
        groupCampaign.PerformLayout();
        groupCoalition.ResumeLayout(false);
        groupCoalition.PerformLayout();
        groupSpawn.ResumeLayout(false);
        groupSpawn.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private GroupBox groupMode;
    private RadioButton radioCampaign;
    private RadioButton radioMissions;
    private RadioButton radioPractice;
    private GroupBox groupCampaign;
    private ComboBox comboCampaign;
    private GroupBox groupCoalition;
    private RadioButton radioBlue;
    private RadioButton radioRed;
    private GroupBox groupSpawn;
    private Label labelAircraft;
    private ComboBox comboAircraft;
    private RadioButton radioLand;
    private ComboBox comboLandBase;
    private RadioButton radioCarrier;
    private ComboBox comboCarrier;
    private Label labelNote;
    private Button buttonOk;
    private Button buttonCancel;
}
