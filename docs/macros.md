# Macros

Tools > Macro records what you do, plays it again, and lets you edit it. A macro is plain text with one statement to a line.
The statements look like those of PerfectScript, but the two are not compatible.

```
// Makes every "Note:" bold and tells how many there were.
count := 0
PosDocTop
While FindNext("Note:")
    AttributeOn("Bold")
    count := count + 1
EndWhile
Message("Changed " + count)
```

## The language

| | |
|---|---|
| `// words` | a remark |
| `name := value` | sets a variable |
| `If` condition ... `ElseIf` condition ... `Else` ... `EndIf` | does one part or another |
| `While` condition ... `EndWhile` | repeats while the condition is true |
| `Repeat` number ... `EndRepeat` | repeats a number of times |
| `Quit` | ends the macro |

A value is a number (`1.5`), a text (`"words"`), or `True` or `False`. In a text, `\n` is a new line, `\t` a tab, `\"` a quotation
mark and `\\` a backslash. There are `+ - * /`, `= <> < > <= >=`, `And`, `Or`, `Not` and brackets; `+` joins texts. Capitals do not
matter in names. A line goes on to the next while a bracket is open.

## Statements

| | |
|---|---|
| `Type("text")` | types, as at the keyboard: QuickCorrect and lists work |
| `HardReturn`, `Tab`, `TabPrevious`, `DeleteCharNext`, `DeleteCharPrevious`, `ToggleTypeover` | the editing keys |
| `PosCharNext`, `PosWordNext`, `PosLineDown`, `PosLineEnd`, `PosParagraphNext`, `PosScreenDown`, `PosDocBottom` | move the caret; also `...Previous`, `PosLineUp`, `PosLineBeg`, `PosScreenUp`, `PosDocTop` |
| `SelectCharNext` and so on | the same, selecting |
| `GoToPage(2)` | goes to a page |
| `Font("Arial")`, `FontSize(12)`, `LineSpacing(1.5)`, `Style("Heading 1")` | formatting |
| `AttributeOn("Bold")`, `AttributeOff("Bold")` | also Italic, Underline, DoubleUnderline, Strikeout, Superscript, Subscript, SmallCaps, Redline |
| `ParagraphIndent(1, 0.5)` | where the paragraph starts and where its first line does, in inches, to the nearest tab stops |
| `InsertTable(3, 2)`, `InsertFootnote("text")`, `InsertEndnote("text")` | rows and columns; notes |
| `Message("text")` | shows a message |
| `PaperSize("A4")`, `Margins(1, 1, 1, 1)`, `Columns(2, 0.5)`, `TabStops(0.5, "1, 3")` | the page: margins are left, right, top, bottom in inches; columns take the space between them; tabs take the usual distance and stops of your own |
| `PleadingPaper(28)`, `SpaceToPleading()`, `SaveStyle("name")`, `DeleteStyle("name")` | pleading paper with that many lines (0 for none), and the named styles |
| `TableColumnWidths("2, 1.5")`, `TableBorders("Grid")`, `TableFill("Row", "FFEE99")`, `HeaderRows(1)` | the table at the caret; borders are Grid, Outside or None, fill goes to a Cell, Row, Column or Table, and "none" clears it |
| `ObjectWidth(2.5)`, `ObjectText("...")` | the selected picture or text box; the width is in inches. `Object.Left`, `Object.Beside` and the like place it |
| `Font.Bold`, `Insert.Date`, `File.Save` ... | any command of the menus; one with a dialog shows it and waits. Find, Find Code, Spell Check, Grammar Check, Thesaurus and Save Redacted Copy open the side panel, and the macro goes on at once |

The keys take a number for how often: `PosCharNext(3)`. The list at the top of the macro editor has every statement and command.

## Functions

| | |
|---|---|
| `FindNext("text")` | finds and selects the next match, up to the end of the document; whether there was one |
| `Find("text")`, `FindPrevious("text")` | the same, but goes round at the end, as the Find panel does |
| `ReplaceAll("find", "replace")` | the number replaced. A last value of `True` in any of these matches capitals |
| `Ask("question", "first answer")` | a text from the user; Cancel ends the macro |
| `Confirm("question")` | Yes or No as `True` or `False` |
| `SelectedText()`, `AtStart()`, `AtEnd()`, `PageNumber()`, `PageCount()`, `WordCount()` | the document |
| `Length`, `Upper`, `Lower`, `Trim`, `Part("text", 2, 3)`, `Position("text", "find")` | texts; places count from 1 |
| `Text(1)`, `Number("1")`, `Round(1.234, 2)`, `Date("yyyy-MM-dd")` | numbers and dates |

## What macros cannot do

They cannot start programs, and only the menu commands touch files: opening and saving under a new name ask as usual, while
`File.Save` saves the current document as Ctrl+S does. Documents do not hold macros, so opening one never runs anything. Read a macro
from somebody else before you play it.
