# Plan: the work outside the core scope

The original plan left these on a backlog. This file says how to build each one, in the order recommended. Nothing here
is started. Effort is a relative size (S, M, L, XL), not a time estimate.

| # | Item | Size | Depends on | Main risk |
|---|---|---|---|---|
| 1 | Thesaurus | S | | data licence |
| 2 | Redaction | M | | text surviving somewhere in the saved file |
| 3 | eBook (EPUB) export | M | | |
| 4 | Grammar check | M | 1's side-panel work, if shared | external program |
| 5 | Workspace modes (Classic, Word) | M | | |
| 6 | Legal tools | L | | page numbers must be right |
| 7 | Equation editor | L | | layout and font support |
| 8 | PDF import and fillable forms | XL | | import fidelity |
| 9 | Macros | XL | a command layer | scope |
| 10 | WP6 encryption | blocked | real samples | no specification found |

The order puts small, self-contained, verifiable work first. Change it freely; only the listed dependencies matter.

Rules for all of them: no Corel names, icons, data or templates (so "Grammar Check", not "Grammatik", and our own macro
name); LGPL-2.1-or-later, and every added library or data file goes in `NOTICE` with a licence compatible with it; each
item adds or updates a row in `feature-matrix.md` and says what it leaves out; framework gaps are fixed in
Majorsilence.Forms and logged in `forms-gaps.md`.

## 1. Thesaurus

- Data: the en_US MyThes thesaurus that LibreOffice ships is derived from WordNet 2.0 and comes with
  `WordNet_license.txt`. Read that text before adding it; ship it beside the data.
- New `Thesaurus` class in `Majorsilence.WP.Document` (read the `.dat` file, look up a word, try simple base forms);
  `ThesaurusDialog` in the app (meanings, synonyms, Look Up, Replace); Tools menu item and Alt+F1.
- Done when a selected word can be replaced by a synonym with its formatting kept, with tests on a tiny fixture file.

## 2. Redaction

- Mark text for redaction (a new paired code, shown as a highlight), list the marks, then "Save redacted copy", which
  writes a **new file** and leaves the original alone.
- The danger is leftover text. A `.wpd` save reuses `WpDocument.Preserved`, the original header and prefix packets, which
  can hold note, header and box text, the document summary and pictures. Unknown codes keep their raw bytes, and
  WordPerfect's undo ("invalid") text is kept as hidden codes. A redacted copy must be built from visible content only:
  no `Preserved`, no unknown or raw codes, no undo text, no document properties.
- Also cover headers, footers, footnotes, endnotes, text boxes, table cells, PDF output (draw a black box and never emit
  the glyphs), DOCX and ODT.
- Done when a test redacts a word present in body, header, note, cell and undo text of a real file, saves to every
  format, and finds it in none of the bytes (check UTF-8, UTF-16 and WordPerfect character codes, inside zip entries and
  compressed PDF streams too). Pictures are not searched; say so in the dialog.

## 3. eBook (EPUB) export

- `EpubFormat` next to `OfficeFormats.cs`, fed by `ExportModel.cs`: a zip with `mimetype` stored first, package file,
  navigation from Heading styles, one XHTML file per chapter, a stylesheet from the named styles, footnotes as linked
  endnotes, pictures as PNG.
- File > Publish to eBook: title, author, language, optional cover.
- Done when the output passes `epubcheck` (a Java tool; install it to verify) and opens in a reader.

## 4. Grammar check

- Recommended: talk to a LanguageTool server the user runs, over its HTTP API, off by default. It is a Java program
  under LGPL (confirm the version before documenting it), so nothing is bundled.
- **Privacy:** only a local address by default. Any other address sends the document's text off the machine, so the
  setting must say so.
- `GrammarClient` (map offsets back to element positions, skipping codes), a dialog like `SpellCheckDialog`, settings.
- Done when tests against a fake local server pass and a manual run against the real server has been made.

## 5. Workspace modes

- A `Workspace` setting: WordPerfect (current), Word-like, Classic. A mode is a keyboard map, a menu and bar layout and
  colours, not a second editor.
- First move the shortcuts in `MainForm.Menus.cs` and `DocumentView.HandleKey` into a table of command names and keys.
  Macros (item 9) need the same command names, so do this well.
- Classic: white on blue, no bars, a status line, the DOS 5.1 function-key layout (check it against a published
  keyboard template). Word-like: Ctrl+F find, Ctrl+H replace, F7 spelling, and similar.

## 6. Legal tools

In this order, each usable alone:

1. **Pleading paper:** line numbers in the left margin with vertical rules (a page setup option in layout and printing).
2. **Table of contents:** from Heading styles or marked text, with page numbers from `DocumentLayout`; regenerable.
3. **Bates numbering:** prefix, start and digits stamped on each page of print and PDF, without changing the document.
4. **Table of authorities:** mark citations (long and short form, category), then generate, grouped by category.

WordPerfect has its own codes for marked text and generated tables. Writing those is optional and needs samples;
without them, generate ordinary text and say so in the matrix.

## 7. Equation editor

- A text notation (a small LaTeX-like subset: fractions, roots, sub and superscripts, sums, integrals, matrices,
  Greek), parsed to a box tree, laid out and drawn with `DrawRun`, with a live preview dialog. Not a click-to-build
  editor.
- Store it as an object with its source. DOCX export as OMML, ODT as MathML; `.wpd` as a picture (WordPerfect's own
  equation boxes need samples). Check first that the fonts have the symbols; font fallback for `DrawRun` is needed.

## 8. PDF import and fillable forms

- **Import:** extract text, fonts and positions with a .NET library (PdfPig, Apache-2.0: confirm), then rebuild lines and
  paragraphs. Expect readable text, not the original layout; tables, columns and scanned pages will be poor or empty. Say
  so when importing.
- **Forms:** field objects (text, check box, list) placed in the document, written as AcroForm fields. SkiaSharp's PDF
  output does not create fields, so post-process its file with a second library (PDFsharp, MIT: confirm it can do this)
  before committing to the design.
- Start each half with a spike.

## 9. Macros

- WordPerfect's compiled `.wcm` files: no description of the format was found. Running existing macros is out unless a
  source and samples turn up.
- Recommended: record and play our own macros as plain text over the command names from item 5, then add variables,
  loops and conditions. Borrow the familiar shape of PerfectScript statements (`Type("x")`, `AttributeAppearanceOn`)
  without claiming compatibility.
- A macro must not be able to run programs or touch files outside what the menus can do, and documents must not carry
  macros that run on opening.

## 10. WP6 encryption

- libwpd does not decrypt WP6, and no specification turned up in a search. `WpdEncryption` covers older versions only.
- Blocked until someone with WordPerfect supplies pairs of the same document saved with and without a password. Even
  then it may not succeed. Writing encrypted files should not be attempted without a way to open them in WordPerfect.

## Still open inside the core scope

Smaller than most of the above, and worth doing first if file fidelity matters more than features: page-anchored
pictures and floating text boxes; vertical picture offsets and clicking floating pictures; parallel columns (needs a
sample); named styles in `.wpd`; reading column and tab-set changes back from DOCX and ODT; moving the editor from its
own WP6 reader to the libwpd port, or deciding not to. Nothing written as `.wpd` has been opened in real WordPerfect.
