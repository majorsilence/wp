using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>
/// Document templates: a few starters written for this program, plus any .docx, .odt or .wpd files the user keeps in the templates
/// folder. Using one opens an untitled copy; the template file is never changed.
/// </summary>
internal static class Templates
{
    /// <summary>Gets or sets the folder of user templates. Tests point this at a temporary folder.</summary>
    public static string Directory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Majorsilence.WP", "templates");

    private static readonly string[] Extensions = [".docx", ".odt", ".wpd"];

    /// <summary>Returns the names of the starter templates.</summary>
    public static IReadOnlyList<string> Builtin { get; } = ["Letter", "Memo", "Report"];

    /// <summary>Returns the template names: the starters, then the user's (file names without the extension, sorted).</summary>
    public static List<string> List()
    {
        var names = new List<string>(Builtin);
        if (System.IO.Directory.Exists(Directory))
            names.AddRange(System.IO.Directory.EnumerateFiles(Directory)
                .Where(f => Extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase))
                .Select(f => Path.GetFileNameWithoutExtension(f))
                .Where(n => !Builtin.Contains(n, StringComparer.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Order(StringComparer.OrdinalIgnoreCase));
        return names;
    }

    /// <summary>Creates an untitled document from the named template, or null when there is no such template or it cannot be read.</summary>
    public static WpDocument? Create(string name)
    {
        var starter = Builtin.FirstOrDefault(b => b.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (starter is not null) return Starter(starter);
        var path = FindFile(name);
        if (path is null) return null;
        try
        {
            var doc = FileOperations.Load(path);
            doc.FilePath = null;
            doc.Modified = true;
            return doc;
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException or System.Xml.XmlException)
        {
            return null;
        }
    }

    /// <summary>Saves a document as a user template (a .docx, so headers, tables and pictures are kept). Returns the file written.</summary>
    public static string Save(WpDocument doc, string name)
    {
        var clean = string.Concat(name.Trim().Where(c => c >= ' ' && !"\\/:*?\"<>|".Contains(c, StringComparison.Ordinal)));
        if (clean.Length == 0) throw new ArgumentException("A template needs a name.", nameof(name));
        System.IO.Directory.CreateDirectory(Directory);
        var path = Path.Combine(Directory, clean + ".docx");
        FileOperations.Export(doc, path);
        return path;
    }

    private static string? FindFile(string name)
    {
        if (!System.IO.Directory.Exists(Directory)) return null;
        foreach (var ext in Extensions)
        {
            var path = Path.Combine(Directory, name + ext);
            if (File.Exists(path) && Path.GetFullPath(path).StartsWith(Path.GetFullPath(Directory), StringComparison.Ordinal)) return path;
        }

        return null;
    }

    private static WpDocument Starter(string name)
    {
        var items = new List<Element>();
        void Text(string text) => items.AddRange(WpDocument.ToElements(text));
        void Bold(string text) { items.Add(Element.On(Attr.Bold)); Text(text); items.Add(Element.Off(Attr.Bold)); }
        void Size(double pt) => items.Add(new Element(CodeKind.FontSize, (int)(pt * 100)));
        void Just(Justification j) => items.Add(new Element(CodeKind.Justification, (int)j));
        switch (name)
        {
            case "Letter":
                Just(Justification.Right);
                Text("[Your name]\n[Street address]\n[City, postcode]\n[Date]\n\n");
                Just(Justification.Left);
                Text("[Recipient name]\n[Recipient address]\n\nDear [name],\n\n[Write your letter here.]\n\nYours sincerely,\n\n\n[Your name]\n");
                break;
            case "Memo":
                Just(Justification.Left);
                Size(18);
                Bold("MEMO");
                Size(12);
                Text("\n\n");
                Bold("To:");
                Text(" [name]\n");
                Bold("From:");
                Text(" [name]\n");
                Bold("Date:");
                Text(" [date]\n");
                Bold("Subject:");
                Text(" [subject]\n");
                items.Add(new Element(CodeKind.HorizontalLine));
                Text("[Write your memo here.]\n");
                break;
            default:
                Just(Justification.Center);
                Size(24);
                Bold("[Report title]");
                Size(12);
                Text("\n[Author, date]\n\n");
                Just(Justification.Left);
                items.Add(new Element(CodeKind.ParaNumber, 1));
                Text("[First section]\n");
                items.Add(new Element(CodeKind.ParaNumber, 2));
                Text("[First point]\n");
                items.Add(new Element(CodeKind.ParaNumber, 1));
                Text("[Second section]\n");
                break;
        }

        var doc = new WpDocument();
        doc.Load(items);
        if (name == "Report") doc.Page.Footer = new HeaderFooter("Page " + HeaderFooter.PageNumber, Justification.Center);
        doc.Modified = true;
        return doc;
    }
}
