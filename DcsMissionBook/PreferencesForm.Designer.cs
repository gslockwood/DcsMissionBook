namespace DcsMissionBook;

partial class PreferencesForm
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
        tableLayout = new TableLayoutPanel();
        labelCatalog = new Label();
        textCatalog = new TextBox();
        buttonCatalog = new Button();
        labelOutput = new Label();
        textOutput = new TextBox();
        buttonOutput = new Button();
        labelKneeboard = new Label();
        textKneeboard = new TextBox();
        buttonKneeboard = new Button();
        labelSide = new Label();
        comboSide = new ComboBox();
        labelFollow = new Label();
        checkFollow = new CheckBox();
        flowButtons = new FlowLayoutPanel();
        buttonCancel = new Button();
        buttonOk = new Button();
        tableLayout.SuspendLayout();
        flowButtons.SuspendLayout();
        SuspendLayout();
        // 
        // tableLayout
        // 
        tableLayout.ColumnCount = 3;
        tableLayout.ColumnStyles.Add(new ColumnStyle());
        tableLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tableLayout.ColumnStyles.Add(new ColumnStyle());
        tableLayout.Controls.Add(labelCatalog, 0, 0);
        tableLayout.Controls.Add(textCatalog, 1, 0);
        tableLayout.Controls.Add(buttonCatalog, 2, 0);
        tableLayout.Controls.Add(labelOutput, 0, 1);
        tableLayout.Controls.Add(textOutput, 1, 1);
        tableLayout.Controls.Add(buttonOutput, 2, 1);
        tableLayout.Controls.Add(labelKneeboard, 0, 2);
        tableLayout.Controls.Add(textKneeboard, 1, 2);
        tableLayout.Controls.Add(buttonKneeboard, 2, 2);
        tableLayout.Controls.Add(labelSide, 0, 3);
        tableLayout.Controls.Add(comboSide, 1, 3);
        tableLayout.Controls.Add(labelFollow, 0, 4);
        tableLayout.Controls.Add(checkFollow, 1, 4);
        tableLayout.Controls.Add(flowButtons, 0, 6);
        tableLayout.Dock = DockStyle.Fill;
        tableLayout.Location = new Point(12, 12);
        tableLayout.Name = "tableLayout";
        tableLayout.RowCount = 7;
        tableLayout.RowStyles.Add(new RowStyle());
        tableLayout.RowStyles.Add(new RowStyle());
        tableLayout.RowStyles.Add(new RowStyle());
        tableLayout.RowStyles.Add(new RowStyle());
        tableLayout.RowStyles.Add(new RowStyle());
        tableLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tableLayout.RowStyles.Add(new RowStyle());
        tableLayout.Size = new Size(736, 243);
        tableLayout.TabIndex = 0;
        // 
        // labelCatalog
        // 
        labelCatalog.Anchor = AnchorStyles.Left;
        labelCatalog.AutoSize = true;
        labelCatalog.Location = new Point(3, 8);
        labelCatalog.Name = "labelCatalog";
        labelCatalog.Size = new Size(90, 15);
        labelCatalog.TabIndex = 0;
        labelCatalog.Text = "Mission catalog";
        // 
        // textCatalog
        // 
        textCatalog.Anchor =  AnchorStyles.Left  |  AnchorStyles.Right ;
        textCatalog.Location = new Point(163, 4);
        textCatalog.Name = "textCatalog";
        textCatalog.Size = new Size(489, 23);
        textCatalog.TabIndex = 1;
        // 
        // buttonCatalog
        // 
        buttonCatalog.AutoSize = true;
        buttonCatalog.Location = new Point(658, 3);
        buttonCatalog.Name = "buttonCatalog";
        buttonCatalog.Size = new Size(75, 25);
        buttonCatalog.TabIndex = 2;
        buttonCatalog.Text = "Browse...";
        buttonCatalog.UseVisualStyleBackColor = true;
        buttonCatalog.Click +=  buttonCatalog_Click ;
        // 
        // labelOutput
        // 
        labelOutput.Anchor = AnchorStyles.Left;
        labelOutput.AutoSize = true;
        labelOutput.Location = new Point(3, 39);
        labelOutput.Name = "labelOutput";
        labelOutput.Size = new Size(154, 15);
        labelOutput.TabIndex = 3;
        labelOutput.Text = "Output folder (book, pages)";
        // 
        // textOutput
        // 
        textOutput.Anchor =  AnchorStyles.Left  |  AnchorStyles.Right ;
        textOutput.Location = new Point(163, 35);
        textOutput.Name = "textOutput";
        textOutput.Size = new Size(489, 23);
        textOutput.TabIndex = 4;
        // 
        // buttonOutput
        // 
        buttonOutput.AutoSize = true;
        buttonOutput.Location = new Point(658, 34);
        buttonOutput.Name = "buttonOutput";
        buttonOutput.Size = new Size(75, 25);
        buttonOutput.TabIndex = 5;
        buttonOutput.Text = "Browse...";
        buttonOutput.UseVisualStyleBackColor = true;
        buttonOutput.Click +=  buttonOutput_Click ;
        // 
        // labelKneeboard
        // 
        labelKneeboard.Anchor = AnchorStyles.Left;
        labelKneeboard.AutoSize = true;
        labelKneeboard.Location = new Point(3, 70);
        labelKneeboard.Name = "labelKneeboard";
        labelKneeboard.Size = new Size(151, 15);
        labelKneeboard.TabIndex = 6;
        labelKneeboard.Text = "Kneeboard folder (DT: tabs)";
        // 
        // textKneeboard
        // 
        textKneeboard.Anchor =  AnchorStyles.Left  |  AnchorStyles.Right ;
        textKneeboard.Location = new Point(163, 66);
        textKneeboard.Name = "textKneeboard";
        textKneeboard.Size = new Size(489, 23);
        textKneeboard.TabIndex = 7;
        // 
        // buttonKneeboard
        // 
        buttonKneeboard.AutoSize = true;
        buttonKneeboard.Location = new Point(658, 65);
        buttonKneeboard.Name = "buttonKneeboard";
        buttonKneeboard.Size = new Size(75, 25);
        buttonKneeboard.TabIndex = 8;
        buttonKneeboard.Text = "Browse...";
        buttonKneeboard.UseVisualStyleBackColor = true;
        buttonKneeboard.Click +=  buttonKneeboard_Click ;
        // 
        // labelSide
        // 
        labelSide.Anchor = AnchorStyles.Left;
        labelSide.AutoSize = true;
        labelSide.Location = new Point(3, 100);
        labelSide.Name = "labelSide";
        labelSide.Size = new Size(63, 15);
        labelSide.TabIndex = 9;
        labelSide.Text = "Player side";
        // 
        // comboSide
        // 
        comboSide.DropDownStyle = ComboBoxStyle.DropDownList;
        comboSide.Items.AddRange(new object[] { "blue", "red" });
        comboSide.Location = new Point(163, 96);
        comboSide.Name = "comboSide";
        comboSide.Size = new Size(120, 23);
        comboSide.TabIndex = 10;
        // 
        // labelFollow
        // 
        labelFollow.Anchor = AnchorStyles.Left;
        labelFollow.AutoSize = true;
        labelFollow.Location = new Point(3, 127);
        labelFollow.Name = "labelFollow";
        labelFollow.Size = new Size(67, 15);
        labelFollow.TabIndex = 11;
        labelFollow.Text = "Follow DCS";
        // 
        // checkFollow
        // 
        checkFollow.AutoSize = true;
        tableLayout.SetColumnSpan(checkFollow, 2);
        checkFollow.Location = new Point(163, 125);
        checkFollow.Name = "checkFollow";
        checkFollow.Size = new Size(330, 19);
        checkFollow.TabIndex = 12;
        checkFollow.Text = "When DCS starts a different mission, show its Intel Update";
        checkFollow.UseVisualStyleBackColor = true;
        // 
        // flowButtons
        // 
        flowButtons.AutoSize = true;
        tableLayout.SetColumnSpan(flowButtons, 3);
        flowButtons.Controls.Add(buttonCancel);
        flowButtons.Controls.Add(buttonOk);
        flowButtons.Dock = DockStyle.Fill;
        flowButtons.FlowDirection = FlowDirection.RightToLeft;
        flowButtons.Location = new Point(3, 203);
        flowButtons.Name = "flowButtons";
        flowButtons.Size = new Size(730, 37);
        flowButtons.TabIndex = 13;
        // 
        // buttonCancel
        // 
        buttonCancel.DialogResult = DialogResult.Cancel;
        buttonCancel.Location = new Point(637, 3);
        buttonCancel.Name = "buttonCancel";
        buttonCancel.Size = new Size(90, 31);
        buttonCancel.TabIndex = 1;
        buttonCancel.Text = "Cancel";
        buttonCancel.UseVisualStyleBackColor = true;
        // 
        // buttonOk
        // 
        buttonOk.DialogResult = DialogResult.OK;
        buttonOk.Location = new Point(541, 3);
        buttonOk.Name = "buttonOk";
        buttonOk.Size = new Size(90, 31);
        buttonOk.TabIndex = 0;
        buttonOk.Text = "OK";
        buttonOk.UseVisualStyleBackColor = true;
        buttonOk.Click +=  buttonOk_Click ;
        // 
        // PreferencesForm
        // 
        AcceptButton = buttonOk;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        CancelButton = buttonCancel;
        ClientSize = new Size(760, 267);
        Controls.Add(tableLayout);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "PreferencesForm";
        Padding = new Padding(12);
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Preferences";
        tableLayout.ResumeLayout(false);
        tableLayout.PerformLayout();
        flowButtons.ResumeLayout(false);
        ResumeLayout(false);
    }

    #endregion

    private TableLayoutPanel tableLayout;
    private Label labelCatalog;
    private TextBox textCatalog;
    private Button buttonCatalog;
    private Label labelOutput;
    private TextBox textOutput;
    private Button buttonOutput;
    private Label labelKneeboard;
    private TextBox textKneeboard;
    private Button buttonKneeboard;
    private Label labelSide;
    private ComboBox comboSide;
    private Label labelFollow;
    private CheckBox checkFollow;
    private FlowLayoutPanel flowButtons;
    private Button buttonCancel;
    private Button buttonOk;
}
