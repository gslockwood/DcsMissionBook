namespace DcsMissionBook;

/// <summary>
/// 2026-12-08: Tools > Preferences -- every setting in DcsMissionBook.json. Shows the current values; OK hands them back
/// with ApplyTo (the caller saves and reloads what changed). Code-only form: no designer file.
/// </summary>
public sealed class PreferencesForm : Form
{
    private readonly TextBox _catalog = new() { Width = 480 };
    private readonly TextBox _output = new() { Width = 480 };
    private readonly TextBox _kneeboard = new() { Width = 480 };
    private readonly ComboBox _side = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };
    private readonly CheckBox _follow = new() { Text = "When DCS starts a different mission, show its Intel Update", AutoSize = true };

    public PreferencesForm(AppSettings s)
    {
        Text = "Preferences";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); // 2026-12-09
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(12);

        var grid = new TableLayoutPanel { ColumnCount = 3, AutoSize = true, Location = new Point(12, 12) };
        AddRow(grid, "Mission catalog", _catalog, () => PickFile(_catalog));
        AddRow(grid, "Output folder (book, pages)", _output, () => PickFolder(_output));
        AddRow(grid, "Kneeboard folder (DT: tabs)", _kneeboard, () => PickFolder(_kneeboard));
        _side.Items.AddRange(new object[] { "blue", "red" });
        AddRow(grid, "Player side", _side, null);
        AddRow(grid, "Follow DCS", _follow, null);

        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 10, 0, 0) };
        buttons.Controls.AddRange(new Control[] { cancel, ok });
        grid.RowCount++;
        grid.Controls.Add(buttons, 0, grid.RowCount - 1);
        grid.SetColumnSpan(buttons, 3);
        Controls.Add(grid);
        AcceptButton = ok;
        CancelButton = cancel;

        _catalog.Text = s.CatalogPath;
        _output.Text = s.OutputDir;
        _kneeboard.Text = s.KneeboardDir;
        _side.SelectedItem = string.Equals(s.PlayerSide, "red", StringComparison.OrdinalIgnoreCase) ? "red" : "blue";
        _follow.Checked = s.FollowDcs;

        ok.Click += (_, _) =>
        {
            if( !File.Exists(_catalog.Text.Trim()) &&
                MessageBox.Show(this, "The catalog file does not exist (DCS writes it at the next session start). Keep it anyway?",
                                "Preferences", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes )
                DialogResult = DialogResult.None; // stay open
        };
    }

    /// <summary>Copies the edited values into the settings (the caller saves them).</summary>
    public void ApplyTo(AppSettings s)
    {
        s.CatalogPath = _catalog.Text.Trim();
        s.OutputDir = _output.Text.Trim();
        s.KneeboardDir = _kneeboard.Text.Trim();
        s.PlayerSide = _side.SelectedItem as string ?? "blue";
        s.FollowDcs = _follow.Checked;
    }

    private static void AddRow(TableLayoutPanel grid, string label, Control field, Action? browse)
    {
        int row = grid.RowCount++;
        grid.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 8, 0) }, 0, row);
        grid.Controls.Add(field, 1, row);
        if( browse != null )
        {
            var b = new Button { Text = "Browse...", AutoSize = true };
            b.Click += (_, _) => browse();
            grid.Controls.Add(b, 2, row);
        }
    }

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
