# Feature matrix

Source of truth for what Majorsilence.WP does. Each row is checked against the WordPerfect Office 2021 handbook
unless noted. Status: **todo**, **partial**, **done**. A command that is not built is shown disabled in the UI.

| Area | Feature | Phase | Status | Notes |
|---|---|---|---|---|
| Files | Read WP6 `.wpd` | 1 | partial | Lossless: unknown bytes are kept as hidden codes. All 43 readable regression documents open. Tables, lists, headers, footers and notes are not laid out; text inside notes is not shown. Undo text (WordPerfect's "invalid text") is hidden as libwpd does |
| Files | Read WP5 (5.0 and 5.1) | 1 | partial | `Wp5Format`: text, extended characters, attributes, tabs, indents, fonts and sizes from the prefix packets, colour, justification, line spacing, margins, paper size. Tables, boxes, headers/footers and notes are hidden codes. Letters and digits match libwpd's `.raw` output exactly in all but 11 of the regression documents; in those 11 libwpd adds page-footer text ("Seite", "Page"). Read-only: a WP5 file opens as a new document and saves as WP6. Written from libwpd's WP5 sources into this project's code stream, not as a line-by-line port emitting librevenge events |
| Files | Read WP 4.2 | 1 | partial | `Wp42Format` with libwpd's heuristic (no signature; plain and UTF-8 text are not mistaken for it): text, tabs, page breaks, bold/italic/underline/strikeout/shadow/redline, the DOS extended characters. Margins, headers/footers and columns are hidden codes. The one regression document with a `.raw` matches exactly. Read-only, like WP5 |
| Files | Read WP 1 (Mac) | 1 | partial | `Wp1Format` (own framing, big-endian groups, Mac Roman characters, Mac font ids): text, tabs, attributes, font, point size, justification, indents. Margins, tab sets, headers/footers, footnotes and pictures are hidden codes. Text is within 10% of libwpd's on every regression document except `notes.wpd` (footnotes). Read-only |
| Files | Read WP for Mac 2-3.5 ("WP3") | 1 | partial | `Wp3Format`: text, Mac Roman and extended characters, attributes, tabs, indents, line breaks, fonts, sizes, colour, justification, line spacing, margins; undo text dropped as libwpd does. Tables, headers/footers, notes and columns are hidden codes. Text within 30% of libwpd's on every regression document. Read-only |
| Files | Faithful libwpd port: `wpd2raw`, librevenge event output, full `.raw` comparison | 1 | todo | Not done. The readers above read into this project's code stream instead and are checked by letter and digit counts against the `.raw` text, not event for event |
| Files | Save WP6 `.wpd` | 4 | partial | Experimental: byte-exact round trip of real files, never opened in WordPerfect. Fonts and sizes set in the app are not written |
| Files | Export DOCX, ODT; import DOCX, ODT | 6 | partial | Text, character attributes, font, size, colour, justification, line spacing, tabs, page breaks and page setup. Tables, pictures and styles are dropped |
| Files | Plain text open and save | 2 | done | |
| Window | Menu bar, toolbar, property bar, application bar | 3 | partial | Unbuilt menu items are disabled. Toolbar buttons are text, not icons (no artwork copied) |
| Window | Ruler with draggable margins | 3 | partial | Margins only; tab stops are not draggable |
| Window | Guidelines, shadow cursor | 6 | todo | |
| Views | Draft, Page, Two Pages, zoom | 2 | done | |
| Codes | Reveal Codes, docked bottom/left/right, drag out to delete | 3 | done | Alt+F3; double-click raises an event, no code dialogs yet |
| Editing | Undo/redo, clipboard (text), Typeover | 2 | done | RTF/HTML clipboard needs a Forms change |
| Editing | Find and replace text | 4 | done | Finding and replacing codes: todo |
| Format | Attributes, font, size, justification, line spacing, margins, tabs, indent | 2 | done | |
| Format | Page numbering | 5 | done | Insert > Page Number puts `#` in the header or footer, left, centre or right |
| Insert | Bullets and numbering | 5 | partial | Insert > Bullets / Numbering: a bullet or `n.` plus an [->Indent] at the start of each selected paragraph (wrapped lines hang), toggles off, converts between kinds. Numbers are typed text, not live: they do not renumber when paragraphs move. No outline levels or number styles |
| Format | QuickFormat | 5 | partial | Format > QuickFormat Copy/Apply Format: copies font, size, colour, attributes, justification and spacing from the selection and applies them to another. One click, no sticky mode, no menu of styles |
| Format | Newspaper columns | 5 | partial | Format > Columns: 2 to 6 columns with a chosen gap for the whole document; text fills down each column then across then onto the next page. Not saved in any file format; no column breaks, no mid-document changes, no balancing, no parallel columns |
| Format | Named styles | 5 | partial | Format > Styles (Alt+F8): Body, Title, Heading 1/2, Quotation built in; Apply formats the whole paragraph(s) at the selection or caret; Save As makes a style from the selected text; Delete. A style is copied onto the text, not linked, so editing a style does not restyle text; styles are not saved in any file format and are lost when the document closes |
| Insert | Header A and Footer A | 5 | partial | Insert menu dialog (text, alignment, page number). Plain text, every page, drawn centred in the top or bottom margin (WordPerfect instead shrinks the text area), on screen, in print and PDF. Read from WP5 and WP6 files (page-number codes found by inspection) and DOCX/ODT; written to DOCX/ODT. Not written to `.wpd` (the app warns before a save would lose one). Header/Footer B, odd/even pages and formatting inside them are not supported |
| Insert | Footnotes | 5 | partial | Insert > Footnote: superscript number in the text, numbered automatically, note text at the bottom of the page (reserves room, wraps, plain 9pt text), on screen, print and PDF. Not read from WP files (kept as hidden codes), not written to `.wpd`, DOCX or ODT (the app warns before a `.wpd` save). No editing of an existing note, no number style or restart |
| Insert | Endnotes | 5 | todo | |
| Table | Create, Insert Row, Delete Table, Tab navigation | 5 | partial | Table > Create (F12): rows x columns with equal-width cells and ruled borders, on screen, print and PDF. Cell text wraps; a row is as tall as its tallest cell and is not split across pages; Tab/Shift+Tab move between cells and Tab in the last cell adds a row; the structure cannot be deleted by Backspace/Delete. Works inside newspaper columns. Not read from WordPerfect files (their table codes stay hidden), not saved to `.wpd`, DOCX or ODT (the app warns before a `.wpd` save). No column widths, joined cells, borders/fill, header rows, formulas, nesting or insert/delete of single cells or columns |
| Insert | Pictures, text boxes, lines | 6 | todo | WPG needs a libwpg port |
| Output | Print, print preview, PDF | 4 | done | Uses the screen layout |
| Files | Autosave, backup | 4 | done | `.bak` of the original on first save; every two minutes a recovery copy of each modified document is written to the local app-data folder, deleted on save or close, and offered back after a crash |
| Tools | Spell as you go, Spell Check dialog | 6 | done | Uses the Forms en_US word list: red wavy underline, Tools > Spell Check (replace, skip, skip all, add; add and skip-all last for the session), toggle in Tools. English only; no grammar or thesaurus |
| Tools | QuickCorrect | 6 | partial | Built-in typo list, sentence capital, TWo INitial CApitals, curly quotes; toggle in Tools. No editable list dialog, no abbreviation handling ("e.g. foo" gets a capital) |
| Tools | Settings | 6 | partial | Tools > Settings (Alt+F12): recovery-copy interval, spell as you go, QuickCorrect and the default view, kept as JSON in the user's application data folder. WordPerfect's many other options (display, environment, files, summary, conversion) are not built |
| Format | Make It Fit | 6 | partial | Format > Make It Fit: shrinks all four margins (to 0.5" minimum), then single-spaces; restores the margins if it still cannot fit. WordPerfect also shrinks font size; not done |
| Format | Tab Set (even interval) | 5 | partial | Format > Tab Set: one distance between left tab stops for the whole document. Not saved in any file format; no per-paragraph stops, no centre/right/decimal tabs, no dragging on the ruler |

Backlog (not planned): macros, merge, PDF forms/import, eBook, legal tools, redaction, Grammatik, thesaurus,
Classic 5.1 and Word workspace modes, equation editor, WP6 encryption.
