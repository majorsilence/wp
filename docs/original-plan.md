# Majorsilence.WP: a WordPerfect 2021-style word processor on Majorsilence.Forms

> The plan the project was started from, kept as it was written. It is a record, not the current state: some things
> were done differently (for example, the file formats live in `Majorsilence.WP.Document`, not in a project of their
> own). For where things stand see [`handoff.md`](handoff.md), [`backlog-plan.md`](backlog-plan.md),
> [`ui-redesign.md`](ui-redesign.md) and [`feature-matrix.md`](feature-matrix.md).

## Context

The goal is to exercise Majorsilence.Forms with a demanding real application: a clone of the WordPerfect 2021
word processor. File support starts from a C# port of libwpd. The `wp` repo is empty (no commits). Framework gaps
get fixed in `../Majorsilence.Forms`, not worked around in the app.

Decisions made:
- **Saving:** a `.wpd` writer, plus DOCX and ODT export.
- **Scope:** the core word processor, in phases. The rest goes on a backlog.
- **Forms reference:** project references when the sibling checkout exists, otherwise NuGet.
- **Name:** Majorsilence.WP. No Corel names, icons, artwork or bundled templates.

## What the research found

**WordPerfect 2021** (sources: Corel's 2021 handbook, version matrix, X8 Reveal Codes chart)
- Window, top to bottom: menu bar; WordPerfect toolbar; context-sensitive **property bar** (font, size, B/I/U,
  justification...); ruler (line + tab bar); page; **application bar** (document buttons, count, language,
  Insert/Typeover, `Pg 1 Ln 7.49" Pos 7.39"`).
- Menus: File, Edit, View, Insert, Format, Table, Tools, Window, Help. The handbook gives about 80 exact menu paths.
- **Reveal Codes** (Alt+F3): a second live view of the document that shows codes as boxed tokens, docked bottom, left
  or right. Drag a code out to delete it; double-click to edit it. The chart lists the code names
  (`HRt`, `SRt`, `Bold`, `Just`, `Lft Mar`, `Tab Set`, `Tbl Def`, `Para Style`...).
- Views: Draft, Page, Two Pages. Also guidelines, shadow cursor, RealTime Preview, QuickFormat, QuickCorrect, Make It Fit.
- The full menu tree and most dialogs are not in the handbook. Where it is silent, use the third-party shortcut lists
  and our own judgement, and record that in `docs/feature-matrix.md`.

**libwpd 0.10.3** (dual-licensed MPL 2.0 / LGPL 2.1+)
- Parsers for WP1, WP3 (Mac), WP4.2, WP5 and WP6. File type `0x0a` major `2` goes to the WP6 parser.
- It **only reads**. It also emits resolved formatting events, so it loses the original codes. Neither Reveal Codes nor
  lossless saving can be built on its listener output alone.
- WP6 password-protected files are not supported upstream.
- A separate `libwpd-regression` repo has a `testset` (WP1/3/4/5/6) with expected `.raw` output. I saw only the
  directory listing: whether the documents are present, and their licence, is unconfirmed.

**Majorsilence.Forms 26.12.0**
- Ready to use: menus and strips (partly stubbed), `SplitContainer`, MDI, file/colour/font dialogs, `PrintDocument` with
  `PrintToPdf`, print preview, the `SpellCheck/` engine with an en_US list, `HeadlessRenderer` for UI tests.
- `RichTextBox` does not render rich text, so the editor must be a custom control.

## Architecture

```
wp/
  Majorsilence.WP.slnx, Directory.Build.props, Directory.Packages.props
  COPYING.LESSER (LGPL-2.1), NOTICE, README.md, docs/feature-matrix.md
  src/Majorsilence.Wpd/            libwpd port + WP6 writer. No UI dependency
  src/Majorsilence.WP.Document/    code-stream model, editing, undo, styles. No UI dependency
  src/Majorsilence.WP.Layout/      line/page/table/column layout behind ITextMeasurer
  src/Majorsilence.WP.Formats/     document <-> WPD, ODT, DOCX, TXT
  src/Majorsilence.WP.Controls/    DocumentView, RevealCodesView, RulerControl
  src/Majorsilence.WP/             app: main form, menus, bars, dialogs (Avalonia backend)
  tests/                           one xunit v3 project per library, plus headless UI tests
  tools/fetch-testset              downloads the regression documents; never committed
```

**1. The document is a stream of characters and codes, as in WordPerfect.** It is not a tree of paragraphs and runs.
- An element is a character, a paired code (`Bold` on/off) or an open code (`Lft Mar`, `Font`, `Just`).
- Notes, headers, box text and table cells hold their own sub-streams.
- Reveal Codes is a direct view of this stream. Formatting at any position comes from replaying codes from a cached
  paragraph checkpoint.
- Codes we don't understand become an `UnknownCode` that keeps its raw bytes and prefix packets. Reveal Codes shows it,
  and the writer puts it back unchanged.
- Undo records (position, removed, inserted).

**2. The libwpd port has two outputs.**
- A faithful port: `WPDocument`, the `WPX*` base, and the WP1/3/42/5/6 parsers and listeners, emitting the
  equivalent of `RVNGTextInterface` events. This is what the `.raw` regression files check.
- A new lossless WP6 reader over the same group classes, feeding the code stream. Older formats load through the events.
- librevenge is replaced by small C# interfaces, with a minimal read-only OLE reader for `PerfectOffice_MAIN`.
- Each ported file keeps its upstream copyright header and names the C++ file it came from.

**3. Layout is independent of the screen.** It works in WordPerfect units (1/1200 inch) and produces positioned lines
for screen, print and PDF alike. Editing re-lays out from the changed paragraph until the line breaks settle.

**Licence:** `LGPL-2.1-or-later` for the whole repo, matching libwpd's LGPL option. Majorsilence.Forms stays MIT; no
ported code goes into it.

## Majorsilence.Forms changes

Each is a separate branch with tests, following that repo's `CLAUDE.md`: no commits on your behalf, no attribution
trailers, regenerate baselines, update `COMPATIBILITY_MATRIX.md`.

| Gap found | Change | Needed by |
|---|---|---|
| `DrawString` rounds font size to whole units and snaps position; `MeasureRunWidth` does neither. Caret and text would drift, worst when zoomed | Public shaped text run API in `Graphics.cs`: draw at a fractional baseline, with matching advances, caret stops and font metrics, including font fallback | Phase 2 |
| Clipboard sends only text and images to the system; RTF/HTML stay in-process | Optional backend interface for named formats, modelled on `IImageClipboardBackend`; Avalonia first | Phase 4 |
| No IME composition or caret rectangle for custom controls found on desktop | Text-input hook for custom controls in the Avalonia backend | Phase 4 |
| `ToolStrip` `CanOverflow`, `GripStyle`, `LayoutStyle` are stubs | Real overflow and grips, if the bars prove to need them | Phase 3 |

More gaps will appear. Log each in `docs/forms-gaps.md` with a small reproduction.

## Phases

Each phase ends with a runnable app or a tested library.

**0. Set up.** Solution, licence files, switchable Forms reference (`UseLocalForms`, on when
`../Majorsilence.Forms/src` exists; the fallback pins the newest published package), CI on Linux and Windows, and a window
that opens. Check the regression set's contents and licence.

**1. libwpd port.** Order: base, OLE and header; WP6; WP5; WP42; WP3 and WP1; then encryption for the formats upstream
supports. Includes a `wpd2raw` console tool to compare against the `.raw` files. *Done when* all available regression
documents match, or each difference is explained, and truncated or corrupted input never hangs or crashes.

**2. First editor.** Text-run API in Forms; document model and undo; paragraph and page layout; `DocumentView` with caret,
selection, mouse, scrolling and zoom; font, size, B/I/U, justification, margins, tabs. Opens `.wpd`. *Done when* a
100-page document can be typed in without visible lag.

**3. Reveal Codes and the WordPerfect shell.** `RevealCodesView` in a `SplitContainer` (three dock positions, shared
caret, drag-out delete, double-click edit); full menus; toolbar; property bars that follow context; application bar;
ruler with draggable margins and tabs; default keyboard map (Alt+F3, F7 Indent, Shift+F7 Center, Ctrl+W symbols...).
Unbuilt commands are disabled, not silent.

**4. Saving and daily use.** WP6 `.wpd` writer (header, prefix packets with renumbered IDs, body); find/replace of text
*and codes*; clipboard formats; IME; print, preview, PDF; backup and autosave; multiple documents. Saves go to a
temporary file that then replaces the original.

**5. Structured documents.** Styles and QuickFormat; headers/footers A and B; footnotes and endnotes; page numbering;
newspaper columns; outlines and bullets; tables (borders, joined cells, header rows; formulas on the backlog).

**6. Graphics and writing tools.** Pictures, text boxes, lines and wrapping; watermarks; spell-as-you-go; QuickCorrect;
symbols; Make It Fit; RealTime Preview; shadow cursor; guidelines; ODT and DOCX export, then import; templates;
Settings. WPG images need a separate libwpg port, so they show as placeholders and are kept on save.

**Backlog.** Macros, merge, PDF forms/import, eBook, legal tools (Bates, authorities), redaction, Grammatik, thesaurus,
Classic 5.1 and Word workspace modes, equation editor, WP6 encryption.

## Main risks

- **WPD writing has no upstream reference.** LibreOffice's importer uses libwpd, so it shares our reader's blind spots.
  Only real WordPerfect can prove a file is valid. Until someone opens our output there, the app labels WPD saving
  experimental and keeps a backup of the original.
- **Page breaks won't match WordPerfect exactly.** Fonts, kerning and hyphenation differ. The target is a faithful
  structure, not identical pagination.
- **Layout speed** decides whether the editor feels right, so it gets a benchmark from Phase 2.

## Verification

- **Port:** `dotnet test` compares `wpd2raw` output with the regression `.raw` files, plus a mutated-input test.
  Tests that need the downloaded set report as skipped when it is absent.
- **Writer:** open, save, reopen: the code streams must be equal, including unknown codes. Then
  `soffice --headless --convert-to odt` (installed here) must open the saved file with the same text and formatting.
- **Layout:** golden line and page breaks using a fixed-width fake `ITextMeasurer`, so results don't depend on fonts.
- **UI:** `HeadlessRenderer` types, clicks and captures: bold a word, open Reveal Codes, drag the code out, check the
  text is plain. Also check that caret positions match drawn glyph edges at 100%, 125% and 200% zoom.
- **Forms changes:** that repo's Release build and test suite, and each new test seen to fail without its fix.
- **By hand each phase:** `dotnet run --project src/Majorsilence.WP`, open a real `.wpd`, edit, save, reopen, print to PDF.

## First steps after approval

Phase 0, then Phase 1 up to a WP6 file dumping correctly through `wpd2raw`. The Forms text-run API is independent and can
be built alongside. I won't commit in either repo unless you ask.

## Sources

- [WordPerfect Office 2021 handbook](https://www.wordperfect.com/static/wpo/product_content/wordperfect/2021/wpo2021-user-guide-en.pdf),
  [2021 version matrix](https://www.wordperfect.com/static/wpo/product_content/wordperfect/2021/wpo2021-version-matrix-en.pdf),
  [Reveal Codes chart (X8)](https://www.wordperfect.com/static/wpo/product_content/wordperfect/x8/wordperfect-reveal-codes-list.pdf)
- Shortcuts (third-party): [DefKey](https://defkey.com/wordperfect-office-suite-2021-shortcuts),
  [Tutorial Tactic](https://tutorialtactic.com/blog/corel-wordperfect-shortcuts/)
- [libwpd 0.10.3 source](https://sources.debian.org/src/libwpd/0.10.3-2/src/lib/),
  [libwpd-regression](https://sourceforge.net/p/libwpd/libwpd-regression)
- File format: [WP 4.2 spec](https://www.mendelson.org/wpdos/wp42ff.txt),
  [WordPerfect SDK contents](https://discmaster.textfiles.com/file/18261/WP4LinuxBible.iso/sdk/contents.wpd/contents.pdf)
  (search results say it documents the WP7 file format; not yet read, and the best lead for the writer)
