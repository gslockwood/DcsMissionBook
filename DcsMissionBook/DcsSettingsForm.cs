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
    /// airfields; landBase = the current pick ("" = its ME base); start = "Land" | "Carrier" (2026-12-18: where the jet
    /// starts in a .miz without Universal slots -- the Lua's direct spawn).</summary>
    /// 2026-12-18: aircraft = the playable aircraft (side, DCS type, has UniversalLand / UniversalCarrier -- from
    /// accumulatedTemplates.json); side / type = the current pick.
    public DcsSettingsForm(Dictionary<string, JsonElement> settings, IEnumerable<string> landBases, string landBase, string start = "Land",
        IEnumerable<(string Side, string Type, bool Land, bool Carrier)>? aircraft = null, string side = "blue", string type = "FA-18C_hornet") : this()
    {
        string skill = settings.TryGetValue("AirbossSkill", out var sk) && sk.ValueKind == JsonValueKind.String ? sk.GetString() ?? "" : "";
        comboSkill.SelectedIndex = Math.Max(0, comboSkill.Items.IndexOf(skill));
        SetTri(checkWingman, settings, "Wingman");
        SetTri(checkSquadrons, settings, "CarrierSquadrons");
        checkAuftrag.Checked = settings.TryGetValue("AuftragMessages", out var am) && am.ValueKind == JsonValueKind.True;

        comboLandBase.Items.Add("(its ME base)");
        foreach( var name in landBases ) comboLandBase.Items.Add(name);
        comboLandBase.SelectedIndex = Math.Max(0, comboLandBase.Items.IndexOf(landBase));
        // 2026-12-18 (George): Player Spawn Location -- Land (default: there is always land) or Carrier
        radioCarrier.Checked = start == "Carrier";
        radioLand.Checked = !radioCarrier.Checked;
        comboLandBase.Enabled = radioLand.Checked;

        // 2026-12-18 (George): the aircraft -- every <side> / <type> with Universal templates; none read: the blue Hornet.
        // The COALITION (Blue / Red) picks which side's aircraft are listed -- its group box is disabled for now (blue only;
        // red: DynamicTheatre_TODO "RED PLAYER").
        _all = aircraft?.ToList() ?? new();
        if( _all.Count == 0 ) _all.Add(("blue", "FA-18C_hornet", true, true));
        _type0 = type;
        radioRed.Checked = string.Equals(side, "red", StringComparison.OrdinalIgnoreCase);
        radioBlue.Checked = !radioRed.Checked;
        FillAircraft(); // -> UpdateStartChoices
    }

    private List<(string Side, string Type, bool Land, bool Carrier)> _all = new();      // every playable aircraft
    private List<(string Side, string Type, bool Land, bool Carrier)> _aircraft = new(); // those of the coalition ticked
    private string _type0 = "FA-18C_hornet";

    /// <summary>2026-12-18: the Aircraft list = the ticked coalition's aircraft (the current type kept if it is there).</summary>
    private void FillAircraft()
    {
        string want = radioRed.Checked ? "red" : "blue";
        string keep = _aircraft.Count > 0 && comboAircraft.SelectedIndex >= 0 ? _aircraft[comboAircraft.SelectedIndex].Type : _type0;
        _aircraft = _all.Where(a => string.Equals(a.Side, want, StringComparison.OrdinalIgnoreCase)).ToList();
        comboAircraft.Items.Clear();
        foreach( var a in _aircraft ) comboAircraft.Items.Add(a.Type);
        int i = _aircraft.FindIndex(a => string.Equals(a.Type, keep, StringComparison.OrdinalIgnoreCase));
        if( _aircraft.Count > 0 ) comboAircraft.SelectedIndex = Math.Max(0, i); // -> UpdateStartChoices
        groupSpawn.Enabled = _aircraft.Count > 0; // none of that side yet: nothing to start with
    }

    /// <summary>2026-12-18: Blue / Red ticked -> that side's aircraft (fires for both radios: one is unticked, one ticked).</summary>
    private void radioBlue_CheckedChanged(object? sender, EventArgs e) => FillAircraft();

    private void comboAircraft_SelectedIndexChanged(object? sender, EventArgs e) => UpdateStartChoices();

    /// <summary>2026-12-18: Land / Carrier only where the aircraft has that template; the land base only for Land.</summary>
    private void UpdateStartChoices()
    {
        if( _aircraft.Count == 0 ) return;
        var a = _aircraft[Math.Max(0, comboAircraft.SelectedIndex)];
        radioLand.Enabled = a.Land;
        radioCarrier.Enabled = a.Carrier;
        if( radioCarrier.Checked && !a.Carrier ) radioLand.Checked = true;
        if( radioLand.Checked && !a.Land && a.Carrier ) radioCarrier.Checked = true;
        comboLandBase.Enabled = radioLand.Checked;
    }

    /// <summary>2026-12-18: the land base dropdown is used only for a Land start.</summary>
    private void radioLand_CheckedChanged(object? sender, EventArgs e) => comboLandBase.Enabled = radioLand.Checked;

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

    /// <summary>2026-12-18: the start for a .miz without Universal slots: "Land" (default) or "Carrier".</summary>
    public string Start => radioCarrier.Checked ? "Carrier" : "Land";

    /// <summary>2026-12-18: the aircraft picked -- its side ("blue" / "red") and DCS type ("FA-18C_hornet" ...).</summary>
    public string Side => _aircraft.Count > 0 ? _aircraft[Math.Max(0, comboAircraft.SelectedIndex)].Side : (radioRed.Checked ? "red" : "blue");
    public string Aircraft => _aircraft.Count > 0 ? _aircraft[Math.Max(0, comboAircraft.SelectedIndex)].Type : "FA-18C_hornet";
}
