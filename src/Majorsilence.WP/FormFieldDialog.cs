using Majorsilence.Forms;
using Majorsilence.WP.Document;
using Majorsilence.WP.Pdf;

namespace Majorsilence.WP;

/// <summary>Asks for a form field.</summary>
internal sealed class FormFieldDialog : Form
{
    private readonly ComboBox kind = new() { Left = 120, Top = 12, Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox name = new() { Left = 120, Top = 44, Width = 280 };
    private readonly NumericUpDown width = new() { Left = 120, Top = 76, Width = 80, DecimalPlaces = 2, Increment = 0.25m, Minimum = 0.3m, Maximum = 12 };
    private readonly NumericUpDown lines = new() { Left = 320, Top = 76, Width = 80, Minimum = 1, Maximum = 40 };
    private readonly TextBox value = new() { Left = 120, Top = 108, Width = 280, Height = 60, Multiline = true };
    private readonly CheckBox isChecked = new() { Left = 120, Top = 108, Width = 280, Text = "Checked at first" };
    private readonly TextBox choices = new() { Left = 120, Top = 176, Width = 280, Height = 90, Multiline = true };
    private readonly CheckBox required = new() { Left = 120, Top = 274, Width = 280, Text = "Must be filled in" };
    private readonly Label status = new() { Left = 12, Top = 306, Width = 220, Height = 36 };
    private readonly Button ok = new() { Text = "OK", Left = 242, Top = 308, Width = 74, DialogResult = DialogResult.OK };
    private readonly Label widthLabel = new() { Text = "Width (inches):", Left = 12, Top = 79, Width = 104 };
    private readonly Label linesLabel = new() { Text = "Lines:", Left = 250, Top = 79, Width = 66 };
    private readonly Label valueLabel = new() { Text = "Text at first:", Left = 12, Top = 111, Width = 104 };
    private readonly Label choicesLabel = new() { Text = "Choices, one\nto a line:", Left = 12, Top = 179, Width = 104, Height = 36 };
    private readonly IReadOnlySet<string> taken;

    /// <param name="field">The field to change, or null for a new one.</param>
    /// <param name="taken">The names of the other fields.</param>
    public FormFieldDialog(FormFieldData? field, IReadOnlySet<string> taken)
    {
        this.taken = taken;
        Text = field is null ? "Insert Form Field" : "Edit Form Field";
        Width = 426;
        Height = 384;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Controls.Add(new Label { Text = "Kind:", Left = 12, Top = 15, Width = 104 });
        Controls.Add(new Label { Text = "Name:", Left = 12, Top = 47, Width = 104 });
        var cancel = new Button { Text = "Cancel", Left = 326, Top = 308, Width = 74, DialogResult = DialogResult.Cancel };
        Controls.AddRange([kind, name, widthLabel, width, linesLabel, lines, valueLabel, value, isChecked, choicesLabel, choices, required, status, ok, cancel]);
        CancelButton = cancel;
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
        widthLabel.Visible = width.Visible = valueLabel.Visible = value.Visible = !box;
        isChecked.Visible = box;
        linesLabel.Visible = lines.Visible = Kind == FormFieldKind.Text;
        choicesLabel.Visible = choices.Visible = Kind == FormFieldKind.List;
        valueLabel.Text = Kind == FormFieldKind.List ? "Chosen at first:" : "Text at first:";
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
