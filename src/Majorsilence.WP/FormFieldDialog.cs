using Majorsilence.Forms;
using Majorsilence.WP.Document;
using Majorsilence.WP.Pdf;

namespace Majorsilence.WP;

/// <summary>Asks for a form field.</summary>
internal sealed class FormFieldDialog : DialogForm
{
    private readonly ComboBox kind = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox name = new() { };
    private readonly NumericUpDown width = new() { DecimalPlaces = 2, Increment = 0.25m, Minimum = 0.3m, Maximum = 12 };
    private readonly NumericUpDown lines = new() { Minimum = 1, Maximum = 40 };
    private readonly TextBox value = new() { Multiline = true };
    private readonly CheckBox isChecked = new() { Text = "Checked at first" };
    private readonly TextBox choices = new() { Multiline = true };
    private readonly CheckBox required = new() { Text = "Must be filled in" };
    private readonly Label status = new() { };
    private readonly Button ok = new() { Text = "OK", DialogResult = DialogResult.OK };
    private readonly IReadOnlySet<string> taken;

    /// <param name="field">The field to change, or null for a new one.</param>
    /// <param name="taken">The names of the other fields.</param>
    public FormFieldDialog(FormFieldData? field, IReadOnlySet<string> taken)
        : base(field is null ? "Insert Form Field" : "Edit Form Field", 360)
    {
        this.taken = taken;
        AddField("Kind", kind, width: 200);
        AddField("Name", name);
        AddFields(("Width in inches", width), ("Lines", lines));
        AddField("Text at first", value, 60);
        AddWide(isChecked);
        AddField("Choices, one to a line", choices, 90);
        AddWide(required);
        AddWide(status, 36);
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        SetButtons(ok, cancel, [ok, cancel]);
        kind.Items.AddRange(["Text", "Check box", "List of choices"]);
        var n = 1;
        while (taken.Contains("Field " + n)) n++;
        var shown = field ?? new FormFieldData(FormFieldKind.Text, "Field " + n);
        kind.SelectedIndex = (int)shown.Kind;
        name.Text = shown.Name;
        width.Value = (decimal)Math.Clamp(shown.Width, 0.3, 12);
        lines.Value = Math.Clamp(shown.Lines, 1, 40);
        value.Text = shown.Kind == FormFieldKind.CheckBox ? "" : shown.Value;
        isChecked.Checked = shown.IsChecked;
        choices.Text = shown.Choices;
        required.Checked = shown.Required;
        kind.SelectedIndexChanged += (_, _) => ShowParts();
        name.TextChanged += (_, _) => Check();
        value.TextChanged += (_, _) => Check();
        choices.TextChanged += (_, _) => Check();
        ShowParts();
    }

    internal ComboBox KindBox => kind;

    internal TextBox NameBox => name;

    internal TextBox ChoicesBox => choices;

    internal TextBox ValueBox => value;

    internal bool CanAccept => ok.Enabled;

    internal string Status => status.Text;

    private FormFieldKind Kind => (FormFieldKind)Math.Max(0, kind.SelectedIndex);

    /// <summary>Gets the field as asked for.</summary>
    public FormFieldData Field => new FormFieldData(Kind, name.Text, Kind == FormFieldKind.CheckBox ? isChecked.Checked ? FormFieldData.Checked : "" : value.Text, (double)width.Value, (int)lines.Value,
        Kind == FormFieldKind.List ? choices.Text.Replace("\r", "", StringComparison.Ordinal) : "", required.Checked).Normalised();

    private void ShowParts()
    {
        var box = Kind == FormFieldKind.CheckBox;
        ShowPart(width, !box);
        ShowPart(value, !box);
        ShowPart(isChecked, box);
        ShowPart(lines, Kind == FormFieldKind.Text);
        ShowPart(choices, Kind == FormFieldKind.List);
        LabelOf(value).Text = value.AccessibleName = Kind == FormFieldKind.List ? "Chosen at first" : "Text at first";
        Arrange();
        Check();
    }

    private void Check()
    {
        var text = value.Text.Trim();
        status.Text = string.IsNullOrWhiteSpace(name.Text) ? "Type a name for the field."
            : taken.Contains(name.Text.Trim()) ? "Another field has this name."
            : Kind == FormFieldKind.List && Field.ChoiceList.Count == 0 ? "Type the choices."
            : Kind == FormFieldKind.List && text.Length > 0 && Field.Value != text ? "The first choice shown must be in the list."
            : "";
        ok.Enabled = status.Text.Length == 0;
        if (ok.Enabled && Kind != FormFieldKind.CheckBox && !PdfForm.CanShow(Field.Value + Field.Choices)) status.Text = "Some PDF programs cannot show these letters in a field.";
    }
}
