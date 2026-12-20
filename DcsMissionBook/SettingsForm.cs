using System.Text.Json;

namespace DcsMissionBook;

/// <summary>
/// 2026-12-19 (George): File > Settings -- what is rarely changed, in group boxes: Folders (catalog, book output,
/// kneeboard), DCS options (Settings.json, read by the Lua at the next mission load: Airboss skill, AI wingman, carrier
/// squadrons, AUFTRAG messages) and Book (Follow DCS). Replaces Tools > Preferences and the DCS options of Tools > DCS
/// Settings (was PreferencesForm, 2026-12-08). What you FLY next (map, play mode, campaign, side, aircraft, start) is in
/// the Next session dialog. Designer form: the layout is in SettingsForm.Designer.cs; MainForm reads and writes the files.
/// </summary>
public partial class SettingsForm : Form
{
    public SettingsForm()
    {
        InitializeComponent();
    }

    /// <summary>Shows the current values: s = the app's settings; dcs = Settings.json (empty = all as Theatre.lua).</summary>
    public SettingsForm(AppSettings s, Dictionary<string, JsonElement> dcs) : this()
    {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        textCatalog.Text = s.CatalogPath;
        textOutput.Text = s.OutputDir;
        textKneeboard.Text = s.KneeboardDir;
        checkFollow.Checked = s.FollowDcs;

        string skill = dcs.TryGetValue("AirbossSkill", out var sk) && sk.ValueKind == JsonValueKind.String ? sk.GetString() ?? "" : "";
        comboSkill.SelectedIndex = Math.Max(0, comboSkill.Items.IndexOf(skill));
        SetTri(checkWingman, dcs, "Wingman");
        SetTri(checkSquadrons, dcs, "CarrierSquadrons");
        checkAuftrag.Checked = dcs.TryGetValue("AuftragMessages", out var am) && am.ValueKind == JsonValueKind.True;
    }

    /// <summary>Copies the folders and Follow DCS into the settings (the caller saves them).</summary>
    public void ApplyTo(AppSettings s)
    {
        s.CatalogPath = textCatalog.Text.Trim();
        s.OutputDir = textOutput.Text.Trim();
        s.KneeboardDir = textKneeboard.Text.Trim();
        s.FollowDcs = checkFollow.Checked;
    }

    /// <summary>What goes into Settings.json: only the boxes set (grey / "(as Theatre.lua)" are left out).</summary>
    public Dictionary<string, object> DcsValues()
    {
        var o = new Dictionary<string, object>();
        if( comboSkill.SelectedIndex > 0 ) o["AirbossSkill"] = (string)comboSkill.SelectedItem!;
        if( checkWingman.CheckState != CheckState.Indeterminate ) o["Wingman"] = checkWingman.Checked;
        if( checkSquadrons.CheckState != CheckState.Indeterminate ) o["CarrierSquadrons"] = checkSquadrons.Checked;
        o["AuftragMessages"] = checkAuftrag.Checked;
        return o;
    }

    /// <summary>A three-state box: true / false from the file, grey (not set) when the file has neither.</summary>
    private static void SetTri(CheckBox box, Dictionary<string, JsonElement> settings, string key)
    {
        box.CheckState = CheckState.Indeterminate;
        if( settings.TryGetValue(key, out var v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False )
            box.CheckState = v.ValueKind == JsonValueKind.True ? CheckState.Checked : CheckState.Unchecked;
    }

    private void buttonOk_Click(object? sender, EventArgs e)
    {
        if( !File.Exists(textCatalog.Text.Trim()) &&
            MessageBox.Show(this, "The catalog file does not exist (DCS writes it at the next session start). Keep it anyway?",
                            "Settings", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes )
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
