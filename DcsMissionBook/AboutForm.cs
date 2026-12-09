using System.Reflection;
using System.Runtime.InteropServices;
using GreenFlashSoftware.DcsMissionBook.Imagery;

namespace DcsMissionBook;

/// <summary>2026-12-08: Help > About -- name, version, maker, the files in use and the credits. Code-only form.</summary>
public sealed class AboutForm : Form
{
    public AboutForm(AppSettings s)
    {
        Text = "About DCS Mission Book";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(620, 420);

        var title = new Label { Text = "DCS Mission Book", Font = new Font(Font.FontFamily, 18, FontStyle.Bold), AutoSize = true, Location = new Point(16, 14) };
        var sub = new Label
        {
            Text = $"Version {VersionOf(typeof(AboutForm).Assembly)}  \u2022  GreenFlashSoftware\r\n" +
                   "The DynamicTheatre campaign's Mission Book, Battlefield and Intel Update for DCS World.",
            AutoSize = true, Location = new Point(18, 52),
        };
        var details = new TextBox
        {
            Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Location = new Point(16, 98), Size = new Size(588, 270),
            Text = string.Join("\r\n", new[]
            {
                "Library   GreenFlashSoftware.DcsMissionBook " + VersionOf(typeof(EsriSatelliteImageService).Assembly),
                "Runtime   " + RuntimeInformation.FrameworkDescription,
                "",
                "Settings  " + AppSettings.FilePath,
                "Catalog   " + s.CatalogPath,
                "Output    " + s.OutputDir,
                "Kneeboard " + s.KneeboardDir,
                "",
                "Credits",
                "  " + EsriSatelliteImageService.Credit,
                "  " + EsriOverviewMapService.Credit,
                "  Viewer: Microsoft Edge WebView2",
            }),
            Font = new Font(FontFamily.GenericMonospace, 9),
        };
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true, Location = new Point(530, 380) };
        Controls.AddRange(new Control[] { title, sub, details, ok });
        AcceptButton = ok;
        CancelButton = ok;
    }

    /// <summary>"0.1.0.0" (the informational version without the SDK's "+commit" suffix).</summary>
    private static string VersionOf(Assembly a)
    {
        string? v = a.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if( string.IsNullOrEmpty(v) ) v = a.GetName().Version?.ToString() ?? "";
        int plus = v.IndexOf('+');
        return plus >= 0 ? v[..plus] : v;
    }
}
