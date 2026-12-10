namespace GreenFlashSoftware.DcsMissionBook.Imagery;

/// <summary>What a marker on the overview map stands for (its symbol and colour).</summary>
/// <remarks>By SIDE, not friend / foe: the book serves either side (a Red player reads blue airfields as hostile).</remarks>
public enum MarkerKind { Target, Red, Blue, Neutral, Start, End, Feature, Aaa } // 2026-12-09: + map features

public sealed record MapMarker(double Lat, double Lon, string Label, MarkerKind Kind);

/// <summary>A marker placed on the map image: X / Y as fractions (0..1) of its width / height from the top left.</summary>
public sealed record PlacedMarker(MapMarker Marker, double X, double Y);

/// <summary>The overview: a PLAIN map image (no symbols drawn on it) + where each marker falls on it. The page draws
/// the symbols and labels on top, so they can stay small and readable at any zoom.</summary>
public sealed record OverviewMap(string ImagePath, double WidthKm, IReadOnlyList<PlacedMarker> Markers)
{
    /// <summary>2026-12-09: the image's Web Mercator bbox (metres) -- to place lines, areas and rings on it.</summary>
    public double MinX { get; init; }
    public double MaxX { get; init; }
    public double MinY { get; init; }
    public double MaxY { get; init; }

    /// <summary>Where a lat / lon falls on the image: fractions of width / height from the top left (may be outside 0..1).</summary>
    public (double X, double Y) Project(double lat, double lon)
    {
        const double R = 6378137.0;
        double mx = lon * Math.PI / 180 * R, my = Math.Log(Math.Tan(Math.PI / 4 + lat * Math.PI / 360)) * R;
        return ((mx - MinX) / (MaxX - MinX), (MaxY - my) / (MaxY - MinY));
    }

    /// <summary>A ground distance (km) at a latitude as a fraction of the image width (Mercator stretches by 1 / cos).</summary>
    public double KmToFraction(double km, double lat) => km * 1000 / Math.Cos(lat * Math.PI / 180) / (MaxX - MinX);
}

/// <summary>A zoomed-out MAP (not satellite) of a target area, north up, RadiusKm each way.</summary>
public interface IOverviewMapService
{
    Task<OverviewMap> GetOverviewAsync(string name, double centreLat, double centreLon, double radiusKm,
        IReadOnlyList<MapMarker> markers, string cacheDir, CancellationToken ct = default);
}
