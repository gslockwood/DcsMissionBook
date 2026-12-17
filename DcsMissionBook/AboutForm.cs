using System.Reflection;
using System.Runtime.InteropServices;
using GreenFlashSoftware.DcsMissionBook.Imagery;

namespace DcsMissionBook;

/// <summary>2026-12-08: Help > About -- name, version, maker, the files in use and the credits.
/// 2026-12-17: a designer form (layout in AboutForm.Designer.cs); this file fills in the texts.</summary>
public partial class AboutForm : Form
{
    public AboutForm()
    {
        InitializeComponent();
    }

    public AboutForm(AppSettings s) : this()
    {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); // 2026-12-09

        // 2026-12-10: the big icon (embedded: the exe's own icon handle is only 32 px) + the csproj's product info
        var asm = typeof(AboutForm).Assembly;
        using( var st = asm.GetManifestResourceStream("DcsMissionBook.MissionBook.ico") )
        {
            if( st != null ) { using var ico = new Icon(st, 256, 256); pictureLogo.Image = ico.ToBitmap(); }
        }
        string product = asm.GetCustomAttribute<AssemblyProductAttribute>()?.Product ?? "DCS Mission Book";
        string company = asm.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company ?? "";
        string copyright = asm.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? "";
        string description = asm.GetCustomAttribute<AssemblyDescriptionAttribute>()?.Description ?? "";
        labelTitle.Text = product;
        labelSub.Text = $"Version {VersionOf(asm)}  \u2022  {company}\r\n{copyright}\r\n{description}";
        textDetails.Text = string.Join("\r\n", new[]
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
        });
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
