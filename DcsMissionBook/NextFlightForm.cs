namespace DcsMissionBook;

/// <summary>
/// 2026-12-19 (George): NEXT FLIGHT > Change... -- what you FLY next on the MAP SHOWN (the map is chosen in the View row,
/// not here: looking at a map's book never changes your next flight). The PLAY MODE for that map (Campaign / Missions / Practice -> Data\PlayMode.json,
/// one choice per map, read by the Lua at mission load), the CAMPAIGN (Campaign mode only), the COALITION (blue only for
/// now: DynamicTheatre_TODO "RED PLAYER"), the AIRCRAFT and where it starts (Land + its base, or Carrier ->
/// NextFlight.json). Was Tools > DCS Settings (DcsSettingsForm, 2026-12-17); its DCS options moved to Settings.
/// Designer form: the layout is in NextFlightForm.Designer.cs. It only shows and hands back values -- MainForm reads
/// and writes the files.
/// </summary>
public partial class NextFlightForm : Form
{
    public NextFlightForm()
    {
        InitializeComponent();
    }

    private Func<string, (string Mode, string Campaign)> _modeFor = _ => ("Missions", "");
    private Func<string, List<string>> _campaignsFor = _ => new();
    private Func<string, List<string>> _basesFor = _ => new();
    private string _landBase = "", _landBaseMap = "";
    // 2026-12-23 (George): carriersFor(map, side) = that side's carriers on the map; the carrier picked (and its map)
    private Func<string, string, List<string>> _carriersFor = (_, _) => new();
    private string _carrier = "", _carrierMap = "";

    /// <summary>map = the map shown (the one this edits); modeFor(map) = its play mode and campaign now;
    /// campaignsFor(map) = its campaigns; basesFor(map) = our side's airfields there; landBase / landBaseMap = the land
    /// base picked (and its map); start = "Land" | "Carrier"; aircraft = the playable aircraft (side, DCS type, has
    /// UniversalLand / UniversalCarrier -- accumulatedTemplates.json); side / type = the current pick.</summary>
    public NextFlightForm(string map, Func<string, (string Mode, string Campaign)> modeFor,
        Func<string, List<string>> campaignsFor, Func<string, List<string>> basesFor, string landBase, string landBaseMap,
        string start, IEnumerable<(string Side, string Type, bool Land, bool Carrier)>? aircraft, string side, string type,
        Func<string, string, List<string>>? carriersFor = null, string carrier = "", string carrierMap = "") : this()
    {
        if( carriersFor != null ) _carriersFor = carriersFor;
        _carrier = carrier;
        _carrierMap = carrierMap;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        _modeFor = modeFor;
        _campaignsFor = campaignsFor;
        _basesFor = basesFor;
        _landBase = landBase;
        _landBaseMap = landBaseMap;

        radioCarrier.Checked = start == "Carrier";
        radioLand.Checked = !radioCarrier.Checked;

        _all = aircraft?.ToList() ?? new();
        if( _all.Count == 0 ) _all.Add(("blue", "FA-18C_hornet", true, true));
        _type0 = type;
        radioRed.Checked = string.Equals(side, "red", StringComparison.OrdinalIgnoreCase);
        radioBlue.Checked = !radioRed.Checked;
        FillAircraft();

        _map = map;
        Text = "Next flight -- " + map;
        FillForMap(map);
    }

    private string _map = "";

    /// <summary>The map's play mode, its campaigns and its land bases.</summary>
    private void FillForMap(string map)
    {
        var (mode, campaign) = _modeFor(map);
        radioCampaign.Checked = mode == "Campaign";
        radioPractice.Checked = mode == "Practice";
        radioMissions.Checked = !radioCampaign.Checked && !radioPractice.Checked;

        comboCampaign.Items.Clear();
        foreach( var c in _campaignsFor(map) ) comboCampaign.Items.Add(c);
        comboCampaign.SelectedItem = campaign;
        if( comboCampaign.SelectedIndex < 0 && comboCampaign.Items.Count > 0 ) comboCampaign.SelectedIndex = 0;
        groupCampaign.Enabled = radioCampaign.Checked;

        string keep = string.Equals(_landBaseMap, map, StringComparison.OrdinalIgnoreCase) ? _landBase : "";
        comboLandBase.Items.Clear();
        comboLandBase.Items.Add("(its ME base)");
        foreach( var b in _basesFor(map) ) comboLandBase.Items.Add(b);
        comboLandBase.SelectedIndex = Math.Max(0, comboLandBase.Items.IndexOf(keep));
        FillCarriers();
        UpdateStartChoices();
    }

    /// <summary>2026-12-23 (George): the Carrier list = every valid carrier of the ticked side (BasicCarrier); "(the mission's
    /// carrier)" = no override (the carrier the mission's Lua sets).</summary>
    private void FillCarriers()
    {
        if( _map.Length == 0 ) return;
        string keep = comboCarrier.SelectedIndex > 0 ? Carrier
            : string.Equals(_carrierMap, _map, StringComparison.OrdinalIgnoreCase) ? _carrier : "";
        comboCarrier.Items.Clear();
        comboCarrier.Items.Add("(the mission's carrier)");
        foreach( var c in _carriersFor(_map, radioRed.Checked ? "red" : "blue") ) comboCarrier.Items.Add(c);
        int at = keep.Length == 0 ? -1 : comboCarrier.Items.Cast<string>().ToList().FindIndex(i => i.EndsWith("[" + keep + "]"));
        comboCarrier.SelectedIndex = Math.Max(0, at);
    }

    /// <summary>The Campaign box is used only in Campaign mode (Missions mode: Theatre.lua's campaign and save).</summary>
    private void radioCampaign_CheckedChanged(object? sender, EventArgs e) => groupCampaign.Enabled = radioCampaign.Checked;

    private List<(string Side, string Type, bool Land, bool Carrier)> _all = new();      // every playable aircraft
    private List<(string Side, string Type, bool Land, bool Carrier)> _aircraft = new(); // those of the coalition ticked
    private string _type0 = "FA-18C_hornet";

    /// <summary>The Aircraft list = the ticked coalition's aircraft (the current type kept if it is there).</summary>
    private void FillAircraft()
    {
        string want = radioRed.Checked ? "red" : "blue";
        string keep = _aircraft.Count > 0 && comboAircraft.SelectedIndex >= 0 ? _aircraft[comboAircraft.SelectedIndex].Type : _type0;
        _aircraft = _all.Where(a => string.Equals(a.Side, want, StringComparison.OrdinalIgnoreCase)).ToList();
        comboAircraft.Items.Clear();
        foreach( var a in _aircraft ) comboAircraft.Items.Add(a.Type);
        int i = _aircraft.FindIndex(a => string.Equals(a.Type, keep, StringComparison.OrdinalIgnoreCase));
        if( _aircraft.Count > 0 ) comboAircraft.SelectedIndex = Math.Max(0, i); // -> UpdateStartChoices
        groupSpawn.Enabled = _aircraft.Count > 0;
    }

    private void radioBlue_CheckedChanged(object? sender, EventArgs e) { FillAircraft(); FillCarriers(); }
    private void comboAircraft_SelectedIndexChanged(object? sender, EventArgs e) => UpdateStartChoices();
    private void radioLand_CheckedChanged(object? sender, EventArgs e) { comboLandBase.Enabled = radioLand.Checked; comboCarrier.Enabled = radioCarrier.Checked; }

    /// <summary>Land / Carrier only where the aircraft has that template; the land base only for Land.</summary>
    private void UpdateStartChoices()
    {
        if( _aircraft.Count == 0 ) return;
        var a = _aircraft[Math.Max(0, comboAircraft.SelectedIndex)];
        radioLand.Enabled = a.Land;
        radioCarrier.Enabled = a.Carrier;
        if( radioCarrier.Checked && !a.Carrier ) radioLand.Checked = true;
        if( radioLand.Checked && !a.Land && a.Carrier ) radioCarrier.Checked = true;
        comboLandBase.Enabled = radioLand.Checked;
        comboCarrier.Enabled = radioCarrier.Checked;
    }

    private void buttonOk_Click(object? sender, EventArgs e)
    {
        if( radioCampaign.Checked && comboCampaign.SelectedIndex < 0 )
        {
            MessageBox.Show(this, "This map has no campaign to play. Choose Missions or Practice.", "Next flight",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.None; // stay open
        }
    }

    public string Map => _map;
    public string Mode => radioCampaign.Checked ? "Campaign" : radioPractice.Checked ? "Practice" : "Missions";
    /// <summary>The campaign (Campaign mode only; "" otherwise).</summary>
    public string Campaign => radioCampaign.Checked ? comboCampaign.SelectedItem as string ?? "" : "";
    /// <summary>The land base picked; "" = its ME base.</summary>
    public string LandBase => comboLandBase.SelectedIndex > 0 ? (string)comboLandBase.SelectedItem! : "";
    public string Start => radioCarrier.Checked ? "Carrier" : "Land";
    /// <summary>2026-12-23: the carrier TYPE picked (BasicCarrier, e.g. "CVN_75" from "CVN-75 Harry S. Truman  [CVN_75]");
    /// "" = the mission's own carrier.</summary>
    public string Carrier => comboCarrier.SelectedIndex > 0 && comboCarrier.SelectedItem is string s && s.EndsWith("]")
        ? s[(s.LastIndexOf('[') + 1)..^1] : "";
    public string Side => _aircraft.Count > 0 ? _aircraft[Math.Max(0, comboAircraft.SelectedIndex)].Side : (radioRed.Checked ? "red" : "blue");
    public string Aircraft => _aircraft.Count > 0 ? _aircraft[Math.Max(0, comboAircraft.SelectedIndex)].Type : "FA-18C_hornet";
}
