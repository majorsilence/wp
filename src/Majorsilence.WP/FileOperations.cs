using System.Text;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Majorsilence.WP.Document.Formats;
using Majorsilence.WP.Pdf;

namespace Majorsilence.WP;

/// <summary>Loading and saving documents.</summary>
internal static class FileOperations
{
    public const string OpenFilter = "All documents|*.wpd;*.docx;*.odt;*.pdf;*.txt|WordPerfect 6 documents (*.wpd)|*.wpd|Word documents (*.docx)|*.docx|OpenDocument text (*.odt)|*.odt|PDF files, text only (*.pdf)|*.pdf|Text files (*.txt)|*.txt|All files (*.*)|*.*";
    public const string ExportFilter = "Word document (*.docx)|*.docx|OpenDocument text (*.odt)|*.odt|PDF (*.pdf)|*.pdf";
    public const string RedactedFilter = "PDF (*.pdf)|*.pdf|WordPerfect 6 document (*.wpd)|*.wpd|Word document (*.docx)|*.docx|OpenDocument text (*.odt)|*.odt|eBook (*.epub)|*.epub|Text file (*.txt)|*.txt";
    public const string SaveFilter = "WordPerfect 6 document (*.wpd)|*.wpd|Text file (*.txt)|*.txt";

    /// <summary>
    /// Reads a document from a file. Throws <see cref="InvalidDataException"/> with a message for the user when the format is
    /// not supported. <paramref name="askPassword"/> is called for an encrypted document; without it, or when it returns null,
    /// such a document is not opened.
    /// </summary>
    public static WpDocument Load(string path, Func<string?>? askPassword = null, Action<string>? tell = null)
    {
        var bytes = File.ReadAllBytes(path);
        WpDocument doc;
        var signed = bytes.Length > 4 && bytes[0] == 0xFF && bytes[1] == 'W' && bytes[2] == 'P' && bytes[3] == 'C';
        if (signed && Wp6Format.CanRead(bytes))
        {
            doc = Wp6Format.Read(bytes);
        }
        else if (bytes.Length > 4 && bytes[0] == 'P' && bytes[1] == 'K')
        {
            try
            {
                doc = path.EndsWith(".odt", StringComparison.OrdinalIgnoreCase) ? OdtFormat.Read(bytes) : DocxFormat.Read(bytes);
            }
            catch (Exception ex) when (ex is InvalidDataException or System.Xml.XmlException)
            {
                throw new InvalidDataException("This file could not be read as a Word or OpenDocument document: " + ex.Message);
            }

            // Saving writes WordPerfect, so the file is a new document until saved.
            doc.FilePath = null;
            doc.Modified = false;
            return doc;
        }
        else if (PdfImport.CanRead(bytes))
        {
            var read = PdfImport.Read(bytes, askPassword);
            tell?.Invoke(string.Join("\n", ["This document was rebuilt from the text of a PDF file. Expect the words in order, but not the original layout; tables and columns may be wrong.", .. read.Notes]));
            // Never saved over the PDF.
            read.Document.FilePath = null;
            read.Document.Modified = false;
            return read.Document;
        }
        // Text is tried before the older formats because WordPerfect 1 and 4.2 have no signature, only their content.
        else if (!signed && LooksLikeText(bytes) && IsUtf8(bytes))
        {
            doc = WpDocument.FromText(DecodeText(bytes));
        }
        else if (LegacyFormats.CanRead(bytes))
        {
            string? password = null;
            if (LegacyFormats.IsEncrypted(bytes))
            {
                password = askPassword?.Invoke() ?? throw new InvalidDataException("This document is password-protected.");
            }

            doc = LegacyFormats.Read(bytes, password);
            // There is no writer for these formats, so saving would silently convert the file: make it a new document instead.
            doc.FilePath = null;
            doc.Modified = false;
            return doc;
        }
        else if (signed)
        {
            throw new InvalidDataException("This WordPerfect file cannot be opened: it is password-protected, damaged or not a document.");
        }
        else if (LooksLikeText(bytes))
        {
            doc = WpDocument.FromText(DecodeText(bytes));
        }
        else
        {
            throw new InvalidDataException("This file is not a format Majorsilence.WP can open yet.");
        }

        doc.FilePath = path;
        doc.Modified = false;
        return doc;
    }

    private static bool IsUtf8(byte[] bytes) => System.Text.Unicode.Utf8.IsValid(bytes);

    private static bool LooksLikeText(byte[] bytes)
    {
        var n = Math.Min(bytes.Length, 4096);
        for (var i = 0; i < n; i++)
            if (bytes[i] == 0 || (bytes[i] < 9) || (bytes[i] is > 13 and < 32 && bytes[i] != 27)) return false;
        return true;
    }

    private static string DecodeText(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        try { return new UTF8Encoding(false, true).GetString(bytes); }
        catch (ArgumentException) { return Encoding.Latin1.GetString(bytes); }
    }

    /// <summary>
    /// Saves a document. A .wpd is written as WordPerfect 6 (experimental: nothing has checked the result against WordPerfect
    /// itself) to a temporary file that then replaces the original, and the first save over an existing file keeps a .bak copy.
    /// </summary>
    public static void Save(WpDocument doc, string path)
    {
        var bytes = path.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)
            ? new UTF8Encoding(false).GetBytes(doc.GetText().Replace("\n", Environment.NewLine, StringComparison.Ordinal))
            : Wp6Format.Write(doc, DrawingRenderer.ToRaster, EquationPainter.ToPicture, FormFieldPainter.ToPicture);

        var temp = path + ".tmp";
        File.WriteAllBytes(temp, bytes);
        if (File.Exists(path))
        {
            var backup = path + ".bak";
            if (!File.Exists(backup)) File.Copy(path, backup);
            File.Move(temp, path, true);
        }
        else File.Move(temp, path);

        doc.FilePath = path;
        doc.Modified = false;
    }

    /// <summary>Writes a copy in another format (.docx or .odt) without changing the document's own file or its modified state.</summary>
    public static void Export(WpDocument doc, string path)
    {
        var bytes = path.EndsWith(".odt", StringComparison.OrdinalIgnoreCase) ? OdtFormat.Write(doc, DrawingRenderer.ToPng, EquationPainter.ToPicture) : DocxFormat.Write(doc, DrawingRenderer.ToPng);
        var temp = path + ".tmp";
        File.WriteAllBytes(temp, bytes);
        File.Move(temp, path, true);
    }

    /// <summary>Writes the document as an eBook.</summary>
    public static void WriteEpub(WpDocument doc, EpubInfo info, string path)
    {
        var temp = path + ".tmp";
        File.WriteAllBytes(temp, EpubFormat.Write(doc, info, DrawingRenderer.ToPlainPng));
        File.Move(temp, path, true);
    }

    /// <summary>
    /// Writes a copy without the marked text and the words in <paramref name="options"/>, in the format the file name's ending
    /// asks for. The file must not exist yet, so the original cannot be overwritten. Returns how many places had something removed.
    /// </summary>
    public static int SaveRedacted(WpDocument doc, RedactionOptions options, string path)
    {
        options.Flatten = DrawingRenderer.ToPlainPng;
        var (copy, places) = Redaction.Apply(doc, options);
        var bytes = Path.GetExtension(path).ToUpperInvariant() switch
        {
            ".PDF" => RedactedPdf(copy),
            ".DOCX" => DocxFormat.Write(copy, DrawingRenderer.ToPng),
            ".ODT" => OdtFormat.Write(copy, DrawingRenderer.ToPng, EquationPainter.ToPicture),
            ".EPUB" => EpubFormat.Write(copy, new EpubInfo("Redacted copy"), DrawingRenderer.ToPlainPng),
            ".TXT" => new UTF8Encoding(false).GetBytes(copy.GetText().Replace("\n", Environment.NewLine, StringComparison.Ordinal)),
            ".WPD" => Wp6Format.Write(copy, DrawingRenderer.ToRaster, EquationPainter.ToPicture, FormFieldPainter.ToPicture),
            var other => throw new IOException("A redacted copy cannot be saved as \"" + other + "\". Use .pdf, .wpd, .docx, .odt, .epub or .txt."),
        };
        using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        file.Write(bytes);
        return places;
    }

    /// <summary>Makes a PDF of a laid-out document. Its form fields can be filled in there.</summary>
    internal static byte[] ToPdf(WpDocument doc, Layout.DocumentLayout layout, string title, BatesStamp? bates = null)
    {
        var fields = FormFieldPainter.Place(doc, layout);
        using var print = DocumentPrinter.Create(doc, layout, title, bates, fields.Count == 0);
        using var stream = new MemoryStream();
        print.PrintToPdf(stream);
        return PdfForm.AddFields(stream.ToArray(), [.. fields.Select(f => new PdfFormField(f.Page, f.X, f.Y, f.Box.Width, f.Box.Ascent + f.Box.Descent, f.Box.Field, f.Box.FontSize, f.Color,
            [.. f.Box.Lines.Select((text, n) => (text, f.Box.Baseline(n)))], f.Box.CheckMark))]);
    }

    private static byte[] RedactedPdf(WpDocument copy)
    {
        using var measurer = new FormsTextMeasurer();
        // The PDF gets a title of its own: the original's name may be one of the words.
        using var print = DocumentPrinter.Create(copy, new Layout.DocumentLayout(copy, measurer), "Redacted copy");
        using var stream = new MemoryStream();
        print.PrintToPdf(stream);
        return stream.ToArray();
    }

    /// <summary>
    /// Returns whether saving as WordPerfect 6 would lose the headers and footers: the writer adds them as prefix packets, which
    /// it cannot do when the file's index is spread over several blocks.
    /// </summary>
    public static bool WouldLoseHeaderFooter(WpDocument doc) => Wp6Format.WouldLoseHeaders(doc);

    /// <summary>
    /// Says what saving as WordPerfect 6 would lose, or null when nothing: headers and notes the file's index has no room for, new
    /// pictures, lines and text boxes for the same reason, and characters WordPerfect has no code for.
    /// </summary>
    public static string? Wp6Losses(WpDocument doc)
    {
        var lost = new List<string>();
        if (WouldLoseHeaderFooter(doc)) lost.Add("Changes to headers and footers: this file has no room for them.");
        if (Wp6Format.WouldLoseNotes(doc)) lost.Add("New or changed footnotes and endnotes: this file has no room for them.");
        if (Wp6Format.WouldLoseStyles(doc)) lost.Add("New or changed styles: this file has no room for them.");
        for (var i = 0; i < doc.Count; i++)
        {
            if (doc[i].Kind is not (CodeKind.Picture or CodeKind.Equation or CodeKind.FormField or CodeKind.HorizontalLine or CodeKind.TextBox) || Wp6Format.Keeps(doc, doc[i])) continue;
            lost.Add("New pictures, equations, form fields, lines or text boxes: this file has no room for them.");
            break;
        }

        if (doc.Page.PleadingLines > 0) lost.Add("Pleading paper (line numbers and rules).");
        if (Enumerable.Range(0, doc.Count).Any(i => doc[i].Kind == CodeKind.Mark)) lost.Add("Marks for tables of contents and authorities. The tables stay as text but can no longer be updated.");
        if (Redaction.Marks(doc).Count > 0) lost.Add("Redaction marks. The marked text itself stays in the file: use Tools > Redact > Save Redacted Copy to remove it.");
        if (!Wp6Format.CanWriteText(doc)) lost.Add("Characters WordPerfect has no code for (they become question marks).");
        return lost.Count == 0 ? null : string.Join("\n", lost);
    }

    // ---- autosave ------------------------------------------------------------------------------------------------------

    /// <summary>Gets or sets the folder autosave files go in (a test can point it elsewhere).</summary>
    public static string AutosaveDirectory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Majorsilence.WP", "autosave");

    /// <summary>Writes a recovery copy of a document. It is a WordPerfect 6 file named after <paramref name="id"/>; the original is not touched.</summary>
    public static void WriteAutosave(string id, WpDocument doc, string title = "")
    {
        Directory.CreateDirectory(AutosaveDirectory);
        var path = Path.Combine(AutosaveDirectory, id + ".wpd");
        var temp = path + ".tmp";
        File.WriteAllBytes(temp, Wp6Format.Write(doc, DrawingRenderer.ToRaster, EquationPainter.ToPicture, FormFieldPainter.ToPicture));
        File.Move(temp, path, true);
        File.WriteAllText(Path.ChangeExtension(path, ".title"), title);
    }

    /// <summary>Gets what the document of a recovery copy was called, or "a document".</summary>
    public static string AutosaveTitle(string file)
    {
        try
        {
            var title = File.ReadAllText(Path.ChangeExtension(file, ".title")).Trim();
            if (title.Length > 0) return title.Length > 80 ? title[..80] : title;
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return "a document";
    }

    /// <summary>Deletes a document's recovery copy, if it has one.</summary>
    public static void DeleteAutosave(string id)
    {
        var path = Path.Combine(AutosaveDirectory, id + ".wpd");
        try
        {
            File.Delete(path);
            File.Delete(Path.ChangeExtension(path, ".title"));
        }
        catch (IOException) { /* a recovery copy that cannot be deleted is offered again next time */ }
        catch (UnauthorizedAccessException) { }
    }

    /// <summary>Lists recovery copies left by a session that did not end cleanly.</summary>
    public static string[] FindAutosaves()
        => Directory.Exists(AutosaveDirectory) ? Directory.GetFiles(AutosaveDirectory, "*.wpd") : [];
}
