namespace GreenFlashSoftware.DcsMissionBook.Imagery;

/// <summary>What a marker on the overview map stands for (its symbol and colour).</summary>
/// <remarks>By SIDE, not friend / foe: the book serves either side (a Red player reads blue airfields as hostile).</remarks>
public enum MarkerKind { Target, Red, Blue, Neutral }

public sealed record MapMarker(double Lat, double Lon, string Label, MarkerKind Kind);

/// <summary>A marker placed on the map image: X / Y as fractions (0..1) of its width / height from the top left.</summary>
public sealed record PlacedMarker(MapMarker Marker, double X, double Y);

/// <summary>The overview: a PLAIN map image (no symbols drawn on it) + where each marker falls on it. The page draws
/// the symbols and labels on top, so they can stay small and readable at any zoom.</summary>
public sealed record OverviewMap(string ImagePath, double WidthKm, IReadOnlyList<PlacedMarker> Markers);

/// <summary>A zoomed-out MAP (not satellite) of a target area, north up, RadiusKm each way.</summary>
public interface IOverviewMapService
{
    Task<OverviewMap> GetOverviewAsync(string name, double centreLat, double centreLon, double radiusKm,
        IReadOnlyList<MapMarker> markers, string cacheDir, CancellationToken ct = default);
}
