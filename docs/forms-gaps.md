# Majorsilence.Forms gaps found while building Majorsilence.WP

Changes made in `../Majorsilence.Forms` (the Forms repo's own rules apply). All the pull requests named on this page are in
the 26.13.0 packages, which the app builds against when there is no checkout beside it (CI and releases). A checkout may
be older, so the workarounds below stay.

| Gap | What was done |
|---|---|
| `DrawString` rounds the font size and snaps position; the editor needs a run at an exact baseline that matches `MeasureRunWidth` | Added `Graphics.DrawRun` and `Graphics.MeasureRunMetrics` (`DrawRunTests.cs`, 5 tests). |
| `DrawRun`, `MeasureRunWidth` and `MeasureRunSpans` had no font fallback, so characters the font lacks (the check boxes in forms) were invisible | They now take those characters from a font that has them (pull request 842, one new test in `DrawRunTests.cs`). Without it the boxes do not show. |
| No way for a custom control to use an input method, and desktop windows gave Avalonia no text-input client | Added `ITextInputControl` and the desktop client (pull request 843, one new test; not tried with a real input method). |
| `SplitContainer.Panel2Collapsed` left Panel1 at the splitter distance | Fixed in `SplitContainer.cs`; two tests fail without the fix. The app does not rely on it: with Reveal Codes hidden the view is a plain Fill control. |

Gaps found and **not** changed:

- The font engine keeps whole pixel sizes (14pt and 14.5pt render alike at 96 DPI). Layout measures at a 200px reference size and scales.
- A font sized in pixels comes out 100/96 larger on a printed page (`Graphics.FontScale`: a page has 100 units to the inch), while lines, pictures and positions are at their true size. The app measures the difference and divides it out (`ExactText.Ratio`). Fixed in pull request #876 (the app measures, so it is right with or without the fix).
- The clipboard carries text and images only. RTF and HTML copy and paste are not available.
- Some `ToolStrip` members (`CanOverflow`, `GripStyle`, `LayoutStyle`) are stubs; the app's bars are plain strips.
- `StatusStripRenderer` draws label text in the theme colour and ignores `ForeColor` of the label and the strip. The app draws its own status line now. The `ForeColor` fault is fixed in pull request #876.
- Applying a theme does not repaint the title bar a window draws for itself: `Form.OnThemeChanged` goes through `Controls`, which does not have it, so it and its buttons keep the old colours until something else repaints them. The app calls `TitleBar.Invalidate(true)`. Fixed in Majorsilence.Forms pull request #855; the app keeps the workaround for checkouts without it.
- **No screen reader reaches the app** with the published 26.13 packages. A bridge for Windows, macOS and Linux is written in Majorsilence.Forms (branch `feature/screen-reader-bridge`, not yet merged or released); the app gets it by moving to a release that has it, with no code of its own. Checked on Linux over the AT-SPI bus: menus, toolbar, document text, status line, focus and pressing a menu item. No screen reader has been listened to, and Windows and macOS are untried. Avalonia has no text-pattern provider, so a reader cannot follow the caret by character or line, and its Linux bridge raises no announcement events.
- `NumericUpDown` cannot be reached with Tab: it is a `ContainerControl` with `TabStop` off that does not have the `Selectable` style. The app uses its own `NumberBox`, which sets both. Fixed in Majorsilence.Forms pull request #876; the app keeps `NumberBox` for checkouts without it.
- `CapturePng` includes the title bar the library draws; tests find the client origin by scanning for the background colour. (`ChromeOffset` is a setting for tests that imitate a system frame, so 0 is not a fault.)
