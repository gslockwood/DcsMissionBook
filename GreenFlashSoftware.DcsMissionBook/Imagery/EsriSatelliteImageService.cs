using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using GreenFlashSoftware.DcsMissionBook.Model;

namespace GreenFlashSoftware.DcsMissionBook.Imagery;

/// <summary>
/// Esri World Imagery (ArcGIS REST "export") -- the same request as Tools\Get-SatImage.ps1. The image is marked like
/// an intelligence photo: a red ring on the site centre, a 500 m scale bar, a north arrow.
/// Credit: "Esri, Maxar, Earthstar Geographics, and the GIS User Community". UNVERIFIED: Esri's terms for this use.
/// </summary>
public sealed class EsriSatelliteImageService : ISatelliteImageService, IDisposable
{
    public const string Credit = "Imagery: Esri, Maxar, Earthstar Geographics, and the GIS User Community";
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(60) };
    private readonly int _sizePx;

    public EsriSatelliteImageService(int sizePx = 1600) => _sizePx = sizePx;

    public async Task<string> GetImageAsync(SiteEntry site, string cacheDir, CancellationToken ct = default)
    {
        Directory.CreateDirectory(cacheDir);
        var inv = CultureInfo.InvariantCulture;
        string key = string.Format(inv, "{0}_{1:F5}_{2:F5}_{3:F1}km", Safe(site.Name), site.Lat, site.Lon, site.RadiusKm);
        string marked = Path.Combine(cacheDir, key + ".jpg");
        if (File.Exists(marked)) return marked;

        double dLat = site.RadiusKm / 111.32;
        double dLon = site.RadiusKm / (111.32 * Math.Cos(site.Lat * Math.PI / 180));
        string bbox = string.Format(inv, "{0},{1},{2},{3}", site.Lon - dLon, site.Lat - dLat, site.Lon + dLon, site.Lat + dLat);
        string url = "https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/export" +
                     $"?bbox={bbox}&bboxSR=4326&imageSR=3857&size={_sizePx},{_sizePx}&format=jpg&f=image";

        byte[] raw = await _http.GetByteArrayAsync(url, ct).ConfigureAwait(false);
        using var ms = new MemoryStream(raw);
        using var src = Image.FromStream(ms);
        using var bmp = new Bitmap(src);
        Mark(bmp, site.RadiusKm);
        bmp.Save(marked, ImageFormat.Jpeg);
        return marked;
    }

    /// <summary>Red ring + ticks on the centre, a 500 m scale bar (bottom left), a north arrow (top right).</summary>
    private static void Mark(Bitmap bmp, double radiusKm)
    {
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int w = bmp.Width, h = bmp.Height, cx = w / 2, cy = h / 2, r = (int)(w * 0.06);
        using var red = new Pen(Color.FromArgb(255, 40, 40), Math.Max(3, w / 320f));
        g.DrawEllipse(red, cx - r, cy - r, 2 * r, 2 * r);
        int t = r / 2;
        g.DrawLine(red, cx - r - t, cy, cx - r - 6, cy); g.DrawLine(red, cx + r + 6, cy, cx + r + t, cy);
        g.DrawLine(red, cx, cy - r - t, cx, cy - r - 6); g.DrawLine(red, cx, cy + r + 6, cx, cy + r + t);

        float pxPerKm = (float)(w / (2 * radiusKm));
        float bar = 0.5f * pxPerKm;
        using var font = new Font("Segoe UI", Math.Max(12, w / 48f), FontStyle.Bold, GraphicsUnit.Pixel);
        float x0 = w * 0.025f, y0 = h - h * 0.045f;
        g.FillRectangle(Brushes.Black, x0 - 10, y0 - font.Height - 14, bar + 20, font.Height + 28);
        using var white = new Pen(Color.White, Math.Max(4, w / 200f));
        g.DrawLine(white, x0, y0, x0 + bar, y0);
        g.DrawString("500 m", font, Brushes.White, x0, y0 - font.Height - 8);

        float nx = w - w * 0.06f, ny = h * 0.015f, nw = w * 0.045f;
        g.FillRectangle(Brushes.Black, nx, ny, nw, nw * 1.15f);
        g.DrawString("N", font, Brushes.White, nx + nw / 2 - font.Height / 3f, ny);
        g.FillPolygon(Brushes.White, new[] {
            new PointF(nx + nw / 2, ny + nw * 0.55f), new PointF(nx + nw * 0.25f, ny + nw), new PointF(nx + nw * 0.75f, ny + nw) });
    }

    private static string Safe(string s) => string.Concat(s.Where(ch => char.IsLetterOrDigit(ch) || ch is ' ' or '-' or '_')).Trim();

    public void Dispose() => _http.Dispose();
}
