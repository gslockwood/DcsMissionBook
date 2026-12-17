namespace DcsMissionBook;

partial class AboutForm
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
        pictureLogo = new PictureBox();
        labelTitle = new Label();
        labelSub = new Label();
        textDetails = new TextBox();
        buttonOk = new Button();
        ((System.ComponentModel.ISupportInitialize)pictureLogo).BeginInit();
        SuspendLayout();
        //
        // pictureLogo
        //
        pictureLogo.Location = new Point(16, 14);
        pictureLogo.Name = "pictureLogo";
        pictureLogo.Size = new Size(112, 112);
        pictureLogo.SizeMode = PictureBoxSizeMode.Zoom;
        pictureLogo.TabIndex = 0;
        pictureLogo.TabStop = false;
        //
        // labelTitle
        //
        labelTitle.AutoSize = true;
        labelTitle.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
        labelTitle.Location = new Point(140, 18);
        labelTitle.Name = "labelTitle";
        labelTitle.Size = new Size(230, 32);
        labelTitle.TabIndex = 1;
        labelTitle.Text = "DCS Mission Book";
        //
        // labelSub
        //
        labelSub.AutoSize = true;
        labelSub.Location = new Point(142, 58);
        labelSub.Name = "labelSub";
        labelSub.Size = new Size(120, 45);
        labelSub.TabIndex = 2;
        labelSub.Text = "Version";
        //
        // textDetails
        //
        textDetails.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        textDetails.Font = new Font("Consolas", 9F);
        textDetails.Location = new Point(16, 140);
        textDetails.Multiline = true;
        textDetails.Name = "textDetails";
        textDetails.ReadOnly = true;
        textDetails.ScrollBars = ScrollBars.Vertical;
        textDetails.Size = new Size(588, 228);
        textDetails.TabIndex = 3;
        //
        // buttonOk
        //
        buttonOk.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        buttonOk.DialogResult = DialogResult.OK;
        buttonOk.Location = new Point(514, 378);
        buttonOk.Name = "buttonOk";
        buttonOk.Size = new Size(90, 31);
        buttonOk.TabIndex = 4;
        buttonOk.Text = "OK";
        buttonOk.UseVisualStyleBackColor = true;
        //
        // AboutForm
        //
        AcceptButton = buttonOk;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        CancelButton = buttonOk;
        ClientSize = new Size(620, 420);
        Controls.Add(pictureLogo);
        Controls.Add(labelTitle);
        Controls.Add(labelSub);
        Controls.Add(textDetails);
        Controls.Add(buttonOk);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "AboutForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "About DCS Mission Book";
        ((System.ComponentModel.ISupportInitialize)pictureLogo).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private PictureBox pictureLogo;
    private Label labelTitle;
    private Label labelSub;
    private TextBox textDetails;
    private Button buttonOk;
}
