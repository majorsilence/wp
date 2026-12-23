# Plan: the work outside the core scope

The original plan left these on a backlog. This file says how to build each one, in the order recommended. Items 1
to 7 are built; nothing else is started. Effort is a relative size (S, M, L, XL), not a time estimate.

| # | Item | Size | Depends on | Main risk |
|---|---|---|---|---|
| 1 | Thesaurus | done | | |
| 2 | Redaction | done | | |
| 3 | eBook (EPUB) export | done | | |
| 4 | Grammar check | done | | external program |
| 5 | Workspace modes (Classic, Word) | done | | |
| 6 | Legal tools | done | | |
| 7 | Equation editor | done | | |
| 8 | PDF import (done) and fillable forms | XL | | import fidelity |
| 9 | Macros | XL | a command layer | scope |
| 10 | WP6 encryption | blocked | real samples | no specification found |

The order puts small, self-contained, verifiable work first. Change it freely; only the listed dependencies matter.

Rules for all of them: no Corel names, icons, data or templates (so "Grammar Check", not "Grammatik", and our own macro
name); LGPL-2.1-or-later, and every added library or data file goes in `NOTICE` with a licence compatible with it; each
item adds or updates a row in `feature-matrix.md` and says what it leaves out; framework gaps are fixed in
Majorsilence.Forms and logged in `forms-gaps.md`.

## 1. Thesaurus (done)

Built: see the Thesaurus row in `feature-matrix.md`, and `NOTICE` for the data. The licence text shipped with the data is
WordNet 2.1's.

## 2. Redaction (done)

Built: see the Redaction row in `feature-matrix.md`. A new kind of code must be added to `Redaction.Apply` before it appears
in redacted copies; until then it is left out. `RedactedFileTests` looks for leftovers in the bytes of every format, so a new
export format (such as item 3) should be added to it.

## 3. eBook (EPUB) export (done)

Built: see the eBook row in `feature-matrix.md`. After changing `EpubFormat`, make books with `WP_EPUB_DIR` set and run
`tools/check-epub.sh` on them (it needs epubcheck and Java; about a minute).

## 4. Grammar check (done)

Built: see the grammar row in `feature-matrix.md`. The tests use a fake server. To try a real one, unpack LanguageTool
(https://languagetool.org/download/, needs Java), start it, and set `WP_LANGUAGETOOL` when running the tests:

    java -cp languagetool-server.jar org.languagetool.server.HTTPServer --port 8081
    WP_LANGUAGETOOL=http://localhost:8081 dotnet test tests/Majorsilence.WP.Tests -c Release --filter "FullyQualifiedName~Grammar"

## 5. Workspace modes (done)

Built: see the workspaces row in `feature-matrix.md`. Every menu item is now a named command (`Item("File.New", ...)` in
`MainForm.Menus.cs`; the rest in `AddKeyCommands`), `MainForm.RunCommand` runs one by name, and `KeyMap.cs` holds the keys of
each workspace. Macros (item 9) can use the same names.

## 6. Legal tools (done)

Built: see the pleading paper, table of contents, table of authorities and Bates rows in `feature-matrix.md`. Marks and the
two ends of a generated table are one new code, `CodeKind.Mark` (`Marks.cs`); the tables themselves are ordinary text written
by `GeneratedTables`. WordPerfect's own codes for them are neither read nor written: that needs samples.

## 7. Equation editor (done)

Built: see the equations row in `feature-matrix.md`. `Equation.cs` reads and writes the notation, `EquationXml` converts to and
from Office Math and MathML, `EquationLayout` places the parts and `EquationPainter` draws them. `DrawRun` already takes
characters a font lacks from another font, so Majorsilence.Forms needed no change. WordPerfect's own equation boxes are
neither read nor written: that needs samples.

## 8. PDF import and fillable forms

- **Import (done):** `src/Majorsilence.WP.Pdf` reads letters with PdfPig 0.1.16 (Apache-2.0, confirmed) and rebuilds lines,
  columns, tables and paragraphs from the distances between them. File > Open says what to expect. See the matrix row for
  what it leaves out.
- **Forms (not built):** field objects (text, check box, list) placed in the document, written as AcroForm fields. SkiaSharp's
  PDF output does not create fields. PDFsharp must not be used to add them: version 6.5.1 is AGPL-3.0-only (6.2.4 was still
  MIT). It is not needed either: Skia writes plain PDF 1.4 with a classic cross-reference table and uncompressed objects, so an
  incremental update of our own can add the fields (a new catalog with `/AcroForm`, the pages again with `/Annots`, the field
  objects with their appearances, and a new cross-reference section with `/Prev`). PdfPig can read the fields back in tests.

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
