using System.Globalization;

namespace Majorsilence.WP.Document;

/// <summary>What a form field asks for.</summary>
public enum FormFieldKind
{
    /// <summary>Text to type.</summary>
    Text,
    /// <summary>A box to check.</summary>
    CheckBox,
    /// <summary>One of a list of choices.</summary>
    List,
}

/// <summary>A field in the text for somebody to fill in, in a PDF or another program.</summary>
/// <param name="Kind">What it asks for.</param>
/// <param name="Name">Its name, which a filled-in form is read by.</param>
/// <param name="Value">What is in it at first: text, one of the choices, or <see cref="Checked"/>.</param>
/// <param name="Width">Its width in inches; a check box is as large as the text.</param>
/// <param name="Lines">How many lines of text it has room for.</param>
/// <param name="Choices">The choices of a list, one to a line.</param>
/// <param name="Required">Whether it must be filled in.</param>
public sealed record FormFieldData(FormFieldKind Kind, string Name, string Value = "", double Width = 2, int Lines = 1, string Choices = "", bool Required = false)
{
    /// <summary>The value of a check box that is checked.</summary>
    public const string Checked = "Yes";

    private const char Between = '\u001F';

    // As for an equation: the box code it was read from in a WordPerfect 6 file, and what it was drawn like there.
    internal Wp6Source? Wp6 { get; init; }
    internal string? DrawnAs { get; init; }

    /// <summary>Gets whether it is a check box that is checked.</summary>
    public bool IsChecked => Kind == FormFieldKind.CheckBox && Value.Length > 0;

    /// <summary>Gets the choices of a list.</summary>
    public IReadOnlyList<string> ChoiceList => Choices.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.Ordinal).ToArray();

    /// <summary>Gets the field as plain characters, for formats without fields.</summary>
    public string PlainText => Kind switch
    {
        FormFieldKind.CheckBox => IsChecked ? "\u2612" : "\u2610",
        _ when Value.Length > 0 => Value.Replace('\n', ' '),
        FormFieldKind.List => string.Join(" / ", ChoiceList),
        _ => new string('_', Math.Clamp((int)(Width * 10), 5, 60)),
    };

    /// <summary>Returns the field with everything in the range it should be in.</summary>
    public FormFieldData Normalised()
    {
        static string Clean(string text, bool lines)
            => string.Concat(text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Select(c => c == '\n' ? lines ? "\n" : " " : char.IsControl(c) ? "" : c.ToString()));
        var field = this with { Name = Clean(Name, false).Trim(), Choices = Clean(Choices, true), Width = double.IsFinite(Width) ? Math.Clamp(Width, 0.3, 12) : 2, Lines = Kind == FormFieldKind.Text ? Math.Clamp(Lines, 1, 40) : 1 };
        if (field.Name.Length == 0) field = field with { Name = "Field" };
        return field with
        {
            Value = Kind switch
            {
                FormFieldKind.CheckBox => Value.Length > 0 ? Checked : "",
                FormFieldKind.List => field.ChoiceList.Contains(Value.Trim()) ? Value.Trim() : "",
                _ => Clean(Value, field.Lines > 1),
            },
        };
    }

    // Everything in one string, for a WordPerfect 6 file.
    internal string Pack() => string.Join(Between, ((int)Kind).ToString(CultureInfo.InvariantCulture), Name, Value, Width.ToString("R", CultureInfo.InvariantCulture), Lines.ToString(CultureInfo.InvariantCulture), Choices, Required ? "1" : "0");

    internal static FormFieldData? Unpack(string text)
        => text.Split(Between) is [var kind, var name, var value, var width, var lines, var choices, var required]
           && int.TryParse(kind, NumberStyles.None, CultureInfo.InvariantCulture, out var k) && k <= (int)FormFieldKind.List
           && double.TryParse(width, NumberStyles.Float, CultureInfo.InvariantCulture, out var w) && int.TryParse(lines, NumberStyles.None, CultureInfo.InvariantCulture, out var n)
            ? new FormFieldData((FormFieldKind)k, name, value, w, n, choices, required == "1").Normalised()
            : null;
}

/// <summary>Draws a form field in a formatting state as a picture, or returns null when it cannot.</summary>
public delegate EquationPicture? FormFieldDrawer(FormFieldData field, TextState state);
