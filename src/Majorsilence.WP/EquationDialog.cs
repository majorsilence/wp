using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Majorsilence.WP.Layout;

namespace Majorsilence.WP;

/// <summary>Asks for an equation, typed in a notation like LaTeX's, and shows what it looks like.</summary>
internal sealed class EquationDialog : Form
{
    private static readonly (string Name, string Text)[] Templates =
    [
        ("Fraction", @"\frac{a}{b}"), ("Power", "x^{2}"), ("Subscript", "x_{1}"), ("Square root", @"\sqrt{x}"), ("Root", @"\sqrt[3]{x}"), ("Sum", @"\sum_{i=1}^{n} "), ("Integral", @"\int_{a}^{b} "),
        ("Limit", @"\lim_{x \to 0} "), ("Brackets", @"\left( x \right)"), ("Matrix", @"\begin{pmatrix} a & b \\ c & d \end{pmatrix}"), ("Cases", @"\begin{cases} a & x > 0 \\ b & x \le 0 \end{cases}"),
        ("Lines at =", @"\begin{aligned} a &= b \\ &= c \end{aligned}"), ("Words", @"\text{ if }"), ("Greek letters", @"\alpha \beta \gamma \delta \theta \lambda \mu \pi \sigma \phi \omega \Delta \Sigma \Omega "),
        ("Signs", @"\pm \times \cdot \le \ge \ne \approx \in \to \infty \partial \nabla "),
    ];

    private readonly TextBox source = new() { Left = 12, Top = 42, Width = 476, Height = 90, Multiline = true };
    private readonly ComboBox templates = new() { Left = 90, Top = 10, Width = 170, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly CheckBox display = new() { Left = 280, Top = 11, Width = 208, Text = "Large (on a line of its own)" };
    private readonly Preview preview = new() { Left = 12, Top = 140, Width = 476, Height = 150 };
    private readonly Label status = new() { Left = 12, Top = 298, Width = 300, Height = 36 };
    private readonly Button ok = new() { Text = "OK", Left = 330, Top = 300, Width = 74, DialogResult = DialogResult.OK };

    public EquationDialog(EquationData? equation, TextState state)
    {
        Text = equation is null ? "Insert Equation" : "Edit Equation";
        Width = 514;
        Height = 376;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        preview.State = state;
        Controls.Add(new Label { Text = "Insert:", Left = 12, Top = 13, Width = 74 });
        foreach (var (name, _) in Templates) templates.Items.Add(name);
        Controls.Add(templates);
        Controls.Add(display);
        Controls.Add(source);
        Controls.Add(preview);
        Controls.Add(status);
        var cancel = new Button { Text = "Cancel", Left = 414, Top = 300, Width = 74, DialogResult = DialogResult.Cancel };
        Controls.Add(ok);
        Controls.Add(cancel);
        CancelButton = cancel;
        source.Text = equation?.Source ?? "";
        display.Checked = equation?.Display ?? true;
        source.TextChanged += (_, _) => ShowEquation();
        display.CheckedChanged += (_, _) => ShowEquation();
        templates.SelectedIndexChanged += (_, _) =>
        {
            if (templates.SelectedIndex >= 0) InsertTemplate(templates.SelectedIndex);
        };
        ShowEquation();
    }

    internal TextBox SourceBox => source;

    internal CheckBox DisplayBox => display;

    internal bool CanAccept => ok.Enabled;

    internal string Status => status.Text;

    /// <summary>Gets the equation as typed.</summary>
    public EquationData Equation => new(Document.Equation.Tidy(source.Text), display.Checked);

    internal void InsertTemplate(int index)
    {
        source.SelectedText = Templates[index].Text;
        source.Focus();
    }

    internal static int TemplateCount => Templates.Length;

    private void ShowEquation()
    {
        var error = Document.Equation.Parse(source.Text).Error;
        var empty = string.IsNullOrWhiteSpace(source.Text);
        ok.Enabled = error is null && !empty;
        status.Text = error ?? (empty ? @"Type an equation, such as x^2 + \sqrt{y}" : "");
        preview.Equation = Equation;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) preview.Dispose();
        base.Dispose(disposing);
    }

    private sealed class Preview : Control
    {
        private readonly FormsTextMeasurer measurer = new();
        private EquationData? equation;

        public TextState State { get; set; } = new();

        public EquationData? Equation
        {
            get => equation;
            set { equation = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            using (var paper = new Majorsilence.Forms.Drawing.SolidBrush(Color.White)) g.FillRectangle(paper, 0, 0, Width, Height);
            using (var edge = new Majorsilence.Forms.Drawing.Pen(Color.Gray, 1)) g.DrawRectangle(edge, 0, 0, Width - 1, Height - 1);
            if (equation is null) return;
            var box = EquationLayout.Create(equation, new FontSpec(State.FontName, 16, State.Has(Attr.Bold), false), measurer);
            if (box.Width <= 0) return;
            const double most = 96 / 72.0;
            var scale = Math.Min(most, Math.Min((Width - 20) / box.Width, (Height - 16) / Math.Max(box.Ascent + box.Descent, 1)));
            EquationPainter.Draw(g, box, (Width - box.Width * scale) / 2, (Height + (box.Ascent - box.Descent) * scale) / 2, scale, Color.Black);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) measurer.Dispose();
            base.Dispose(disposing);
        }
    }
}
