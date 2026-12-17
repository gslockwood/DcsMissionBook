using System.Text.Json;

namespace DcsMissionBook;

/// <summary>
/// 2026-12-17 (George): Tools > DCS Settings -- the pre-mission settings the Lua reads at mission load (Settings.json:
/// Airboss skill, wingman, carrier squadrons, AUFTRAG messages) and the land Hornet's base (NextFlight.json LandBase,
/// read at your next slot pick). Designer form: the layout is in DcsSettingsForm.Designer.cs. It only shows and hands
/// back values -- MainForm reads and writes the files.
/// </summary>
public partial class DcsSettingsForm : Form
{
    public DcsSettingsForm()
    {
        InitializeComponent();
    }

    /// <summary>Shows the current values. settings = Settings.json (empty = all as Theatre.lua); landBases = our side's
    /// airfields; landBase = the current pick ("" = its ME base).</summary>
    public DcsSettingsForm(Dictionary<string, JsonElement> settings, IEnumerable<string> landBases, string landBase) : this()
    {
        string skill = settings.TryGetValue("AirbossSkill", out var sk) && sk.ValueKind == JsonValueKind.String ? sk.GetString() ?? "" : "";
        comboSkill.SelectedIndex = Math.Max(0, comboSkill.Items.IndexOf(skill));
        SetTri(checkWingman, settings, "Wingman");
        SetTri(checkSquadrons, settings, "CarrierSquadrons");
        checkAuftrag.Checked = settings.TryGetValue("AuftragMessages", out var am) && am.ValueKind == JsonValueKind.True;

        comboLandBase.Items.Add("(its ME base)");
        foreach( var name in landBases ) comboLandBase.Items.Add(name);
        comboLandBase.SelectedIndex = Math.Max(0, comboLandBase.Items.IndexOf(landBase));
    }

    /// <summary>A three-state box: true / false from the file, grey (not set) when the file has neither.</summary>
    private static void SetTri(CheckBox box, Dictionary<string, JsonElement> settings, string key)
    {
        box.CheckState = CheckState.Indeterminate;
        if( settings.TryGetValue(key, out var v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False )
            box.CheckState = v.ValueKind == JsonValueKind.True ? CheckState.Checked : CheckState.Unchecked;
    }

    /// <summary>What goes into Settings.json: only the boxes set (grey / "(as Theatre.lua)" are left out).</summary>
    public Dictionary<string, object> SettingsValues()
    {
        var o = new Dictionary<string, object>();
        if( comboSkill.SelectedIndex > 0 ) o["AirbossSkill"] = (string)comboSkill.SelectedItem!;
        if( checkWingman.CheckState != CheckState.Indeterminate ) o["Wingman"] = checkWingman.Checked;
        if( checkSquadrons.CheckState != CheckState.Indeterminate ) o["CarrierSquadrons"] = checkSquadrons.Checked;
        o["AuftragMessages"] = checkAuftrag.Checked;
        return o;
    }

    /// <summary>The land base picked; "" = its ME base.</summary>
    public string LandBase => comboLandBase.SelectedIndex > 0 ? (string)comboLandBase.SelectedItem! : "";
}
