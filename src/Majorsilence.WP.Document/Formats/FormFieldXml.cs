using System.Globalization;
using System.Xml.Linq;

namespace Majorsilence.WP.Document.Formats;

/// <summary>Form fields as content controls (DOCX) and form controls (ODT).</summary>
internal static class FormFieldXml
{
    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly XNamespace W14 = "http://schemas.microsoft.com/office/word/2010/wordml";
    public static readonly XNamespace Form = "urn:oasis:names:tc:opendocument:xmlns:form:1.0";
    private static readonly XNamespace Xml = XNamespace.Xml;

    // What a content control has no place for goes in its tag: the width, the lines and whether it is required.
    private const string TagStart = "MWP|";

    // ---- DOCX ----------------------------------------------------------------------------------------------------------

    /// <summary>Makes a content control around a run that has the field's text.</summary>
    public static XElement ToWord(FormFieldData f, int id, XElement run)
    {
        static XElement Val(XName name, object value) => new(name, new XAttribute(name.Namespace + "val", value));
        var empty = f.Kind != FormFieldKind.CheckBox && f.Value.Length == 0;
        var properties = new XElement(W + "sdtPr", Val(W + "alias", DocxFormat.Clean(f.Name)),
            Val(W + "tag", string.Create(CultureInfo.InvariantCulture, $"{TagStart}{f.Width:0.###}|{f.Lines}|{(f.Required ? 1 : 0)}")), Val(W + "id", id), empty ? new XElement(W + "showingPlcHdr") : null);
        properties.Add(f.Kind switch
        {
            FormFieldKind.CheckBox => new XElement(W14 + "checkbox", new XAttribute(XNamespace.Xmlns + "w14", W14), Val(W14 + "checked", f.IsChecked ? 1 : 0),
                new XElement(W14 + "checkedState", new XAttribute(W14 + "val", "2612"), new XAttribute(W14 + "font", "MS Gothic")),
                new XElement(W14 + "uncheckedState", new XAttribute(W14 + "val", "2610"), new XAttribute(W14 + "font", "MS Gothic"))),
            FormFieldKind.List => new XElement(W + "dropDownList", f.ChoiceList.Select(c => new XElement(W + "listItem", new XAttribute(W + "displayText", DocxFormat.Clean(c)), new XAttribute(W + "value", DocxFormat.Clean(c))))),
            _ => new XElement(W + "text", f.Lines > 1 ? new XAttribute(W + "multiLine", 1) : null),
        });
        run.Elements().Where(e => e.Name != W + "rPr").Remove();
        var text = f.Kind == FormFieldKind.CheckBox ? f.PlainText : empty ? f.Kind == FormFieldKind.List ? "Choose an item." : "Click to enter text." : f.Value;
        if (f.Kind == FormFieldKind.CheckBox)
        {
            var look = run.Element(W + "rPr")!;
            look.Element(W + "rFonts")?.Remove();
            look.AddFirst(new XElement(W + "rFonts", new XAttribute(W + "ascii", "MS Gothic"), new XAttribute(W + "hAnsi", "MS Gothic"), new XAttribute(W + "eastAsia", "MS Gothic")));
        }

        foreach (var (line, n) in text.Split('\n').Select((l, n) => (l, n)))
        {
            if (n > 0) run.Add(new XElement(W + "br"));
            run.Add(new XElement(W + "t", new XAttribute(Xml + "space", "preserve"), DocxFormat.Clean(line)));
        }

        return new XElement(W + "sdt", properties, new XElement(W + "sdtContent", run));
    }

    /// <summary>Gets whether a content control is one this program has as a field.</summary>
    public static bool IsField(XElement sdt) => sdt.Name == W + "sdt" && KindOf(sdt.Element(W + "sdtPr")) is not null;

    private static XElement? KindOf(XElement? properties) => properties?.Elements().FirstOrDefault(e => e.Name == W + "text" || e.Name == W + "dropDownList" || e.Name == W + "comboBox" || e.Name.LocalName == "checkbox");

    public static FormFieldData FromWord(XElement sdt)
    {
        var properties = sdt.Element(W + "sdtPr")!;
        var kind = KindOf(properties)!;
        string? Val(XElement? e) => e?.Attributes().FirstOrDefault(a => a.Name.LocalName == "val")?.Value;
        var tag = Val(properties.Element(W + "tag")) ?? "";
        var name = Val(properties.Element(W + "alias")) is { Length: > 0 } alias ? alias : tag.StartsWith(TagStart, StringComparison.Ordinal) ? "" : tag;
        var text = string.Concat(sdt.Element(W + "sdtContent")?.Descendants().Select(e => e.Name == W + "t" ? e.Value : e.Name == W + "br" || e.Name == W + "p" && e.ElementsBeforeSelf(W + "p").Any() ? "\n" : "") ?? []);
        if (properties.Element(W + "showingPlcHdr") is not null) text = "";
        var lines = kind.Attribute(W + "multiLine")?.Value is "1" or "true" or "on" ? Math.Max(3, text.Split('\n').Length) : 1;
        var field = kind.Name.LocalName switch
        {
            "checkbox" => new FormFieldData(FormFieldKind.CheckBox, name, Val(kind.Elements().FirstOrDefault(e => e.Name.LocalName == "checked")) is "1" or "true" or "on" ? FormFieldData.Checked : ""),
            "text" => new FormFieldData(FormFieldKind.Text, name, text, Math.Clamp(text.Split('\n').Max(l => l.Length) * 0.085, 2, 6), lines),
            _ => new FormFieldData(FormFieldKind.List, name, text, Choices: string.Join('\n', kind.Elements(W + "listItem").Select(i => (i.Attribute(W + "displayText") ?? i.Attribute(W + "value"))?.Value))),
        };
        if (tag.StartsWith(TagStart, StringComparison.Ordinal) && tag.Split('|') is [_, var width, var count, var required]
            && double.TryParse(width, NumberStyles.Float, CultureInfo.InvariantCulture, out var w) && int.TryParse(count, NumberStyles.None, CultureInfo.InvariantCulture, out var n))
            field = field with { Width = w, Lines = n, Required = required == "1" };
        return field.Normalised();
    }

    // ---- ODT -----------------------------------------------------------------------------------------------------------

    public static string ControlId(int number) => "control" + number.ToString(CultureInfo.InvariantCulture);

    public static XElement ToOpenDocument(FormFieldData f, int number)
    {
        var id = ControlId(number);
        var control = new XElement(Form + (f.Kind switch { FormFieldKind.CheckBox => "checkbox", FormFieldKind.List => "listbox", _ => f.Lines > 1 ? "textarea" : "text" }),
            new XAttribute(Form + "name", DocxFormat.Clean(f.Name)), new XAttribute(Xml + "id", id), new XAttribute(Form + "id", id));
        if (f.Required) control.Add(new XAttribute(Form + "input-required", "true"));
        switch (f.Kind)
        {
            case FormFieldKind.CheckBox:
                control.Add(new XAttribute(Form + "label", ""), new XAttribute(Form + "current-state", f.IsChecked ? "checked" : "unchecked"));
                break;
            case FormFieldKind.List:
                control.Add(new XAttribute(Form + "dropdown", "true"), f.ChoiceList.Select(c => new XElement(Form + "option", new XAttribute(Form + "label", DocxFormat.Clean(c)), new XAttribute(Form + "value", DocxFormat.Clean(c)), c == f.Value ? new XAttribute(Form + "current-selected", "true") : null)));
                break;
            default:
                if (f.Value.Length > 0) control.Add(new XAttribute(Form + "current-value", string.Join('\n', f.Value.Split('\n').Select(DocxFormat.Clean))));
                break;
        }

        return control;
    }

    /// <summary>Reads a form control, or returns null for a kind this program has no field for.</summary>
    /// <param name="control">The control.</param>
    /// <param name="width">Its width in points.</param>
    /// <param name="height">Its height in points.</param>
    /// <param name="fontSize">The size of the text around it.</param>
    public static FormFieldData? FromOpenDocument(XElement control, double width, double height, double fontSize)
    {
        string At(string name) => control.Attribute(Form + name)?.Value ?? "";
        var text = At("current-value") is { Length: > 0 } now ? now : At("value");
        var field = control.Name.LocalName switch
        {
            "checkbox" => new FormFieldData(FormFieldKind.CheckBox, At("name"), (At("current-state") is { Length: > 0 } s ? s : At("state")) == "checked" ? FormFieldData.Checked : ""),
            "listbox" => new FormFieldData(FormFieldKind.List, At("name"), control.Elements(Form + "option").FirstOrDefault(o => (o.Attribute(Form + "current-selected") ?? o.Attribute(Form + "selected"))?.Value == "true")?.Attribute(Form + "label")?.Value ?? "",
                Choices: string.Join('\n', control.Elements(Form + "option").Select(o => o.Attribute(Form + "label")?.Value))),
            "text" or "formatted-text" => new FormFieldData(FormFieldKind.Text, At("name"), text),
            "textarea" => new FormFieldData(FormFieldKind.Text, At("name"), text, Lines: Math.Max(2, (int)Math.Round(height / (fontSize * 1.2)))),
            _ => null,
        };
        if (field is null) return null;
        return (field with { Width = width > 0 && field.Kind != FormFieldKind.CheckBox ? Math.Round(width / 72, 3) : field.Width, Required = At("input-required") == "true" }).Normalised();
    }
}
