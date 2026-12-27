# Majorsilence.WP

The word processor's editor and file formats, for use in your own .NET 10 program. Project and full application:
https://github.com/majorsilence/wp

| Package | What it holds | User interface |
|---|---|---|
| `Majorsilence.WP.Controls` | `DocumentView` (the editor), `RevealCodesView`, `RulerControl`, printing | Majorsilence.Forms |
| `Majorsilence.WP.Document` | The document, editing and undo; reads and writes WordPerfect 6, DOCX, ODT, EPUB and more | none |
| `Majorsilence.WP.Layout` | Lines and pages | none |
| `Majorsilence.WP.Pdf` | Reads the text of PDF files; adds form fields to PDFs | none |
| `Majorsilence.Wpd` | C# port of libwpd: reads older WordPerfect formats | none |

These are early versions, and the programming interface may still change.

## The editor

`DocumentView` is a [Majorsilence.Forms](https://github.com/majorsilence/Majorsilence.Forms) control. It is the page
with its caret, selection, keys, mouse, scrolling and undo. It has no menus, toolbar or dialogs: your program supplies
those and calls methods such as `ToggleAttribute`, `SetJustification`, `InsertTable` and `ToggleList`.

In a Majorsilence.Forms program (add `Majorsilence.WP.Controls` and `Majorsilence.Forms.Avalonia`, or another backend):

```csharp
using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;

var form = new Form { Width = 900, Height = 700, Text = "Editor" };
var editor = new DocumentView(WpDocument.FromText("Hello")) { Dock = DockStyle.Fill };
form.Controls.Add(editor);
Application.Run(form);
```

In a program built with another toolkit, Majorsilence.Forms has host controls; in an Avalonia program it is
`editor.ToAvaloniaControl()`. See
[Embedding in a host app](https://github.com/majorsilence/Majorsilence.Forms/blob/main/docs/backends.md#embedding-in-a-host-app)
for WinForms, Uno and GTK 4.

## Files

```csharp
using Majorsilence.WP.Document.Formats;

var document = Wp6Format.Read(File.ReadAllBytes("letter.wpd"));   // or DocxFormat.Read, OdtFormat.Read
File.WriteAllBytes("letter.docx", DocxFormat.Write(document));
```

Writing `.wpd` is experimental: no written file has been opened in WordPerfect.

## Licence

LGPL 2.1 or later (`COPYING.LESSER` and `NOTICE` are in each package). Your program may use these libraries under its own
licence, but the people you give it to must be able to replace them with their own build of them. With ordinary
assemblies beside the program that is simple; if you compile ahead of time or trim into one file, read section 6 of the
licence first. "WordPerfect" is a trademark of its owner; this project is not affiliated with Corel.
