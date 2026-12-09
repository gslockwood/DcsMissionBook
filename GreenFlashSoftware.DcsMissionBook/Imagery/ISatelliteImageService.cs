using GreenFlashSoftware.DcsMissionBook.Model;

namespace GreenFlashSoftware.DcsMissionBook.Imagery;

/// <summary>Gives a (cached) satellite JPG for a site: north up, the site's RadiusKm each way, marked.</summary>
public interface ISatelliteImageService
{
    /// <summary>Full path of the marked JPG in <paramref name="cacheDir"/> (fetched once, then reused).</summary>
    Task<string> GetImageAsync(SiteEntry site, string cacheDir, CancellationToken ct = default);
}
