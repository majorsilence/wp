# A new user interface

A design, being built step by step: see "Built so far" at the end. The pictures are mockups. The page, the menu bar, the title bar and the scroll bars in them are the app's real controls, and the rest is drawn for the picture.

## The design in short

- One window with **one bar of icons that follows what you are working on**: text, a table, a picture or a text box.
- **Tabs** for open documents, and **one panel** at the right that takes the place of most dialogs.
- **Search commands** finds any command by typing part of its name.
- The **menu bar stays**, with every command in it. So does everything that macros and trained hands depend on: command names, key maps, Reveal Codes and the Classic blue screen.
- Light and dark colours that follow the system.

![Main window, light](ui-redesign/main-light.png)
![Main window, dark](ui-redesign/main-dark.png)

A ribbon was the main alternative, and `Majorsilence.Forms` has one. It is not recommended: it takes about twice the height, replaces the menus that long-time users know, and the framework's ribbon has no tabs that appear for a selected object, which is the part this app needs most.

## What is clunky now

Seen in screenshots of the current app at 1100 × 780.

1. **The bars are words.** "New Open Save Cut Copy Paste…" and "Left Center Right Full" run together as plain text. Nothing can be found by shape.
2. **The bars never change.** With a table or a text box selected they still show only text settings. The object's own commands are in a menu or behind a double-click.
3. **Open documents are not clickable.** They are listed as plain text in the status line, `[Document1]   Doc2`.
4. **28 kinds of dialog, fixed in size, most covering the page.** Changing one margin takes open, type, OK, look, and open again. Spelling hides the text it is asking about.
5. **Typed formats instead of controls.** Table widths are typed as a list, fill colours as six hex digits, and extra tab stops as "1, 2.5, 4".
6. **Dialogs are laid out by hand in pixels.** Spacing and button sizes differ from one to the next. In the pictures, the Close button of Find Code and the buttons of the header dialog run off the bottom edge. (Headless pictures; it may look different on a real screen.)
7. **Messages where a disabled button would do**, such as "Put the caret in a table first".
8. **No dark mode, and colours that do not match.** In the Classic workspace the page is blue, but Reveal Codes below it is bright white.
9. **No starting point.** The app opens on an empty page. There is no list of recent files, and recovery is a message box.
10. **Seven menu items that do nothing** (Document Properties, Paste Special, Toolbars, Show Symbols, Cascade and two Tile items).

## The window

From top to bottom, at 1280 × 820:

| Part | Height | What it holds |
| --- | --- | --- |
| Title bar | 35 | Document name, in the window colour and not in blue |
| Menu bar | 28 | The nine menus; **Search commands** at the right |
| Command bar | 42 | Save, Undo and Redo always; then the commands for what is selected; Reveal Codes at the right |
| Tabs | 32 | One per document. Hidden when only one is open |
| Ruler | 24 | As now, in the new colours |
| Page | rest | With the panel (292 wide) and its strip of five icons (46 wide) at the right |
| Status bar | 28 | Position, mode, words, saved or not; view and zoom at the right |

In a narrow window the command bar moves items from its right end into a "more" menu, and the panel lies over the page instead of narrowing it (below about 1000 pixels).

### The command bar

| Working on | Commands shown after Save, Undo, Redo |
| --- | --- |
| Text | Style, font, size, bold, italic, underline, More (the other text attributes and QuickFormat), justification, bullets, numbering, line spacing, Insert |
| Table | Insert row, Join, Split, Borders, Fill, Formula, justification, bold, Delete |
| Text box | Left, centre, right; on its own line or beside the text; Edit text; Delete |
| Picture | Left, centre, right; on its own line or beside the text; Delete |
| Equation, form field | Edit, Delete |

Setting the place of a picture is new: the app keeps it when it reads a file but has no command to change it yet. It needs command names of its own, for macros.

The kind of object is named in the accent colour at the start, so it is clear why the bar changed. In a table, the font controls are one press away in the panel. The bar never changes while you type in ordinary text.

![Text box selected](ui-redesign/object-selected.png)
![In a table, dark](ui-redesign/table-dark.png)

### The panel

One panel, with five pages. It opens from the icon strip or by a command, and stays open until closed. Changes show on the page at once and Undo takes them back, so these pages have no OK button.

| Page | Holds | Replaces these dialogs |
| --- | --- | --- |
| Properties | What is selected: text and paragraph, table, picture or text box. With nothing selected it also has Page, Columns and Tabs | Font, Page Setup, Columns, Tab Set, Table Format, Text Box |
| Styles | The styles, shown in their own look; Apply, Save as, Delete | Styles |
| Find | Find and replace in the text, and find codes | Find and Replace, Find Code |
| Review | Spelling, Grammar, Thesaurus, Redaction | Spell Check, Grammar, Thesaurus, Redaction |
| Symbols | The symbol sets; a click inserts | Symbols |

![Spelling in the panel](ui-redesign/side-panel.png)

**These stay dialogs**, because they ask one question and then act: files, printing, templates, publish to eBook, new table, header and footer text, notes, equation, form field, formula, page number, Make It Fit, sort, citation, Bates numbers, merge, macros, settings, keys. They get one shared layout: labels above fields, 16 px edges, buttons at the lower right, and a size that fits the contents.

### Reveal Codes

![Reveal Codes](ui-redesign/reveal-codes.png)

It works as now: same codes, same names, same keys, drag out to delete, and a place at the bottom, left or right. What changes:

- it has a title line with a short hint, Find code, and a close button
- it takes its colours from the theme, including dark and the Classic blue screen
- codes that work in pairs are in the accent colour; single codes are grey
- double-clicking a code that has a page in the panel opens that page. Today most codes answer "cannot be edited yet"

### Search commands

![Search commands](ui-redesign/command-search.png)

`Ctrl+Shift+P` is free in all three key maps. It lists every command by its menu text, with its menu and its key in the current workspace. The macro name is matched too, so `Font.Bold` finds Bold. The last line searches the document instead. It works in Classic, where no bars are shown.

### Start page

![Start page](ui-redesign/start.png)

Shown when the app starts without a file and when the last document is closed. It offers recovery first, then new documents, recent files, and the choice of keys. Typing starts a blank document at once, so nobody has to go through it. A setting turns it off.

### Classic workspace

Classic keeps the empty blue screen, its keys and `Alt+=` for the menus. It gets no command bar, tabs, icon strip or start page. Reveal Codes becomes blue as well. A command that opens the panel still opens it, in blue, and Esc closes it.

## Look

**Type.** The interface font is the system's own, falling back to Noto Sans: 13 px for controls, 12 px for labels and the status bar, 15 px bold for the panel title, 19 px bold on the start page. Reveal Codes stays in a fixed-width font.

**Spacing.** Steps of 4 px. Controls are 30 high, bar buttons 32 × 30, panel edges 16, rounded corners 5.

**Colours.** One accent, a dark teal. Everything else is grey, so the page is the brightest thing in the window.

| Use | Light | Dark |
| --- | --- | --- |
| Window, tab strip | `#EEF1F1` | `#171B1D` |
| Bars, panel | `#F9FAFA` | `#202528` |
| Desk around the page | `#DFE4E5` | `#121516` |
| Page | `#FFFFFF` | `#262C2F` |
| Text | `#1D2427` | `#E4E9EA` |
| Secondary text | `#56646A` | `#9DABB0` |
| Dividing lines | `#D0D7D9` | `#394246` |
| Field and button edges | `#7F8B90` | `#76848A` |
| Accent | `#0B6674` | `#62C6D3` |
| Selected button | `#CFE6E9` | `#1F4950` |

Text on its background has a contrast of at least 5 to 1 in both themes, and edges of fields at least 3 to 1 (calculated).

**The dark page** changes only what is on the screen. Print, PDF and saved files stay as they are. It is off until View > Theme > Dark Page turns it on.

**Icons.** About 45 line icons, drawn in wp as paths on a 20 × 20 grid. They stay sharp at any screen scale, take the theme's colour, and are the project's own artwork. The ones in the mockups are already drawn this way.

## Keyboard and accessibility

- All keys in the three key maps stay. New: `Ctrl+Shift+P` for Search commands. `F6` moves between the page, command bar, panel and Reveal Codes in the Standard and Word-like workspaces; in Classic, `F6` stays Bold.
- Esc returns to the page from anywhere. Closing the panel does the same.
- `Ctrl+Tab` goes to the next document, as well as `Window.Next`'s existing keys. It must not take the Tab key inside a table.
- In the command bar, Left and Right move and Enter or Space presses. Every icon has a tooltip with its name and key.
- Every icon, tab and panel field has a name for screen readers. The controls that wp draws itself publish name, value and state through the framework's `IAutomationStateProvider`.
- Nothing is shown by colour alone: the selected button also has a filled shape, and the object's kind is written out.

## Where every command goes

Every command stays in the menu bar and keeps its command name, so macros and keys go on working. The last column is the faster place, if there is one. "Panel" means the command now opens a page of the panel instead of a dialog.

| Menu | Commands | Also at |
| --- | --- | --- |
| File | `File.New` | "+" after the tabs; start page |
| | `File.NewFromTemplate`, `File.Open` | Start page |
| | `File.Close` | "×" on the tab |
| | `File.Save` | Command bar |
| | `File.SaveAs`, `File.SaveAsTemplate`, `File.SaveAsPdf`, `File.Export`, `File.PublishToEbook`, `File.Print`, `File.PrintPreview`, `File.Exit` | – |
| Edit | `Edit.Undo`, `Edit.Redo` | Command bar |
| | `Edit.Cut`, `Edit.Copy`, `Edit.Paste`, `Edit.SelectAll` | Right-click on the page |
| | `Edit.Find`, `Edit.FindNext`, `Edit.FindPrevious`, `Edit.FindCode` | Panel: Find. Find Code also in Reveal Codes |
| | `Edit.GoTo` | Click the page number in the status bar |
| View | `View.Draft`, `View.Page`, `View.TwoPages` | Status bar |
| | `Zoom.50`, `Zoom.75`, `Zoom.100`, `Zoom.150`, `Zoom.200`, `Zoom.PageWidth`, `Zoom.FullPage` | Status bar: slider, and a menu on the percentage |
| | `View.RevealCodes` | Command bar |
| | `RevealCodes.Bottom`, `RevealCodes.Left`, `RevealCodes.Right` | Right-click on the Reveal Codes title |
| | `Workspace.Standard`, `Workspace.WordLike`, `Workspace.Classic` | Start page; Settings |
| | `View.Ruler`, `View.Guidelines`, `View.ShadowCursor` | – |
| Insert | `Insert.Table`, `Insert.Image`, `Insert.TextBox`, `Insert.Equation`, `Insert.FormField`, `Insert.HorizontalLine`, `Insert.Date`, `Insert.PageBreak`, `Insert.ColumnBreak`, `Insert.Footnote`, `Insert.Endnote`, `Insert.PageNumber`, `Insert.HeaderA`, `Insert.FooterA`, `Insert.HeaderB`, `Insert.FooterB` | Command bar: Insert |
| | `Insert.Symbol` | Panel: Symbols |
| | `Insert.Bullets`, `Insert.Numbering` | Command bar |
| | `Outline.Numbers`, `Outline.Demote`, `Outline.Promote` | Arrow beside Numbering |
| Format | `Format.Font` | Panel: Properties |
| | `Font.Bold`, `Font.Italic`, `Font.Underline` | Command bar |
| | `Font.DoubleUnderline`, `Font.Strikeout`, `Font.Superscript`, `Font.Subscript`, `Font.SmallCaps`, `Font.Redline`, `Format.CopyFormat`, `Format.ApplyFormat` | Command bar: More |
| | `Justify.Left`, `Justify.Center`, `Justify.Right`, `Justify.Full` | Command bar |
| | `Justify.All` | Panel: Properties |
| | `Spacing.Single`, `Spacing.OneAndHalf`, `Spacing.Double` | Command bar: line spacing |
| | `Format.Page`, `Format.Columns`, `Format.TabSet` | Panel: Properties |
| | `Format.Styles` | Panel: Styles; list in the command bar |
| | `Format.Indent`, `Format.DoubleIndent`, `Format.HangingIndent`, `Format.CenterLine`, `Format.FlushRight` | Panel: Properties |
| | `Format.MakeItFit` | – |
| Table | `Table.Create` | Command bar: Insert |
| | `Table.InsertRow`, `Table.JoinCell`, `Table.SplitCell`, `Table.Formula`, `Table.Delete` | Command bar in a table |
| | `Table.Format`, `Table.Borders` | Panel: Properties; Borders and Fill in the command bar |
| | `Table.NextCell` | Tab key |
| Tools | `Tools.SpellCheck`, `Tools.GrammarCheck`, `Tools.Thesaurus` | Panel: Review |
| | `Tools.SpellAsYouGo`, `Tools.QuickCorrect` | Panel: Review; Settings |
| | `Tools.WordCount` | Click the word count in the status bar |
| | `Tools.MarkForRedaction`, `Tools.SaveRedacted` | Panel: Review |
| | `Tools.Sort`, `Tools.Merge`, `Tools.Settings` | – |
| | `Mark.Contents1`, `Mark.Contents2`, `Mark.Contents3`, `Tools.TableOfContents`, `Mark.Citation`, `Tools.TableOfAuthorities`, `File.Bates` | – |
| | `Format.PleadingPaper` | Panel: Properties, Page |
| | `Macro.Play`, `Macro.Record`, `Macro.PlayAgain` | "Recording" in the status bar stops it |
| Window | the list of documents | Tabs |
| Help | `Help.Keys`, `Help.About` | – |
| Keys only | `Edit.Block`, `Edit.Cancel`, `Edit.Replace`, `Window.Next`, `View.MenuBar` | Now also in Search commands. Insert/Typeover and Block show in the status bar |

New commands: Search commands, Theme (System, Light, Dark), Dark page, Side panel, and Start page, all under View.

The seven items that do nothing leave the menus until they are built. Cascade and Tile are not needed with tabs.

## Can it be built?

Checked in the `Majorsilence.Forms` source, and by drawing a small test window with its real controls in both themes.

| Part | How |
| --- | --- |
| Light and dark, following the system | Ready: CSS themes and `SystemInformation.PrefersDarkColorScheme` |
| Menu bar, dialogs, text fields, lists, combo boxes, check boxes, buttons | Ready, with theme rules |
| Command bar | Drawn in wp. `ToolStrip` does show the icons, but tightly packed at 16 px, and its overflow setting does nothing (see `forms-gaps.md`) |
| Tabs with a close button | Drawn in wp. The framework's `TabStrip` was seen only as plain underlined text |
| Icon strip, status bar, zoom slider | Drawn in wp. `StatusStrip` ignores label colours and `TrackBar` looks dated |
| Panel | wp panel with framework controls in it |
| Search commands, start page | wp controls; the list in a `PopupWindow` |
| Reveal Codes, ruler, selection frame, page | Already drawn in wp. Reveal Codes and the ruler need their colours made settable. The page already takes colours; its frame is a fixed blue |
| Title bar in the window colour | Ready, with one catch: its buttons use the "text on accent" colour, so that has to be dark in the light theme, and primary buttons then need their own text colour. A separate title bar colour in the framework would be cleaner, but is not required |

No framework change is required.

## Plan

Each step leaves the app working with all tests passing, and can be released by itself. Sizes compare the steps with one another: S, M, L.

| Step | What | Size | Risk |
| --- | --- | --- | --- |
| 1 | **Colours.** One palette class, the light and dark themes, settable colours in Reveal Codes, ruler and frame, the Theme setting. Classic gets a blue Reveal Codes | M | Low. Colours fixed inside dialogs may show up in dark |
| 2 | **Icons and command bar** in place of the two text bars, for text only | M | Medium. `MainFormTests` and `WorkspaceTests` use the main window |
| 3 | **Search commands**, and removal of the empty menu items | S | Low |
| 4 | **Tabs and status bar** | M | Medium. Switching and closing documents, unsaved changes |
| 5 | **Panel, with Find and Review** first, as they gain most | L | Medium. Focus moves between page and panel, and the text can change while the panel is open |
| 6 | **Properties for text, table, text box and picture**, and the command bar that follows the selection | L | High. Changes apply at once, so Undo and macro recording must treat a drag or a typed number as one step |
| 7 | **Styles, Symbols, Page, Columns, Tabs in the panel**; Reveal Codes double-click opens the page | M | Low after step 6 |
| 8 | **Start page**, recent files, recovery | M | Low. A new list in the settings file |
| 9 | **One layout for the remaining dialogs** | M | Low, but many files |
| 10 | **Check**: screen reader, keyboard only, 150% and 200% scale, all three workspaces, new screenshots | S | – |

Steps 1 to 3 already remove most of the dated look. A macro that names a command whose dialog moves to the panel must be tested in steps 5 to 7: today such a command waits for the dialog, and a panel does not.

## Decided on 24 December 2026

1. **Menu bar:** always visible, except in Classic, which keeps its empty screen and `Alt+=`.
2. **Page in the dark:** stays white. View > Theme > Dark Page makes it dark too. The dark pictures above show it with that option on.
3. **Panel at first start:** closed.
4. **Start page:** shown, with a setting to turn it off.
5. **Accent colour:** the teal.

## Built so far

All ten steps. What differs from the design for now:

- the outline commands are only in the menu and in Search commands, not beside Numbering
- the style list is empty when the text looks like none of the styles, because a document keeps the formatting of a style and not its name
- when there are too many tabs, those without room are in a list at the end; a dot marks a document with changes that are not saved
- system file and message windows keep the framework's own layout
- the start page restores or discards all unsaved documents together; recent files that are no longer there are left out, and the list cannot be cleared from the window
- with nothing selected, Properties has Text, Page, Columns and Tabs; back in ordinary text it shows the one of these used last
- the Columns and Tabs pages set the document's columns and tabs; a column or tab code in the text is still not edited, in Reveal Codes either
- header and footer text, and page numbers, stay dialogs and are not undone, as before
- Redaction is the fourth page of Review, called Redact so that the names fit
- a click on the Grammar tab sends nothing to the grammar server; its Check button and the command do
- F6 does not go to Reveal Codes, which does nothing with keys
- what is replaced from the Spelling, Grammar and Thesaurus pages is not written into a macro being recorded, as with the dialogs before
- in Properties, positions are chosen from a list and fill colours from named buttons, column widths are still typed as one list, and a picture's height is not shown (it keeps its shape)
- pictures and boxes have no handles to drag; their width is typed
- the Fill button of the command bar fills the cell; a row, column or the whole table is filled from the panel

### What step 10 checked

- **Screen reader:** a test walks the automation tree of the window, every panel page and most dialogs, and fails on anything a user can act on that has no name. Parts the framework builds inside a named control (scroll bars, up and down buttons, the title bar's buttons) are left out. **No real screen reader hears any of this yet**: see `forms-gaps.md`.
- **Keyboard:** tests show that each dialog starts in a field, Tab reaches every control, Escape cancels, and Tab reaches everything on each panel page and the start page. Not tried by hand with a real window.
- **150% and 200%:** the app's tests pass with `MF_HEADLESS_SCALE=1.5` and `2`, and the pictures were looked at. Not tried on a real high-resolution display.
- **Workspaces:** looked at in pictures; the existing tests cover their keys.
