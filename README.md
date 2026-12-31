# Majorsilence.WP

A word processor in the style of WordPerfect 2021 (Reveal Codes, property bar, ruler, application bar), written as a large
exercise of [Majorsilence.Forms](https://github.com/majorsilence/Majorsilence.Forms). `Majorsilence.Wpd` holds the file
reading code that started from libwpd.

## Status

![The editor with a document open](docs/screenshots/showcase.png)
![The same document with Reveal Codes](docs/screenshots/showcase-reveal-codes.png)

Working: open and edit WordPerfect 6 (`.wpd`), `.docx`, `.odt` and text files; save `.wpd` (experimental), `.docx`, `.odt`
and `.txt`; export PDF and EPUB; open the text of a PDF; print and print preview; Reveal Codes (three dock positions, drag a code out to delete it); Page, Two
Pages and Draft views, zoom, guidelines; attributes, fonts, sizes, colours, justification, line spacing, margins and tabs (ruler
and dialogs, including custom tab stops); headers and footers (A and B), page numbers; footnotes and endnotes; newspaper
columns; tables; bullets, numbering and outlines; pictures and horizontal lines; named styles and QuickFormat; spell check
(as you go and in a side panel), thesaurus, grammar check (with a LanguageTool server you run), redaction, macros, pleading paper, tables of contents and authorities, Bates numbering, equations, form fields (fillable in PDF), QuickCorrect, Make It Fit; find and replace of text and of codes; templates; Word-like and classic blue-screen workspaces; shadow cursor;
settings; autosave and recovery; undo and redo; multiple documents.

Partial: WordPerfect 1, 3 (Mac), 4.2, 5 and 6 files open (all 43 readable WP6 and all WP5 documents in libwpd's regression
set open, lay out and render; WP1, WP3, WP4.2 and WP5 files open as new documents, through the libwpd port, since there is no writer for them; encrypted ones ask for their password). Plain
tables (with their column widths, joins across columns and down rows, fills, borders and header rows) and footnotes and endnotes from a WP6 file open as such; newspaper columns, column breaks and tab sets apply where the document puts them; other tables are kept as hidden codes and not shown as such;
headers and footers are shown. WordPerfect Graphics (WPG) pictures in WordPerfect files are drawn, through a C# port of libwpg that prints the same
drawing calls as libwpg for the 34 pictures in the regression documents and 6,000 randomly generated ones. Copy puts plain text, Rich Text Format and HTML on the clipboard and Paste reads HTML or RTF from other programs with their formatting.
See `docs/feature-matrix.md` for each feature and what it leaves out.

Not done: floating text boxes and page-anchored pictures (they sit in the line of text; pictures anchored to a paragraph do float) and the backlog in the matrix (WP6 encryption).

**libwpd port.** `WpdDocument.Parse` in `Majorsilence.Wpd` is a C# port of libwpd: it reads WP1, WP3, WP 4.2, WP5 and WP6
and matches libwpd's `.raw` output for all 128 regression documents (`tools/fetch-testset.sh` downloads them, and
`dotnet run --project tools/wpd2raw -- FILE` prints one). The plan put the port first. A working editor over a separate
lossless WP6 reader was built before it, and the editor still uses that reader, not the port.

**The `.wpd` writer is experimental.** Reading real files and writing them back is byte-exact for all 43 readable
documents, but nothing has opened a written file in WordPerfect. A plain two-line file written by the app does open in
LibreOffice 26.8 (which imports WordPerfect through libwpd), but that is only a sanity check, not proof for formatted files.
DOCX and ODT output (text, bold, header, footer, footnote, endnote, outline numbers, a table) was opened and rendered
correctly by the same LibreOffice (set `WP_EXPORT_DIR` and run the `Writes_sample_files...` test to produce the samples). Fonts, sizes, headers and footers chosen in the app are
written to `.wpd` (LibreOffice reads them back, including in a real file edited this way); footnotes and endnotes are too; tables are too (widths, joins, fills, header rows and borders); newspaper columns too; outline numbers as typed text; pictures are too (LibreOffice reads a PNG, a JPEG and a WPG drawing added in the editor); text boxes are too; horizontal lines are saved as a drawing of a line (this program reads it back as a line); margins, paper size and tab stops are too; named styles are too, as WordPerfect paragraph styles (not yet tried in WordPerfect). Characters WordPerfect has no code for, such as emoji, would become question marks, and the app warns first. The first save over an existing file keeps a `.bak` copy.

## Build

```bash
dotnet build
dotnet test
dotnet run --project src/Majorsilence.WP
```

Majorsilence.Forms is referenced from `../Majorsilence.Forms` when that checkout exists, otherwise from NuGet. Force
either with `-p:UseLocalForms=true|false`. The packages used are 26.13.0; a local checkout without `ITextInputControl`
builds the editor without input-method support. See `docs/forms-gaps.md`.

## Releases

The `release` workflow compiles the app ahead of time (Native AOT) for Windows x64, Linux x64 and macOS (Apple silicon
and Intel), always against the Majorsilence.Forms packages. Pushing a tag such as `v0.1.0` makes a draft release with
the archives and their checksums; "Run workflow" only builds them. The programs are not signed or notarised, so Windows
and macOS warn before running them.

## Using the editor in another program

The libraries are packaged for other .NET programs: the page view, Reveal Codes and ruler (`Majorsilence.WP.Controls`),
and, with no user interface, the document model and file formats (`Majorsilence.WP.Document`, `.Layout`, `.Pdf`,
`Majorsilence.Wpd`). `docs/nuget.md` shows how to use them. `tools/check-packages.sh DIR` packs them into `DIR/feed` and
builds and runs a program against the packages. They are not on nuget.org yet. When they are to be, nuget.org needs a Trusted
Publishing policy for this repository and `publish-nuget.yml`, and the repository variables `NUGET_USER` (set) and
`PUBLISH_NUGET=true`; publishing the draft of a release then sends them.

## Regression documents

```bash
tools/fetch-testset.sh        # about 66 MB into ./testset (git-ignored)
export WPD_TESTSET=$PWD/testset/testset
```

Tests that need them are skipped when the variable is not set.

To check another collection of WordPerfect files, set `WPD_CORPUS` to its folder. Each file is opened and saved, and one
test reports those that change. Keep such collections outside the repository.

## Licence

LGPL 2.1 or later, see `COPYING.LESSER` and `NOTICE`. "WordPerfect" is a trademark of its owner; this project is
not affiliated with Corel.
