using Majorsilence.WP.Document;

namespace Majorsilence.WP.Controls;

public partial class DocumentView
{
    /// <summary>Gets the index of the picture, text box, equation or form field that is selected and nothing else, or -1.</summary>
    public int SelectedObject
    {
        get
        {
            var (s, e) = Selection;
            return e == s + 1 && s < document.Count && document[s].Kind is CodeKind.Picture or CodeKind.TextBox or CodeKind.Equation or CodeKind.FormField ? s : -1;
        }
    }

    /// <summary>Gets the row and column, from 1, of the table cell the caret is in, or null outside tables.</summary>
    public (int Row, int Column)? CaretCell => layout.CellAt(caret) is { } c ? (c.Cell / c.Cols + 1, c.Cell % c.Cols + 1) : null;

    /// <summary>Gets whether the text runs beside the selected picture or text box.</summary>
    public bool ObjectBeside => SelectedObject is var i && i >= 0 && document[i] is var e
        && (e.Data is TextBoxData { Floating: true } || (e.Kind == CodeKind.Picture && e.Value is >= 1 and <= 3));

    /// <summary>Gets whether the selected picture or text box is at the left, centre or right.</summary>
    public Justification ObjectSide
    {
        get
        {
            if (SelectedObject is not (>= 0 and var i)) return Justification.Left;
            var e = document[i];
            var value = e.Kind switch
            {
                CodeKind.TextBox => e.Value,
                CodeKind.Picture when e.Value is >= 1 and <= 3 => e.Value - 1,
                _ => document.StateAt(i).Justification switch { Justification.Center => 1, Justification.Right => 2, _ => 0 },
            };
            return value switch { 1 => Justification.Center, 2 => Justification.Right, _ => Justification.Left };
        }
    }

    /// <summary>Gets the width in inches of the selected picture or text box, or 0.</summary>
    public double ObjectWidth => SelectedObject is var i && i >= 0
        ? document[i].Data switch { TextBoxData box => box.Width, PictureData picture => picture.Width / 72, _ => 0 }
        : 0;

    /// <summary>
    /// Puts the selected picture or text box at the left, centre or right, and on a line of its own or with the text beside it,
    /// as one step. Returns false when neither is selected.
    /// </summary>
    public bool PlaceObject(Justification side, bool beside)
    {
        if (SelectedObject is not (>= 0 and var i)) return false;
        var e = document[i];
        var at = side switch { Justification.Center => 1, Justification.Right => 2, _ => 0 };
        if (side == ObjectSide && beside == ObjectBeside) return true;
        if (e.Data is TextBoxData box)
        {
            var moved = MakeTextBox(new TextBoxData("", 1), box.Text, box.Width, side, beside);
            document.Replace(i, 1, [moved], "Position", false);
        }
        else if (e.Data is PictureData picture && e.Kind == CodeKind.Picture)
        {
            document.BeginGroup("Position");
            try
            {
                document.Replace(i, 1, [new Element(CodeKind.Picture, beside ? at + 1 : 0, picture.Changed(picture.Width, picture.Height))], "Position", false);
                // A picture on a line of its own is placed by its paragraph.
                if (!beside)
                {
                    var before = document.Count;
                    Formatting.SetJustification(document, i, i + 1, side);
                    i += document.Count - before;
                }
            }
            finally { document.EndGroup(); }
            while (i < document.Count && document[i].Kind != CodeKind.Picture) i++;
        }
        else return false;

        Select(i, i + 1);
        return true;
    }

    /// <summary>Makes the selected picture or text box this wide, in inches; a picture keeps its shape.</summary>
    public bool SetObjectWidth(double inches)
    {
        if (SelectedObject is not (>= 0 and var i) || !double.IsFinite(inches)) return false;
        var e = document[i];
        inches = Math.Clamp(inches, 0.5, 12);
        if (Math.Abs(inches - ObjectWidth) < 0.005) return true;
        Element changed;
        if (e.Data is TextBoxData box) changed = MakeTextBox(new TextBoxData("", 1), box.Text, inches, ObjectSide, box.Floating);
        else if (e.Data is PictureData picture && e.Kind == CodeKind.Picture && picture.Width > 0)
            changed = new Element(CodeKind.Picture, e.Value, picture.Changed(inches * 72, picture.Height * inches * 72 / picture.Width));
        else return false;

        document.Replace(i, 1, [changed], "Size", false);
        Select(i, i + 1);
        return true;
    }

    /// <summary>Changes the words in the selected text box.</summary>
    public bool SetObjectText(string text)
    {
        if (SelectedObject is not (>= 0 and var i) || document[i].Data is not TextBoxData box) return false;
        if (text.Replace("\r", "", StringComparison.Ordinal) == box.Text) return true;
        EditTextBox(i, text, box.Width, ObjectSide, box.Floating);
        Select(i, i + 1);
        return true;
    }

    /// <summary>Removes the selected picture, text box, equation or form field.</summary>
    public bool DeleteObject()
    {
        if (SelectedObject is not (>= 0 and var i)) return false;
        document.Delete(i, 1);
        CaretIndex = i;
        return true;
    }
}
