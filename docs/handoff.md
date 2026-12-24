# Handoff for a new session

## Start here

Paste this into the new session:

> Read `docs/handoff.md` and `docs/backlog-plan.md`. Items 1 to 9 are built and item 10 waits for sample files. Suggest what to
> do next from "Still open inside the core scope". Build in Release and run all tests before committing. Commit and push `wp`;
> ask me before pushing or opening anything in Majorsilence.Forms.

## What this is

Majorsilence.WP, a WordPerfect 2021-style word processor on Majorsilence.Forms, written to exercise that framework.
LGPL-2.1-or-later. No Corel names, icons, artwork or templates. `README.md` says what works; `feature-matrix.md` says
what each feature leaves out; `forms-gaps.md` lists framework changes.

The core scope is built. What is left is in `backlog-plan.md`. The plan the project started from is in `original-plan.md`.

## Code map

| Project (`src/`) | Contents |
|---|---|
| `Majorsilence.Wpd` | C# port of libwpd and libwpg (`Wpg/`). No UI. |
| `Majorsilence.WP.Document` | The document: a flat list of characters and codes (`Element`), undo, styles, `Formats/` (WP6 read and write, legacy import, DOCX, ODT, clipboard). |
| `Majorsilence.WP.Pdf` | Rebuilds a document from the text of a PDF file (`PdfImport`), with PdfPig; adds form fields to a PDF (`PdfForm`). |
| `Majorsilence.WP.Layout` | Lines and pages (`DocumentLayout`), independent of the screen. |
| `Majorsilence.WP.Controls` | `DocumentView`, `RevealCodesView`, `RulerControl`, `DocumentPrinter`. |
| `Majorsilence.WP` | The app: `MainForm*.cs`, one file per dialog, `Panel/` for the side panel, and `Macros/`. |

Things that are easy to break:

- WP6 files round-trip byte for byte. Codes keep their original bytes (`Element.Original`), and `WpDocument.Preserved`
  holds everything before the document body.
- The editor reads WP6 with `Formats/Wp6Format.cs`, not with the libwpd port, and stays that way (decided 24 December 2026, see `backlog-plan.md`). The port reads the older formats.
- Layout carries state from paragraph to paragraph and resynchronises after an edit; new state must be part of that
  comparison.

## Build and test

```bash
tools/fetch-testset.sh                 # once; about 66 MB into ./testset
export WPD_TESTSET=$PWD/testset/testset
dotnet build -c Release                # must be 0 warnings
dotnet test -c Release --no-build --blame-hang-timeout 90s
```

Without `WPD_TESTSET` the tests on real documents are skipped. The test set contains `.writerperfect` XML files that are
not documents; do not open them in the editor (it hangs or is killed).

To check output against another program, extract a LibreOffice tarball into a scratch folder and run
`soffice --headless --convert-to pdf` with its own `-env:UserInstallation` profile. It reads `.wpd` through libwpd, so it
is a sanity check, not proof that WordPerfect accepts a file.

## Majorsilence.Forms

Sibling checkout `../Majorsilence.Forms`, used automatically when present. Its `CLAUDE.md` applies there: branch off
`main`, pull requests target `main` and must be up to date, **no attribution trailers**, do not commit or push unless
the user asks.

Three changes the editor uses, each an independent pull request against Forms `main`, opened 2026-12-22:

| Pull request | Branch | Gives |
|---|---|---|
| 841 | `image-from-stream-metafile` | EMF and WMF pictures load from data |
| 842 | `run-font-fallback` | characters the font lacks (check boxes) are drawn |
| 843 | `custom-control-text-input` | input methods (`ITextInputControl`) |

Check their state with `gh pr list` in that repo. Until all three are merged, the local branch `wp-integration` holds
the three together; check it out to run the editor with everything, and go back to `main` once they are merged. The
editor builds without them.

`-p:UseLocalForms=false` (NuGet) does not build until a Forms release includes `DrawRun` (merged in PR #827, after
26.12.0).

## Conventions

- Commit messages in `wp` end with the `Co-Authored-By` line the session is given. Pushing `wp` `main` is fine.
- Report what was not verified. Never tried: real WordPerfect, Microsoft Word, a real input method, the clipboard with
  another application.
