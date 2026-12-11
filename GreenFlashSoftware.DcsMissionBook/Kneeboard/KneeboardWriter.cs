using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using GreenFlashSoftware.DcsMissionBook.Imagery;
using GreenFlashSoftware.DcsMissionBook.Model;

namespace GreenFlashSoftware.DcsMissionBook.Kneeboard;

/// <summary>
/// 2026-12-09 (George): the OpenKneeboard "DT:" pages as PICTURES. An image tab costs OpenKneeboard almost nothing; its
/// web / HTML tabs run a Chromium browser, which caused render stutters in DCS. Written into the kneeboard folder
/// (Preferences: KneeboardDir, e.g. Saved Games\DCS\Kneeboard-DT):
///   Intel\Intel.png        the Intel Update of the mission being flown, as a portrait page with large type
///   Images\1 Target area.jpg   the overview map with its routes, threat rings and markers DRAWN IN
///   Images\2.. Site - name.jpg the satellite picture of each site (the one being flown first)
/// Each file is written under a temp name and moved into place, so OpenKneeboard (which reloads a folder when its files
/// change) never reads half a file. Plain System.Drawing -- no browser anywhere.
/// </summary>
public sealed class KneeboardWriter
{
    public const int PageW = 1080, PageH = 1440;

    private static readonly Color Manila = Color.FromArgb(0xF4, 0xEF, 0xE2);
    private static readonly Color Navy = Color.FromArgb(0x14, 0x23, 0x3A);
    private static readonly Color Steel = Color.FromArgb(0x2F, 0x4A, 0x6D);
    private static readonly Color Sand = Color.FromArgb(0xC9, 0xA2, 0x27);
    private static readonly Color Red = Color.FromArgb(0xA3, 0x26, 0x2A);
    private static readonly Color BandRed = Color.FromArgb(0xB5, 0x12, 0x1B);
    private static readonly Color Grey = Color.FromArgb(0x5A, 0x64, 0x72);
    private static readonly Color Ink = Color.FromArgb(0x1D, 0x23, 0x2B);
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    // ------------------------------------------------------------------------------------------- Intel page

    /// <summary>Intel\Intel.png -- the Intel Update as one portrait page (what does not fit ends with "more in the app").</summary>
    public void WriteIntel(IntelState intel, string dir)
    {
        Directory.CreateDirectory(dir);
        using var bmp = new Bitmap(PageW, PageH);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Manila);
            var page = new Page(g);
            page.Band("EXERCISE  •  INTEL UPDATE  •  EXERCISE");
            page.Title(intel.Mission);
            string asOf = string.IsNullOrEmpty(intel.ThreatsWritten) ? "no threat snapshot yet" : "As of " + intel.ThreatsWritten;
            if (!string.IsNullOrEmpty(intel.GameTime)) asOf += "  (mission clock " + intel.GameTime + ")";
            page.Text(asOf, Grey, 22);
            if (intel.FlyingNow && intel.InSortie) page.Text("Sortie open: its kills are kept after a safe landing", Grey, 22);

            if (intel.Site != null)
            {
                page.Heading("SITE");
                page.Text(intel.Site.Name, Ink, 28, bold: true);
                if (!string.IsNullOrEmpty(intel.SitePick)) page.Text(intel.SitePick, Grey, 22);
                if (!string.IsNullOrEmpty(intel.AgentCallsign)) page.Text("Agent: " + intel.AgentCallsign + "   Laser: " + intel.LaserCode, Ink, 24);
            }

            if (intel.Targets.Count > 0)
            {
                int left = intel.Targets.Count(t => !t.Destroyed);
                page.Heading($"TARGETS  ({left} of {intel.Targets.Count} standing)");
                foreach (var t in intel.Targets)
                {
                    if (!page.Room(70)) break;
                    string state = t.Destroyed ? "DESTROYED" : "standing";
                    page.Text((t.Destroyed ? "■ " : "□ ") + t.Name + "  —  " + state, t.Destroyed ? Red : Ink, 26, bold: !t.Destroyed);
                    if (t.Lat != 0 || t.Lon != 0) page.Text("     " + Ddm(t.Lat, 'N', 'S', 2) + "   " + Ddm(t.Lon, 'E', 'W', 3), Steel, 24, mono: true);
                }
            }

            if (intel.Threats.Count > 0)
            {
                page.Heading("THREATS");
                foreach (var t in intel.Threats)
                {
                    if (!page.Room(40)) break;
                    var colour = t.Status.ToUpperInvariant() is "ACTIVE" or "BACK IN SERVICE" ? Red : Grey;
                    page.Text($"{t.Kind}: {t.Name}  —  {t.Status}" + (string.IsNullOrEmpty(t.Note) ? "" : "  (" + t.Note + ")"), colour, 23);
                }
            }

            if (intel.Site is { Airfields.Count: > 0 })
            {
                page.Heading("AIRFIELDS (now)");
                foreach (var a in intel.Site.Airfields.Take(8))
                {
                    if (!page.Room(36)) break;
                    string state = a.Roles.Contains("RUNWAY DESTROYED") ? "RUNWAY DESTROYED" : "open";
                    if (a.Roles.Contains("WAREHOUSE DESTROYED")) state += ", warehouse destroyed";
                    page.Text($"{a.Name}  {a.DistNM.ToString("0", Inv)} NM / {a.BearingDeg.ToString("000", Inv)}°  {a.Side.ToUpperInvariant()}  {state}",
                        a.Side == "red" ? Red : a.Side == "blue" ? Steel : Grey, 22);
                }
            }
            page.Footer("DynamicTheatre Mission Book • written " + DateTime.Now.ToString("HH:mm", Inv) +
                        (page.Overflowed ? " • more in the app" : ""));
        }
        SavePng(bmp, Path.Combine(dir, "Intel.png"));
    }

    /// <summary>A simple top-down page: band, title, headings and text lines with wrapping.</summary>
    private sealed class Page
    {
        private readonly Graphics _g;
        private float _y = 0;
        private const float Margin = 44;
        public bool Overflowed { get; private set; }
        public Page(Graphics g) => _g = g;

        public bool Room(float h)
        {
            if (_y + h <= PageH - 60) return true;
            Overflowed = true;
            return false;
        }

        public void Band(string text)
        {
            using var b = new SolidBrush(BandRed);
            _g.FillRectangle(b, 0, 0, PageW, 44);
            using var f = new Font("Segoe UI", 20, FontStyle.Bold, GraphicsUnit.Pixel);
            using var tb = new SolidBrush(Color.FromArgb(0xFF, 0xE9, 0xA8));
            var size = _g.MeasureString(text, f);
            _g.DrawString(text, f, tb, (PageW - size.Width) / 2, (44 - size.Height) / 2);
            _y = 64;
        }

        public void Title(string text)
        {
            using var f = new Font("Segoe UI", 46, FontStyle.Bold, GraphicsUnit.Pixel);
            Draw(text, f, Navy);
            using var p = new Pen(Sand, 4);
            _g.DrawLine(p, Margin, _y + 2, PageW - Margin, _y + 2);
            _y += 14;
        }

        public void Heading(string text)
        {
            if (!Room(60)) return;
            _y += 14;
            using var f = new Font("Segoe UI", 24, FontStyle.Bold, GraphicsUnit.Pixel);
            Draw(text, f, Sand);
        }

        public void Text(string text, Color colour, float px, bool bold = false, bool mono = false)
        {
            if (!Room(px * 1.4f)) return;
            using var f = new Font(mono ? "Consolas" : "Segoe UI", px, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
            Draw(text, f, colour);
        }

        public void Footer(string text)
        {
            using var f = new Font("Segoe UI", 18, FontStyle.Regular, GraphicsUnit.Pixel);
            using var b = new SolidBrush(Grey);
            _g.DrawString(text, f, b, Margin, PageH - 40);
        }

        private void Draw(string text, Font f, Color colour)
        {
            using var b = new SolidBrush(colour);
            var rect = new RectangleF(Margin, _y, PageW - 2 * Margin, PageH - _y - 60);
            var size = _g.MeasureString(text, f, (int)rect.Width);
            _g.DrawString(text, f, b, rect);
            _y += size.Height + 4;
        }
    }

    // ------------------------------------------------------------------------------------------- Images

    /// <summary>
    /// Images\ -- "1 Target area.jpg" (the overview with the mission map drawn in) and "2.. Site - name.jpg" (satellite
    /// pictures, the flown site first). The folder's old pictures are removed first (it holds only these).
    /// </summary>
    public void WriteImages(MissionEntry m, OverviewMap? overview, IReadOnlyList<(string Name, string Path)> sitePictures, string dir)
    {
        Directory.CreateDirectory(dir);
        foreach (var old in Directory.GetFiles(dir).Where(f => f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                                                              f.EndsWith(".png", StringComparison.OrdinalIgnoreCase)))
            try { File.Delete(old); } catch (IOException) { /* in use: overwritten below or left */ }
        int n = 1;
        if (overview != null && File.Exists(overview.ImagePath))
            DrawMap(m, overview, Path.Combine(dir, $"{n++} Target area.jpg"));
        foreach (var (name, path) in sitePictures)
        {
            if (!File.Exists(path)) continue;
            string dst = Path.Combine(dir, $"{n++} Site - {Safe(name)}.jpg");
            string tmp = dst + ".tmp";
            File.Copy(path, tmp, true);
            File.Move(tmp, dst, true);
        }
    }

    /// <summary>The overview map at kneeboard size with the mission's rings, zones, routes and markers drawn in.</summary>
    private static void DrawMap(MissionEntry m, OverviewMap ov, string file)
    {
        const int S = 1600, Head = 70;
        using var src = Image.FromFile(ov.ImagePath);
        using var bmp = new Bitmap(S, S + Head);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Navy);
            g.DrawImage(src, 0, Head, S, S);
            PointF P(double lat, double lon) { var (x, y) = ov.Project(lat, lon); return new PointF((float)(x * S), (float)(y * S + Head)); }
            g.SetClip(new Rectangle(0, Head, S, S));

            var map = m.Map;
            if (map != null)
            {
                foreach (var a in map.Areas.Where(a => a.Pts.Count >= 3))
                {
                    var pts = a.Pts.Select(q => P(q.Lat, q.Lon)).ToArray();
                    var c = a.Kind == "restricted" ? Red : Color.FromArgb(0xC7, 0x7C, 0x02);
                    using var fill = new SolidBrush(Color.FromArgb(46, c));
                    using var pen = new Pen(c, 3);
                    g.FillPolygon(fill, pts);
                    g.DrawPolygon(pen, pts);
                }
                foreach (var r in map.Rings.Where(r => r.RadiusNM > 0))
                {
                    var c0 = P(r.Lat, r.Lon);
                    float rad = (float)(ov.KmToFraction(r.RadiusNM * 1.852, r.Lat) * S);
                    var c = r.Kind == "sam" ? (r.Side == "blue" ? Color.FromArgb(0x1F, 0x5A, 0xAA) : Red) : Color.FromArgb(0xC7, 0x7C, 0x02);
                    using var fill = new SolidBrush(Color.FromArgb(r.Kind == "sam" ? 34 : 20, c));
                    using var pen = new Pen(c, 3) { DashStyle = r.Kind == "sam" ? DashStyle.Solid : DashStyle.Dash };
                    g.FillEllipse(fill, c0.X - rad, c0.Y - rad, 2 * rad, 2 * rad);
                    g.DrawEllipse(pen, c0.X - rad, c0.Y - rad, 2 * rad, 2 * rad);
                }
                foreach (var l in map.Lines.Where(l => l.Pts.Count >= 2))
                {
                    var c = l.Kind == "rail" ? Color.FromArgb(0x22, 0x22, 0x22) : l.Kind == "air" ? Color.FromArgb(0x1F, 0x5A, 0xAA) : Color.FromArgb(0x7A, 0x3E, 0x00);
                    using var pen = new Pen(c, 5) { LineJoin = LineJoin.Round, DashStyle = l.Kind == "road" ? DashStyle.Solid : DashStyle.Dash };
                    g.DrawLines(pen, l.Pts.Select(q => P(q.Lat, q.Lon)).ToArray());
                }
            }
            using var labelFont = new Font("Segoe UI", 22, FontStyle.Bold, GraphicsUnit.Pixel);
            using var labelBack = new SolidBrush(Color.FromArgb(205, 0x14, 0x23, 0x3A));
            foreach (var pm in ov.Markers.OrderBy(pm => pm.Marker.Kind == MarkerKind.Target ? 1 : 0))
            {
                var p = new PointF((float)(pm.X * S), (float)(pm.Y * S + Head));
                Color c = pm.Marker.Kind switch
                {
                    MarkerKind.Target => Sand, MarkerKind.Red => Red, MarkerKind.Blue => Color.FromArgb(0x1F, 0x5A, 0xAA),
                    MarkerKind.Start => Color.FromArgb(0x2E, 0x7D, 0x32), MarkerKind.End => Color.Black,
                    MarkerKind.Feature => Sand, MarkerKind.Aaa => Color.FromArgb(0xE0, 0x7B, 0x00), _ => Color.FromArgb(0x6E, 0x6E, 0x6E),
                };
                float rr = pm.Marker.Kind is MarkerKind.Target or MarkerKind.Feature ? 13 : pm.Marker.Kind == MarkerKind.Aaa ? 7 : 10;
                using var b = new SolidBrush(c);
                using var w = new Pen(Color.White, 3);
                if (pm.Marker.Kind is MarkerKind.Target or MarkerKind.Feature)
                {
                    var diamond = new[] { new PointF(p.X, p.Y - rr), new PointF(p.X + rr, p.Y), new PointF(p.X, p.Y + rr), new PointF(p.X - rr, p.Y) };
                    g.FillPolygon(b, diamond);
                    g.DrawPolygon(w, diamond);
                }
                else
                {
                    g.FillEllipse(b, p.X - rr, p.Y - rr, 2 * rr, 2 * rr);
                    g.DrawEllipse(w, p.X - rr, p.Y - rr, 2 * rr, 2 * rr);
                }
                if (pm.Marker.Kind == MarkerKind.Aaa || string.IsNullOrWhiteSpace(pm.Marker.Label)) continue;
                var size = g.MeasureString(pm.Marker.Label, labelFont);
                g.FillRectangle(labelBack, p.X + rr + 4, p.Y - size.Height / 2, size.Width, size.Height);
                using var white = new SolidBrush(Color.White);
                g.DrawString(pm.Marker.Label, labelFont, white, p.X + rr + 4, p.Y - size.Height / 2);
            }
            g.ResetClip();
            using var titleFont = new Font("Segoe UI", 34, FontStyle.Bold, GraphicsUnit.Pixel);
            using var smallFont = new Font("Segoe UI", 22, FontStyle.Regular, GraphicsUnit.Pixel);
            using var sand = new SolidBrush(Sand);
            using var pale = new SolidBrush(Color.FromArgb(0xB9, 0xC6, 0xD8));
            g.DrawString(m.Name, titleFont, sand, 20, 12);
            string scale = $"{ov.WidthKm.ToString("0", Inv)} km across, north up";
            var ss = g.MeasureString(scale, smallFont);
            g.DrawString(scale, smallFont, pale, S - ss.Width - 20, 24);
        }
        SaveJpeg(bmp, file, 85L);
    }

    // ------------------------------------------------------------------------------------------- helpers

    private static string Ddm(double v, char pos, char neg, int degDigits)
    {
        double a = Math.Abs(v);
        int d = (int)a;
        double m = Math.Round((a - d) * 60, 3);
        if (m >= 60) { m = 0; d++; }
        return $"{(v < 0 ? neg : pos)} {d.ToString(new string('0', degDigits), Inv)}°{m.ToString("00.000", Inv)}'";
    }

    private static string Safe(string s) => string.Concat(s.Where(ch => char.IsLetterOrDigit(ch) || ch is ' ' or '-' or '_')).Trim();

    private static void SavePng(Bitmap bmp, string file)
    {
        string tmp = file + ".tmp";
        bmp.Save(tmp, ImageFormat.Png);
        File.Move(tmp, file, true);
    }

    private static void SaveJpeg(Bitmap bmp, string file, long quality)
    {
        string tmp = file + ".tmp";
        var jpeg = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
        using var prms = new EncoderParameters(1);
        prms.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, quality);
        bmp.Save(tmp, jpeg, prms);
        File.Move(tmp, file, true);
    }
}
