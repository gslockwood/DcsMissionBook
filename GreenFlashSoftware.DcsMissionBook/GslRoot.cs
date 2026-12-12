using System.Text.Json;

namespace GreenFlashSoftware.DcsMissionBook;

/// <summary>
/// 2026-12-12: THE ROOT -- where DynamicTheatre lives, the same rule as CSG_Bootstrap.lua and the launcher:
/// Saved Games\DCS\GreenFlashSoftware\Root.json { "Root": "&lt;folder&gt;" }; none: the installed copy (that folder, if it
/// holds DynamicTheatre\), else the dev folder. Everything else is RELATIVE to it (Data\, Docs\Book\&lt;Map&gt; ...).
/// </summary>
public static class GslRoot
{
    public const string DevRoot = @"D:\DCS Mission Development\DCS-Lua-Development";

    /// <summary>Saved Games\DCS\GreenFlashSoftware (the installed root, and where Root.json is).</summary>
    public static string GreenFlashDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Saved Games", "DCS", "GreenFlashSoftware");

    public static string RootFile => Path.Combine(GreenFlashDir, "Root.json");

    /// <summary>The root folder (no trailing separator).</summary>
    public static string Find()
    {
        try
        {
            if (File.Exists(RootFile))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(RootFile),
                    new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
                if (doc.RootElement.TryGetProperty("Root", out var r) && r.GetString() is { Length: > 0 } root)
                    return root.TrimEnd('\\', '/');
            }
        }
        catch { /* unreadable: the rule below */ }
        return Directory.Exists(Path.Combine(GreenFlashDir, "DynamicTheatre")) ? GreenFlashDir : DevRoot;
    }

    /// <summary>A path under the root: relative -> root\path; absolute -> unchanged; "" -> root\fallback.</summary>
    public static string Resolve(string? path, string fallback)
    {
        if (string.IsNullOrWhiteSpace(path)) path = fallback;
        return Path.IsPathRooted(path) ? path : Path.Combine(Find(), path);
    }

    /// <summary>The other way: a path under the root -> relative (what a settings file stores); else unchanged.</summary>
    public static string Relative(string path)
    {
        string root = Find() + Path.DirectorySeparatorChar;
        return path.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? path[root.Length..] : path;
    }
}
