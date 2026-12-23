using Majorsilence.WP.Document;

namespace Majorsilence.WP.Layout;

/// <summary>A piece of text in an equation. Y is its baseline, down from the equation's own.</summary>
public readonly record struct EquationText(string Text, double X, double Y, FontSpec Font);

/// <summary>A line through points, in an equation.</summary>
public readonly record struct EquationStroke(IReadOnlyList<(double X, double Y)> Points, double Thickness);

/// <summary>An equation laid out, in points from the left end of its baseline (down is positive).</summary>
public sealed record EquationBox(double Width, double Ascent, double Descent, IReadOnlyList<EquationText> Texts, IReadOnlyList<EquationStroke> Strokes);

/// <summary>Lays equations out. Roots and tall brackets are drawn as lines, so any font will do.</summary>
public static class EquationLayout
{
    private const double Axis = 0.26;      // where a fraction's line is, above the baseline, in ems
    private const double Thin = 0.045;     // the thickness of lines, in ems

    // Sizes of an equation's parts.
    private const int Large = 0, Normal = 1, Script = 2, Small = 3;

    /// <summary>Lays out an equation in a font.</summary>
    public static EquationBox Create(EquationData equation, FontSpec font, ITextMeasurer measurer)
    {
        var box = new Builder(font, measurer).Node(Equation.Parse(equation.Source).Root, equation.Display ? Large : Normal);
        return new EquationBox(box.Width, box.Ascent, box.Descent, box.Texts, box.Strokes);
    }

    private sealed class Box
    {
        public double Width, Ascent, Descent;
        public readonly List<EquationText> Texts = [];
        public readonly List<EquationStroke> Strokes = [];

        public Box Add(Box part, double x, double y)
        {
            foreach (var t in part.Texts) Texts.Add(t with { X = t.X + x, Y = t.Y + y });
            foreach (var s in part.Strokes) Strokes.Add(s with { Points = [.. s.Points.Select(p => (p.X + x, p.Y + y))] });
            Width = Math.Max(Width, x + part.Width);
            Ascent = Math.Max(Ascent, part.Ascent - y);
            Descent = Math.Max(Descent, part.Descent + y);
            return this;
        }

        public void Line(double thickness, params (double, double)[] points) => Strokes.Add(new EquationStroke(points, thickness));
    }

    private sealed class Builder(FontSpec font, ITextMeasurer measurer)
    {
        private double Em(int level) => font.Size * (level < Script ? 1 : level == Script ? 0.7 : 0.5);

        public Box Node(EquationNode node, int level) => node switch
        {
            EquationRow row => Row(row, level),
            EquationSymbol s => Symbol(s, level),
            EquationSpace space => new Box { Width = space.Width * Em(level) },
            EquationFraction f => Fraction(f, level),
            EquationRoot r => Root(r, level),
            EquationScripts s => Scripts(s, level),
            EquationFence f => Fence(f, level),
            EquationMatrix m => Matrix(m, level),
            EquationAccent a => Accent(a, level),
            _ => new Box(),
        };

        // ---- symbols and rows ------------------------------------------------------------------------------------------

        private Box Text(string text, double size, SymbolStyle style)
        {
            var spec = font with { Size = size, Bold = font.Bold || style == SymbolStyle.Bold, Italic = style == SymbolStyle.Italic };
            var box = new Box { Width = measurer.Width(text, spec) };
            foreach (var c in text)
            {
                var (up, down) = Reach(c);
                box.Ascent = Math.Max(box.Ascent, up * size);
                box.Descent = Math.Max(box.Descent, down * size);
            }

            box.Texts.Add(new EquationText(text, 0, 0, spec));
            return box;
        }

        // About how far a character's ink goes above and below the baseline, in ems: a font only tells the most any does.
        private static (double Up, double Down) Reach(char c) => c switch
        {
            'g' or 'p' or 'q' or 'y' or 'γ' or 'η' or 'μ' or 'ρ' or 'χ' or 'ς' => (0.46, 0.22),
            'j' or 'f' or 'β' or 'ζ' or 'ξ' or 'φ' or 'ψ' or 'Q' => (0.7, 0.22),
            'a' or 'c' or 'e' or 'm' or 'n' or 'o' or 'r' or 's' or 'u' or 'v' or 'w' or 'x' or 'z' or 'α' or 'ε' or 'ι' or 'κ' or 'ν' or 'π' or 'σ' or 'τ' or 'υ' or 'ω' or '∞' => (0.46, 0.01),
            '.' or '…' => (0.1, 0.01),
            ',' or ';' => (0.1, 0.15),
            '+' or '−' or '=' or '<' or '>' or '⋅' or '⋯' or '±' or '×' or '÷' or '∼' or '≈' or '→' or '←' => (0.55, 0.04),
            ' ' or '\u00a0' => (0, 0),
            >= 'A' and <= 'Z' or >= 'b' and <= 't' or >= '0' and <= '9' or >= 'Α' and <= 'Ω' or 'δ' or 'θ' or 'λ' or '′' => (0.69, 0.01),
            _ => (0.72, 0.2),
        };

        private Box Symbol(EquationSymbol s, int level)
        {
            var em = Em(level);
            if (s.Class is not (SymbolClass.Large or SymbolClass.Integral)) return Text(s.Text, em, s.Style);
            // A sum or integral sign: larger, and centred on the line that fractions are on.
            var size = em * (s.Class == SymbolClass.Integral ? level == Large ? 1.9 : 1.3 : level == Large ? 1.5 : 1.1);
            var sign = Text(s.Text, size, SymbolStyle.Upright);
            sign.Ascent = 0.74 * size;
            sign.Descent = 0.22 * size;
            return new Box().Add(sign, 0, 0.26 * size - Axis * em);
        }

        private static SymbolClass ClassOf(EquationNode node) => node switch
        {
            EquationSymbol s => s.Class,
            EquationScripts s => ClassOf(s.Base),
            EquationRow { Items: [var only] } => ClassOf(only),
            _ => SymbolClass.Ordinary,
        };

        private static double Between(SymbolClass left, SymbolClass right)
        {
            static bool Named(SymbolClass c) => c is SymbolClass.Function or SymbolClass.LimitFunction or SymbolClass.Large or SymbolClass.Integral;
            if (left == SymbolClass.Relation || right == SymbolClass.Relation) return left == right ? 0 : 0.278;
            if (left == SymbolClass.Binary || right == SymbolClass.Binary) return 0.222;
            if (left == SymbolClass.Punctuation) return 0.167;
            if (Named(left)) return right is SymbolClass.Open or SymbolClass.Close or SymbolClass.Punctuation ? 0 : 0.167;
            return Named(right) && left != SymbolClass.Open ? 0.167 : 0;
        }

        private Box Row(EquationRow row, int level)
        {
            var box = new Box();
            SymbolClass? before = null;
            for (var i = 0; i < row.Items.Count; i++)
            {
                var node = row.Items[i];
                if (node is EquationSpace space) { box.Width = Math.Max(0, box.Width + space.Width * Em(level)); continue; }
                var kind = ClassOf(node);
                // A minus with nothing before it, or nothing after it, is a sign.
                if (kind == SymbolClass.Binary && (before is null or SymbolClass.Binary or SymbolClass.Relation or SymbolClass.Open or SymbolClass.Punctuation or SymbolClass.Large or SymbolClass.Integral or SymbolClass.Function or SymbolClass.LimitFunction
                    || i == row.Items.Count - 1 || ClassOf(row.Items[i + 1]) is SymbolClass.Relation or SymbolClass.Close or SymbolClass.Punctuation)) kind = SymbolClass.Ordinary;
                if (before is { } b && level < Script) box.Width += Between(b, kind) * Em(level);
                box.Add(Node(node, level), box.Width, 0);
                before = kind;
            }

            return box;
        }

        // ---- fractions, roots and scripts --------------------------------------------------------------------------------

        private Box Fraction(EquationFraction f, int level)
        {
            var em = Em(level);
            var inner = Math.Min(level + 1, Small);
            var (top, bottom) = (Node(f.Top, inner), Node(f.Bottom, inner));
            var gap = (level == Large ? 0.16 : 0.09) * em;
            var pad = 0.08 * em;
            var width = Math.Max(top.Width, bottom.Width) + 2 * pad;
            var box = new Box { Width = width + 2 * pad };
            // Even empty or low parts keep the line where it is.
            box.Add(top, pad + (width - top.Width) / 2, -(Axis * em + gap + top.Descent));
            box.Add(bottom, pad + (width - bottom.Width) / 2, -Axis * em + gap + Math.Max(bottom.Ascent, 0.3 * Em(inner)));
            box.Width = width + 2 * pad;
            if (f.Line) box.Line(Thin * em, (pad, -Axis * em), (pad + width, -Axis * em));
            return box;
        }

        private Box Root(EquationRoot r, int level)
        {
            var em = Em(level);
            var body = Node(r.Body, level);
            var up = Math.Max(body.Ascent, 0.5 * em) + (level == Large ? 0.16 : 0.1) * em;
            var down = body.Descent + 0.04 * em;
            var box = new Box();
            var x = 0.0;
            if (r.Index is not null)
            {
                var index = Node(r.Index, Small);
                box.Add(index, 0, down - Math.Min(0.62 * (up + down), 0.62 * em + 0.3 * (up + down)) - index.Descent);
                x = Math.Max(0, index.Width - 0.2 * em);
            }

            var hook = down - Math.Min(0.5 * (up + down), 0.45 * em);
            box.Line(Thin * em, (x, hook + 0.05 * em), (x + 0.1 * em, hook), (x + 0.25 * em, down), (x + 0.45 * em, -up), (x + 0.52 * em + body.Width, -up));
            box.Add(body, x + 0.49 * em, 0);
            box.Width += 0.08 * em;
            box.Ascent = Math.Max(box.Ascent, up + Thin * em);
            box.Descent = Math.Max(box.Descent, down);
            return box;
        }

        private Box Scripts(EquationScripts s, int level)
        {
            var em = Em(level);
            var body = Node(s.Base, level);
            var inner = level < Script ? Script : Small;
            var upper = s.Upper is null ? null : Node(s.Upper, inner);
            var lower = s.Lower is null ? null : Node(s.Lower, inner);
            var box = new Box();
            var kind = ClassOf(s.Base);
            if (level == Large && kind is SymbolClass.Large or SymbolClass.LimitFunction)
            {
                var width = Math.Max(body.Width, Math.Max(upper?.Width ?? 0, lower?.Width ?? 0));
                box.Add(body, (width - body.Width) / 2, 0);
                if (upper is not null) box.Add(upper, (width - upper.Width) / 2, -(body.Ascent + 0.12 * em + upper.Descent));
                if (lower is not null) box.Add(lower, (width - lower.Width) / 2, body.Descent + 0.12 * em + lower.Ascent);
                return box;
            }

            box.Add(body, 0, 0);
            var up = Math.Max(0.4 * em, body.Ascent - 0.3 * em);
            var down = Math.Max(0.17 * em, body.Descent + (body.Descent > 0.3 * em ? 0 : 0.1 * em));
            if (upper is not null && lower is not null)
                down = Math.Max(down, lower.Ascent - (up - upper.Descent) + 0.1 * em);
            // A slanted letter leans into its superscript, and an integral sign away from its lower limit.
            var lean = s.Base is EquationSymbol { Style: SymbolStyle.Italic } ? 0.06 * em : kind == SymbolClass.Integral ? 0.1 * em : 0.02 * em;
            if (upper is not null) box.Add(upper, body.Width + lean, -up);
            if (lower is not null) box.Add(lower, body.Width - (kind == SymbolClass.Integral ? 0.12 * em : 0), down);
            box.Width += 0.04 * em;
            return box;
        }

        // ---- brackets, matrices and marks --------------------------------------------------------------------------------

        private Box Fence(EquationFence f, int level)
        {
            var em = Em(level);
            var body = Node(f.Body, level);
            var half = Math.Max(body.Ascent - Axis * em, body.Descent + Axis * em);
            var box = new Box();
            box.Add(Bracket(f.Left, half, level), 0, 0);
            box.Add(body, box.Width, 0);
            return box.Add(Bracket(f.Right, half, level), box.Width, 0);
        }

        private static (double, double)[] Curve(params (double X, double Y)[] p)
        {
            // Bezier curves of three control points, one after another, as short lines.
            var points = new List<(double, double)> { p[0] };
            for (var k = 0; k + 2 < p.Length; k += 2)
                for (var i = 1; i <= 12; i++)
                {
                    var t = i / 12.0;
                    double At(double a, double b, double c) => (1 - t) * (1 - t) * a + 2 * t * (1 - t) * b + t * t * c;
                    points.Add((At(p[k].X, p[k + 1].X, p[k + 2].X), At(p[k].Y, p[k + 1].Y, p[k + 2].Y)));
                }

            return [.. points];
        }

        private Box Bracket(string text, double half, int level)
        {
            var em = Em(level);
            if (text.Length == 0) return new Box { Width = 0.05 * em };
            if (half <= 0.5 * em) return Text(text, em, SymbolStyle.Upright);
            half += 0.06 * em;
            var (top, middle, bottom) = (-Axis * em - half, -Axis * em, -Axis * em + half);
            var box = new Box { Ascent = -top, Descent = bottom };
            var thick = 0.055 * em;
            var w = 0.24 * em;
            var pad = 0.07 * em;
            (double, double)[] Shape(bool right, (double X, double Y)[] points) => [.. points.Select(p => (pad + (right ? w - p.X : p.X), p.Y))];
            void Draw(bool right, params (double X, double Y)[] points) => box.Strokes.Add(new EquationStroke(Shape(right, points), thick));
            switch (text)
            {
                case "(" or ")": Draw(text == ")", Curve((w, top), (0, top + 0.45 * half), (0, middle), (0, bottom - 0.45 * half), (w, bottom))); break;
                case "[" or "]": Draw(text == "]", (w, top), (0, top), (0, bottom), (w, bottom)); break;
                case "⌊" or "⌋": Draw(text == "⌋", (0, top), (0, bottom), (w, bottom)); break;
                case "⌈" or "⌉": Draw(text == "⌉", (w, top), (0, top), (0, bottom)); break;
                case "⟨" or "⟩": Draw(text == "⟩", (w, top), (0, middle), (w, bottom)); break;
                case "{" or "}":
                {
                    w = 0.36 * em;
                    var turn = Math.Min(0.3 * em, half / 2);
                    Draw(text == "}", [.. Curve((w, top), (w / 2, top), (w / 2, top + turn)), .. Curve((w / 2, middle - turn), (w / 2, middle), (0, middle)),
                        .. Curve((0, middle), (w / 2, middle), (w / 2, middle + turn)), .. Curve((w / 2, bottom - turn), (w / 2, bottom), (w, bottom))]);
                    break;
                }
                case "|" or "∣": w = 0.08 * em; Draw(false, (w / 2, top), (w / 2, bottom)); break;
                case "‖" or "∥": w = 0.2 * em; Draw(false, (0, top), (0, bottom)); Draw(false, (w, top), (w, bottom)); break;
                case "/": w = 0.4 * em; Draw(false, (w, top), (0, bottom)); break;
                default: return Text(text, em, SymbolStyle.Upright);
            }

            box.Width = w + 2 * pad;
            return box;
        }

        private Box Matrix(EquationMatrix m, int level)
        {
            var em = Em(level);
            var relations = m.Alignment == MatrixAlignment.Relations;
            var inner = level == Large && !relations ? Normal : level;
            var cells = m.Rows.Select(r => r.Select(c => Node(c, inner)).ToList()).ToList();
            var columns = cells.Max(r => r.Count);
            var widths = Enumerable.Range(0, columns).Select(c => cells.Max(r => c < r.Count ? r[c].Width : 0)).ToArray();
            var box = new Box();
            var y = 0.0;
            for (var r = 0; r < cells.Count; r++)
            {
                y += Math.Max(cells[r].Max(c => c.Ascent), 0.7 * em) + (r > 0 ? 0.25 * em : 0);
                var x = 0.0;
                for (var c = 0; c < cells[r].Count; c++)
                {
                    var room = widths[c] - cells[r][c].Width;
                    box.Add(cells[r][c], x + (m.Alignment == MatrixAlignment.Center ? room / 2 : relations && c % 2 == 0 ? room : 0), y);
                    // The space around the relation that starts the next column.
                    x += widths[c] + (relations && c % 2 == 0 ? 0.278 : 1) * em;
                }

                y += Math.Max(cells[r].Max(c => c.Descent), 0.22 * em);
            }

            var centred = new Box().Add(box, 0, -y / 2 - Axis * em);
            centred.Ascent = Math.Max(centred.Ascent, y / 2 + Axis * em);
            centred.Descent = Math.Max(centred.Descent, y / 2 - Axis * em);
            return centred;
        }

        private Box Accent(EquationAccent a, int level)
        {
            var em = Em(level);
            var body = Node(a.Body, level);
            var box = new Box().Add(body, 0, 0);
            var thick = Thin * em;
            if (a.Name == "underline")
            {
                box.Descent += 0.14 * em;
                box.Line(thick, (0, box.Descent - thick), (body.Width, box.Descent - thick));
                return box;
            }

            var y = -(body.Ascent + 0.1 * em);
            // Marks sit over the middle of the letter, which leans when it is slanted.
            var middle = body.Width / 2 + (a.Body is EquationSymbol { Style: SymbolStyle.Italic } ? 0.06 * em : 0);
            var half = Math.Clamp(body.Width / 2, 0.14 * em, a.Name == "vec" ? body.Width : 0.45 * em);
            switch (a.Name)
            {
                case "overline": box.Line(thick, (0, y), (body.Width, y)); break;
                case "bar": box.Line(thick, (middle - half, y), (middle + half, y)); break;
                case "hat": box.Line(thick, (middle - half, y), (middle, y - 0.13 * em), (middle + half, y)); break;
                case "vec":
                    y -= 0.05 * em;
                    box.Line(thick, (middle - half, y), (middle + half, y));
                    box.Line(thick, (middle + half - 0.11 * em, y - 0.08 * em), (middle + half, y), (middle + half - 0.11 * em, y + 0.08 * em));
                    break;
                case "tilde": box.Strokes.Add(new EquationStroke(Curve((middle - half, y), (middle - half / 2, y - 0.16 * em), (middle, y - 0.05 * em), (middle + half / 2, y + 0.06 * em), (middle + half, y - 0.1 * em)), thick)); break;
                default:
                    foreach (var x in a.Name == "ddot" ? new[] { -0.11 * em, 0.11 * em } : [0]) box.Line(0.11 * em, (middle + x - 0.055 * em, y - 0.03 * em), (middle + x + 0.055 * em, y - 0.03 * em));
                    break;
            }

            box.Ascent = body.Ascent + 0.27 * em;
            return box;
        }
    }
}
