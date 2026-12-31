# Plan: the work outside the core scope

The original plan left these on a backlog. This file says how to build each one, in the order recommended. Items 1
to 9 are built; item 10 is blocked. Effort is a relative size (S, M, L, XL), not a time estimate.

| # | Item | Size | Depends on | Main risk |
|---|---|---|---|---|
| 1 | Thesaurus | done | | |
| 2 | Redaction | done | | |
| 3 | eBook (EPUB) export | done | | |
| 4 | Grammar check | done | | external program |
| 5 | Workspace modes (Classic, Word) | done | | |
| 6 | Legal tools | done | | |
| 7 | Equation editor | done | | |
| 8 | PDF import and fillable forms (done) | XL | | import fidelity |
| 9 | Macros (done) | XL | a command layer | scope |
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

## 8. PDF import and fillable forms (done)

- **Import (done):** `src/Majorsilence.WP.Pdf` reads letters with PdfPig 0.1.16 (Apache-2.0, confirmed) and rebuilds lines,
  columns, tables and paragraphs from the distances between them. File > Open says what to expect. See the matrix row for
  what it leaves out.
- **Forms (done):** Insert > Form Field. `PdfForm` in `src/Majorsilence.WP.Pdf` adds the fields after the end of the PDF that
  SkiaSharp writes (an incremental update), so it needs no second library. It relies on that file being plain PDF 1.4 with a
  classic cross-reference table, and refuses anything else. PDFsharp must not be used: version 6.5.1 is AGPL-3.0-only (6.2.4
  was still MIT).

## 9. Macros (done)

- Tools > Macro. `Macros/` in the app: `MacroProgram` (the language), `MacroPlayer` (what a macro can do), `MacroRecorder`,
  `MacroStore`. `docs/macros.md` describes the language.
- Macros are our own plain text, with statements shaped like PerfectScript's but not compatible with it. WordPerfect's compiled
  `.wcm` files cannot be run: no description of the format was found.
- A macro can only call the functions in `MacroPlayer` and the commands of the menus. Keep it so: nothing there may read or
  write a file or start a program without a dialog, and documents must not hold macros.

## 10. WP6 encryption

- libwpd does not decrypt WP6, and no specification turned up in a search. `WpdEncryption` covers older versions only.
- Blocked until someone with WordPerfect supplies pairs of the same document saved with and without a password. Even
  then it may not succeed. Writing encrypted files should not be attempted without a way to open them in WordPerfect.

## Next: editing gaps, then fidelity

Planned on 27 December 2026. Publishing the NuGet packages is left out until asked for. Built in this order; each step
is committed on its own with tests and its row in `feature-matrix.md`. A to G are done. H waits for a choice: WordPerfect's
own style packets (reverse-engineered, and nothing here can check what is written) or a private list in the file.

| # | Step | Size | What it gives |
|---|---|---|---|
| A | Table editing | M | Delete Row, Insert Column, Delete Column, Join Cell Down |
| B | Edit notes | S | An existing footnote or endnote can be opened and changed |
| C | Picture size | S | Found already built (the panel's width field); only the matrix was out of date |
| D | Live lists | M | Bullets and numbers renumber as paragraphs move, like the outline |
| E | Tab kinds | L | Centre, right and decimal tab stops, set on the ruler too |
| F | Ruler indents | M | Done: left and first-line markers that snap to tab stops |
| G | WP6 fidelity | M | Done: initial font, all character sets, notes and headers in files with no index position, marked line wraps, redefined footers. Tables inside notes stay lines of words |
| H | Styles in `.wpd` | L | Done: WordPerfect paragraph style packets, worked out from sample files. A written file still needs trying in WordPerfect |

Waiting for something from outside, so not planned: WP6 encryption (samples),
WordPerfect 6 equation and table-of-contents codes (samples; those of WordPerfect 5 are read), anything about real WordPerfect or Word (the
programs), signed releases (certificates), and screen readers (work in Majorsilence.Forms: see item 5 below).

## New user interface

Designed in `ui-redesign.md`, with a plan of ten steps. All ten steps (colours, command bar, Search commands,
tabs and status line, the panel with Find and Review, properties in the panel with a command bar that follows the
selection, styles, symbols and page settings in the panel, start page with recent files and recovery, one layout
for the remaining dialogs, and the checks) are done. Screen readers need a newer Majorsilence.Forms: see `forms-gaps.md`.

## Still open inside the core scope

Smaller than most of the above, and worth doing first if file fidelity matters more than features: parallel
columns, which are read but cannot be made; tables and formatting inside notes (a note is plain text). Where
the reader and the libwpd port still differ on the test documents: outline numbers (the editor keeps them as typed
text), and one file's right margin. Nothing written as `.wpd` has been opened in real WordPerfect.

Every `.wpd` the tests write is also read with the libwpd port and compared with the document (`CrossCheck` in
`tests/Majorsilence.WP.Document.Tests`): text, fonts, attributes, justification, notes, boxes, tables and page setup.
A new test that writes one should call `CrossCheck.Write`. It shows that libwpd, and so LibreOffice, reads the files
as meant, not that WordPerfect does.

Decided on 24 December 2026: the editor keeps its own WP6 reader (`Formats/Wp6Format.cs`) and does not move to the
libwpd port. Its reader keeps every code of the file, also those it does not understand, so saving loses nothing; the
port only reports what libwpd understands. The port goes on reading the older formats, and decodes the boxes and
pictures of WP6 files for the editor's reader.

## After the corpus run (31 December 2026)

Worked in this order, against the 335 files of the corpus in `CorpusTests` (LibreOffice is the comparison).

| # | Step | State |
|---|---|---|
| 1 | What we read from the older (WP 4.2 to 5.1) files matches LibreOffice | done: same words in all 286, apart from note numbers. Found a fault in the newer ones: hyphenated line breaks showed as spaces |
| 2 | Page counts and pictures match LibreOffice | done: substitute fonts, pictures across the foot of a page, tighter table rows. 217 of 335 same page count, 95 within 10%; no missing pictures |
| 3 | Look for samples of parallel columns and WordPerfect's equation and table-of-contents codes; build what has one | done: WordPerfect 5 equations (178) and contents marks (1458), and parallel columns (one file) are read. No table-of-authorities codes, no WordPerfect 6 equations or contents marks found |
| 4a | Words in a text box in a header or footer show | done for WordPerfect 6 files (4 in the corpus, with live page numbers) |
| 4b | Headers, footers and margins that change partway through | done: shown, printed and kept in `.wpd`; DOCX and ODT still get one of each; no command to make them |
| 4c | Tables and formatting inside notes | done for reading: attributes, colour, alignment and tables show and print (45 corpus files have formatted notes; none has a table in one). Editing a note, saving it from another format and DOCX/ODT keep only the words |
| 4d | Pictures in headers, footers and notes of older files | done, one picture per header or footer; tested with documents made here, since the only such picture among the files at hand is a Mac PICT, which cannot be drawn. No command to add one; DOCX and ODT do not get them |
| 4e | Outline numbering saved as WordPerfect's own, not typed text | done: LibreOffice 26.8 shows the five levels as an outline; not tried in WordPerfect, and no paragraph styles go with the levels. Outlines made in WordPerfect are still read as the text they show |
| 5 | Screen reader support (needs work in Majorsilence.Forms) | merged there (#900); the app gets it with the next Majorsilence.Forms release. Limits in `forms-gaps.md` |
