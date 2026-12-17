namespace DcsMissionBook;

/// <summary>
/// 2026-12-08: Tools > Preferences -- every setting in DcsMissionBook.json. Shows the current values; OK hands them back
/// with ApplyTo (the caller saves and reloads what changed).
/// 2026-12-17: a designer form (layout in PreferencesForm.Designer.cs); this file holds the behaviour.
/// </summary>
public partial class PreferencesForm : Form
{
    public PreferencesForm()
    {
        InitializeComponent();
    }

    public PreferencesForm(AppSettings s) : this()
    {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); // 2026-12-09
        textCatalog.Text = s.CatalogPath;
        textOutput.Text = s.OutputDir;
        textKneeboard.Text = s.KneeboardDir;
        comboSide.SelectedItem = string.Equals(s.PlayerSide, "red", StringComparison.OrdinalIgnoreCase) ? "red" : "blue";
        checkFollow.Checked = s.FollowDcs;
    }

    /// <summary>Copies the edited values into the settings (the caller saves them).</summary>
    public void ApplyTo(AppSettings s)
    {
        s.CatalogPath = textCatalog.Text.Trim();
        s.OutputDir = textOutput.Text.Trim();
        s.KneeboardDir = textKneeboard.Text.Trim();
        s.PlayerSide = comboSide.SelectedItem as string ?? "blue";
        s.FollowDcs = checkFollow.Checked;
    }

    private void buttonOk_Click(object? sender, EventArgs e)
    {
        if( !File.Exists(textCatalog.Text.Trim()) &&
            MessageBox.Show(this, "The catalog file does not exist (DCS writes it at the next session start). Keep it anyway?",
                            "Preferences", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes )
            DialogResult = DialogResult.None; // stay open
    }

    private void buttonCatalog_Click(object? sender, EventArgs e) => PickFile(textCatalog);
    private void buttonOutput_Click(object? sender, EventArgs e) => PickFolder(textOutput);
    private void buttonKneeboard_Click(object? sender, EventArgs e) => PickFolder(textKneeboard);

    private void PickFile(TextBox box)
    {
        using var dlg = new OpenFileDialog { Filter = "Mission catalog (*.json)|*.json", FileName = box.Text };
        if( dlg.ShowDialog(this) == DialogResult.OK ) box.Text = dlg.FileName;
    }

    private void PickFolder(TextBox box)
    {
        using var dlg = new FolderBrowserDialog { SelectedPath = box.Text };
        if( dlg.ShowDialog(this) == DialogResult.OK ) box.Text = dlg.SelectedPath;
    }
}
