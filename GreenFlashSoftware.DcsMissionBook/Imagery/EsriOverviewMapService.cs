using System.Globalization;

namespace GreenFlashSoftware.DcsMissionBook.Imagery;

/// <summary>
/// Esri World Topographic Map (ArcGIS REST "export", Web Mercator EPSG:3857): coastlines, towns, roads and their NAMES
/// -- the right thing at ~100 km, where satellite is mostly desert and sea. The bbox is asked IN 3857, so a marker's
/// place on the image is a straight linear map of its Mercator x / y. 2026-12-08: nothing is drawn on the image any
/// more -- the page overlays the symbols and labels (small, and the same size at any zoom).
/// UNVERIFIED: Esri's terms for this use.
/// </summary>
public sealed class EsriOverviewMapService : IOverviewMapService, IDisposable
{
    public const string Credit = "Map: Esri World Topographic Map (Esri, HERE, Garmin, USGS, and the GIS User Community)";
    private const double R = 6378137.0; // Web Mercator sphere radius, metres
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(60) };
    private readonly int _sizePx;

    // 2400 px: sharp enough for the book's zoom slider (4x)
    public EsriOverviewMapService(int sizePx = 2400) => _sizePx = sizePx;

    private static double MX(double lon) => lon * Math.PI / 180 * R;
    private static double MY(double lat) => Math.Log(Math.Tan(Math.PI / 4 + lat * Math.PI / 360)) * R;

    public async Task<OverviewMap> GetOverviewAsync(string name, double centreLat, double centreLon, double radiusKm,
        IReadOnlyList<MapMarker> markers, string cacheDir, CancellationToken ct = default)
    {
        Directory.CreateDirectory(cacheDir);
        var inv = CultureInfo.InvariantCulture;

        // RadiusKm of GROUND each way -> Mercator metres (stretched by 1 / cos(lat))
        double half = radiusKm * 1000 / Math.Cos(centreLat * Math.PI / 180);
        double cx = MX(centreLon), cy = MY(centreLat);
        double minX = cx - half, maxX = cx + half, minY = cy - half, maxY = cy + half;

        var placed = new List<PlacedMarker>();
        foreach (var m in markers)
        {
            double x = (MX(m.Lon) - minX) / (maxX - minX), y = (maxY - MY(m.Lat)) / (maxY - minY);
            if (x >= 0 && x <= 1 && y >= 0 && y <= 1) placed.Add(new PlacedMarker(m, x, y));
        }

        string file = Path.Combine(cacheDir, string.Format(inv, "map_{0}_{1:F4}_{2:F4}_{3:F0}km_{4}px.jpg",
            Safe(name), centreLat, centreLon, radiusKm, _sizePx));
        if (!File.Exists(file))
        {
            string bbox = string.Format(inv, "{0},{1},{2},{3}", minX, minY, maxX, maxY);
            string url = "https://server.arcgisonline.com/ArcGIS/rest/services/World_Topo_Map/MapServer/export" +
                         $"?bbox={bbox}&bboxSR=3857&imageSR=3857&size={_sizePx},{_sizePx}&format=jpg&f=image";
            byte[] raw = await _http.GetByteArrayAsync(url, ct).ConfigureAwait(false);
            await File.WriteAllBytesAsync(file, raw, ct).ConfigureAwait(false);
        }
        return new OverviewMap(file, 2 * radiusKm, placed) { MinX = minX, MaxX = maxX, MinY = minY, MaxY = maxY };
    }

    private static string Safe(string s) => string.Concat(s.Where(ch => char.IsLetterOrDigit(ch) || ch is ' ' or '-' or '_')).Trim();

    public void Dispose() => _http.Dispose();
}
