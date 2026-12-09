# DCS Mission Book (GreenFlashSoftware)

Generates the DynamicTheatre **Mission Book** (static: how to get each mission, intelligence briefing, satellite
imagery of every possible site) and the live **Intel Update** (today's site, targets left, threat status) as HTML.
PDF later (licence question first).

* `GreenFlashSoftware.DcsMissionBook` -- class library (net8.0-windows): Model (MissionCatalog, IntelState),
  Imagery (Esri World Imagery, cached + marked), Rendering (IBookRenderer, HtmlBookRenderer), BookBuilder.
* `DcsMissionBook` -- standalone WinForms viewer (WebView2).

Inputs (written by the DynamicTheatre Lua -- the catalog export is still to be built):
`Data\MissionCatalog.json` (static), `Data\Intel.json` (live). Until then: `Samples\MissionCatalog.sample.json`.

Build: Debug / Release -> `bin\` as usual. A **Release** build also publishes two single-file exes:
`publish\self-contained\` (.NET included) and `publish\framework-dependent\` (needs the .NET 8 Desktop Runtime).

Imagery: Esri, Maxar, Earthstar Geographics, and the GIS User Community (terms for this use not yet checked).
