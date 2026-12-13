using GreenFlashSoftware.DcsMissionBook.Model;

namespace GreenFlashSoftware.DcsMissionBook.Rendering;

/// <summary>Turns the catalog / intel into a document. HTML now; a PDF renderer later (licence question first).</summary>
public interface IBookRenderer
{
    /// <summary>File extension of what this renderer writes, e.g. ".html".</summary>
    string Extension { get; }
    /// <summary>2026-12-08: bump when a chapter's look changes -- every chapter is rebuilt (it is in each fingerprint).</summary>
    int Version { get; }
    /// <summary>2026-12-09: the shared stylesheet (book.css) and script (book.js) every page links.</summary>
    string Stylesheet { get; }
    string Script { get; }
    /// <summary>2026-12-08: one mission's chapter file. imagePaths: site -> marked satellite JPG; overview: its map (both
    /// paths RELATIVE to the chapter file); nav: links to the contents and the chapters before / after.</summary>
    string RenderChapter(MissionCatalog catalog, MissionEntry m, int number, IReadOnlyDictionary<SiteEntry, string> imagePaths,
        Imagery.OverviewMap? overview, BookNav nav);
    /// <summary>2026-12-08: the master page -- the cover and the table of contents linking every chapter file.</summary>
    string RenderMaster(MissionCatalog catalog, IReadOnlyList<BookChapterRef> chapters, string? coverImage);
    /// <summary>2026-12-08: the WHOLE book as one page for printing to PDF -- cover, contents (links inside the page),
    /// every chapter on a new page. Picture paths relative to the page.</summary>
    string RenderPrint(MissionCatalog catalog, IReadOnlyDictionary<SiteEntry, string> imagePaths,
        IReadOnlyDictionary<MissionEntry, Imagery.OverviewMap> overviews, string? coverImage, bool colour = false);
    /// <summary>The Battlefield: every mission's progress and what covers it (2026-12-08). threats: null = no snapshot yet.</summary>
    string RenderBattlefield(MissionCatalog catalog, IReadOnlyList<Battlefield.MissionStatus> rows, string saved, ThreatSnapshot? threats);

    /// <summary>The Intel Update page for one mission.</summary>
    string RenderIntel(IntelState intel, string? siteImagePath);
}

/// <summary>2026-12-08: a chapter's links (hrefs relative to the chapter file; null = none).</summary>
public sealed record BookNav(string ContentsHref, string? PrevHref, string? PrevName, string? NextHref, string? NextName);

/// <summary>2026-12-08: one line of the contents. Href null = the chapter has not been built yet; Changed = written by this build.</summary>
public sealed record BookChapterRef(MissionEntry Mission, int Number, string? Href, string Built, bool Changed, string Why = ""); // 2026-12-12: Why = what changed (hover)
