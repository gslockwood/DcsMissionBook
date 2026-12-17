namespace DcsMissionBook;

partial class DcsSettingsForm
{
    /// <summary>Required designer variable.</summary>
    private System.ComponentModel.IContainer? components = null;

    /// <summary>Clean up any resources being used.</summary>
    /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    /// Required method for Designer support - do not modify
    /// the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        tableLayout = new TableLayoutPanel();
        labelSkill = new Label();
        comboSkill = new ComboBox();
        checkWingman = new CheckBox();
        checkSquadrons = new CheckBox();
        checkAuftrag = new CheckBox();
        labelLandBase = new Label();
        comboLandBase = new ComboBox();
        labelNote = new Label();
        flowButtons = new FlowLayoutPanel();
        buttonCancel = new Button();
        buttonSave = new Button();
        tableLayout.SuspendLayout();
        flowButtons.SuspendLayout();
        SuspendLayout();
        // 
        // tableLayout
        // 
        tableLayout.ColumnCount = 2;
        tableLayout.ColumnStyles.Add(new ColumnStyle());
        tableLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tableLayout.Controls.Add(labelSkill, 0, 0);
        tableLayout.Controls.Add(comboSkill, 1, 0);
        tableLayout.Controls.Add(checkWingman, 0, 1);
        tableLayout.Controls.Add(checkSquadrons, 0, 2);
        tableLayout.Controls.Add(checkAuftrag, 0, 3);
        tableLayout.Controls.Add(labelLandBase, 0, 4);
        tableLayout.Controls.Add(comboLandBase, 1, 4);
        tableLayout.Controls.Add(labelNote, 0, 5);
        tableLayout.Controls.Add(flowButtons, 0, 7);
        tableLayout.Dock = DockStyle.Fill;
        tableLayout.Location = new Point(12, 12);
        tableLayout.Name = "tableLayout";
        tableLayout.RowCount = 8;
        tableLayout.RowStyles.Add(new RowStyle());
        tableLayout.RowStyles.Add(new RowStyle());
        tableLayout.RowStyles.Add(new RowStyle());
        tableLayout.RowStyles.Add(new RowStyle());
        tableLayout.RowStyles.Add(new RowStyle());
        tableLayout.RowStyles.Add(new RowStyle());
        tableLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tableLayout.RowStyles.Add(new RowStyle());
        tableLayout.Size = new Size(496, 335);
        tableLayout.TabIndex = 0;
        // 
        // labelSkill
        // 
        labelSkill.Anchor = AnchorStyles.Left;
        labelSkill.AutoSize = true;
        labelSkill.Location = new Point(3, 8);
        labelSkill.Name = "labelSkill";
        labelSkill.Size = new Size(72, 15);
        labelSkill.TabIndex = 0;
        labelSkill.Text = "Airboss skill:";
        // 
        // comboSkill
        // 
        comboSkill.DropDownStyle = ComboBoxStyle.DropDownList;
        comboSkill.Items.AddRange(new object[] { "(as Theatre.lua)", "Flight Student", "Naval Aviator", "TOPGUN Graduate" });
        comboSkill.Location = new Point(112, 3);
        comboSkill.Margin = new Padding(3, 3, 3, 6);
        comboSkill.Name = "comboSkill";
        comboSkill.Size = new Size(220, 23);
        comboSkill.TabIndex = 1;
        // 
        // checkWingman
        // 
        checkWingman.AutoSize = true;
        checkWingman.Checked = true;
        checkWingman.CheckState = CheckState.Indeterminate;
        tableLayout.SetColumnSpan(checkWingman, 2);
        checkWingman.Location = new Point(3, 35);
        checkWingman.Margin = new Padding(3, 3, 3, 6);
        checkWingman.Name = "checkWingman";
        checkWingman.Size = new Size(267, 19);
        checkWingman.TabIndex = 2;
        checkWingman.Text = "AI wingman by default (grey = as Theatre.lua)";
        checkWingman.ThreeState = true;
        // 
        // checkSquadrons
        // 
        checkSquadrons.AutoSize = true;
        checkSquadrons.Checked = true;
        checkSquadrons.CheckState = CheckState.Indeterminate;
        tableLayout.SetColumnSpan(checkSquadrons, 2);
        checkSquadrons.Location = new Point(3, 63);
        checkSquadrons.Margin = new Padding(3, 3, 3, 6);
        checkSquadrons.Name = "checkSquadrons";
        checkSquadrons.Size = new Size(285, 19);
        checkSquadrons.TabIndex = 3;
        checkSquadrons.Text = "Carrier squadrons fly (grey = as each carrier's file)";
        checkSquadrons.ThreeState = true;
        // 
        // checkAuftrag
        // 
        checkAuftrag.AutoSize = true;
        tableLayout.SetColumnSpan(checkAuftrag, 2);
        checkAuftrag.Location = new Point(3, 91);
        checkAuftrag.Margin = new Padding(3, 3, 3, 6);
        checkAuftrag.Name = "checkAuftrag";
        checkAuftrag.Size = new Size(313, 19);
        checkAuftrag.TabIndex = 4;
        checkAuftrag.Text = "Show AUFTRAG messages on screen (off: the log only)";
        // 
        // labelLandBase
        // 
        labelLandBase.Anchor = AnchorStyles.Left;
        labelLandBase.AutoSize = true;
        labelLandBase.Location = new Point(3, 124);
        labelLandBase.Name = "labelLandBase";
        labelLandBase.Size = new Size(103, 15);
        labelLandBase.TabIndex = 5;
        labelLandBase.Text = "Land Hornet base:";
        // 
        // comboLandBase
        // 
        comboLandBase.DropDownStyle = ComboBoxStyle.DropDownList;
        comboLandBase.Location = new Point(112, 119);
        comboLandBase.Margin = new Padding(3, 3, 3, 6);
        comboLandBase.Name = "comboLandBase";
        comboLandBase.Size = new Size(220, 23);
        comboLandBase.TabIndex = 6;
        // 
        // labelNote
        // 
        labelNote.AutoSize = true;
        tableLayout.SetColumnSpan(labelNote, 2);
        labelNote.ForeColor = Color.DimGray;
        labelNote.Location = new Point(3, 159);
        labelNote.Margin = new Padding(3, 11, 3, 0);
        labelNote.Name = "labelNote";
        labelNote.Size = new Size(473, 15);
        labelNote.TabIndex = 7;
        labelNote.Text = "Pre-mission: these apply from the NEXT mission load (the land base: your next slot pick).";
        // 
        // flowButtons
        // 
        flowButtons.AutoSize = true;
        tableLayout.SetColumnSpan(flowButtons, 2);
        flowButtons.Controls.Add(buttonCancel);
        flowButtons.Controls.Add(buttonSave);
        flowButtons.Dock = DockStyle.Fill;
        flowButtons.FlowDirection = FlowDirection.RightToLeft;
        flowButtons.Location = new Point(3, 295);
        flowButtons.Name = "flowButtons";
        flowButtons.Size = new Size(490, 37);
        flowButtons.TabIndex = 8;
        // 
        // buttonCancel
        // 
        buttonCancel.DialogResult = DialogResult.Cancel;
        buttonCancel.Location = new Point(397, 3);
        buttonCancel.Name = "buttonCancel";
        buttonCancel.Size = new Size(90, 31);
        buttonCancel.TabIndex = 1;
        buttonCancel.Text = "Cancel";
        buttonCancel.UseVisualStyleBackColor = true;
        // 
        // buttonSave
        // 
        buttonSave.DialogResult = DialogResult.OK;
        buttonSave.Location = new Point(301, 3);
        buttonSave.Name = "buttonSave";
        buttonSave.Size = new Size(90, 31);
        buttonSave.TabIndex = 0;
        buttonSave.Text = "Save";
        buttonSave.UseVisualStyleBackColor = true;
        // 
        // DcsSettingsForm
        // 
        AcceptButton = buttonSave;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        CancelButton = buttonCancel;
        ClientSize = new Size(520, 359);
        Controls.Add(tableLayout);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "DcsSettingsForm";
        Padding = new Padding(12);
        ShowIcon = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "DCS Settings";
        tableLayout.ResumeLayout(false);
        tableLayout.PerformLayout();
        flowButtons.ResumeLayout(false);
        ResumeLayout(false);
    }

    #endregion

    private TableLayoutPanel tableLayout;
    private Label labelSkill;
    private ComboBox comboSkill;
    private CheckBox checkWingman;
    private CheckBox checkSquadrons;
    private CheckBox checkAuftrag;
    private Label labelLandBase;
    private ComboBox comboLandBase;
    private Label labelNote;
    private FlowLayoutPanel flowButtons;
    private Button buttonCancel;
    private Button buttonSave;
}
