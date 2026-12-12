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
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); // 2026-12-09
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(620, 420);

        // 2026-12-10: the big icon (embedded: the exe's own icon handle is only 32 px) + the csproj's product info
        var asm = typeof(AboutForm).Assembly;
        var logo = new PictureBox { Location = new Point(16, 14), Size = new Size(112, 112), SizeMode = PictureBoxSizeMode.Zoom };
        using( var st = asm.GetManifestResourceStream("DcsMissionBook.MissionBook.ico") )
        {
            if( st != null ) { using var ico = new Icon(st, 256, 256); logo.Image = ico.ToBitmap(); }
        }
        string product = asm.GetCustomAttribute<AssemblyProductAttribute>()?.Product ?? "DCS Mission Book";
        string company = asm.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company ?? "";
        string copyright = asm.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? "";
        string description = asm.GetCustomAttribute<AssemblyDescriptionAttribute>()?.Description ?? "";
        var title = new Label { Text = product, Font = new Font(Font.FontFamily, 18, FontStyle.Bold), AutoSize = true, Location = new Point(140, 18) };
        var sub = new Label
        {
            Text = $"Version {VersionOf(asm)}  \u2022  {company}\r\n{copyright}\r\n{description}",
            AutoSize = true, Location = new Point(142, 58),
        };
        var details = new TextBox
        {
            Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Location = new Point(16, 140), Size = new Size(588, 228),
            Text = string.Join("\r\n", new[]
            {
                "Library   GreenFlashSoftware.DcsMissionBook " + VersionOf(typeof(EsriSatelliteImageService).Assembly),
                "Runtime   " + RuntimeInformation.FrameworkDescription,
                "",
                "Root      " + GreenFlashSoftware.DcsMissionBook.GslRoot.Find() + "   (" + GreenFlashSoftware.DcsMissionBook.GslRoot.RootFile + ")", // 2026-12-12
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
        Controls.AddRange(new Control[] { logo, title, sub, details, ok });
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
