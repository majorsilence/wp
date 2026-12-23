using System.Globalization;
using System.Text;

namespace Majorsilence.WP.Document;

/// <summary>An equation in the text, kept as its source in the notation <see cref="Equation"/> reads.</summary>
/// <param name="Source">The source, such as <c>\frac{a}{b}</c>.</param>
/// <param name="Display">Whether it is drawn large, with limits above and below, rather than to fit a line of text.</param>
public sealed record EquationData(string Source, bool Display = true)
{
    // The box code it was read from in a WordPerfect 6 file, and what it was drawn like there: see Wp6Format.
    internal Wp6Source? Wp6 { get; init; }
    internal string? DrawnAs { get; init; }
}

/// <summary>An equation drawn as a picture, for formats that cannot hold the equation itself.</summary>
/// <param name="Picture">The picture.</param>
/// <param name="Depth">How far it reaches below the line of text, in points.</param>
public sealed record EquationPicture(PictureData Picture, double Depth);

/// <summary>Draws an equation in a formatting state as a picture, or returns null when it cannot.</summary>
public delegate EquationPicture? EquationDrawer(EquationData equation, TextState state);

/// <summary>How a symbol is spaced and drawn.</summary>
public enum SymbolClass
{
    /// <summary>A letter, number or anything else without space of its own.</summary>
    Ordinary,
    /// <summary>An operator between two things, such as +.</summary>
    Binary,
    /// <summary>A relation, such as =.</summary>
    Relation,
    /// <summary>An opening bracket.</summary>
    Open,
    /// <summary>A closing bracket.</summary>
    Close,
    /// <summary>A comma or semicolon.</summary>
    Punctuation,
    /// <summary>A named function, such as sin.</summary>
    Function,
    /// <summary>A named function with limits below it, such as lim.</summary>
    LimitFunction,
    /// <summary>A large operator with limits, such as a sum.</summary>
    Large,
    /// <summary>An integral sign.</summary>
    Integral,
}

/// <summary>The style of a symbol.</summary>
public enum SymbolStyle
{
    /// <summary>Upright.</summary>
    Upright,
    /// <summary>Slanted, as variables are.</summary>
    Italic,
    /// <summary>Bold.</summary>
    Bold,
}

/// <summary>How the columns of a matrix are lined up.</summary>
public enum MatrixAlignment
{
    /// <summary>Centred.</summary>
    Center,
    /// <summary>At the left, as cases are.</summary>
    Left,
    /// <summary>Right and left in turn, so that lines meet at a relation.</summary>
    Relations,
}

/// <summary>A part of an equation.</summary>
public abstract record EquationNode;

/// <summary>Parts side by side.</summary>
public sealed record EquationRow(IReadOnlyList<EquationNode> Items) : EquationNode;

/// <summary>A symbol, number, name or piece of text.</summary>
public sealed record EquationSymbol(string Text, SymbolClass Class = SymbolClass.Ordinary, SymbolStyle Style = SymbolStyle.Upright) : EquationNode;

/// <summary>A space, in ems.</summary>
public sealed record EquationSpace(double Width) : EquationNode;

/// <summary>One thing over another, with or without a line between them.</summary>
public sealed record EquationFraction(EquationNode Top, EquationNode Bottom, bool Line = true) : EquationNode;

/// <summary>A root; the index is null for a square root.</summary>
public sealed record EquationRoot(EquationNode Body, EquationNode? Index) : EquationNode;

/// <summary>Something with a subscript, a superscript or both. Large operators may have them below and above.</summary>
public sealed record EquationScripts(EquationNode Base, EquationNode? Lower, EquationNode? Upper) : EquationNode;

/// <summary>Something between brackets as tall as it is; an empty bracket shows nothing.</summary>
public sealed record EquationFence(string Left, EquationNode Body, string Right) : EquationNode;

/// <summary>Rows and columns.</summary>
public sealed record EquationMatrix(IReadOnlyList<IReadOnlyList<EquationNode>> Rows, MatrixAlignment Alignment = MatrixAlignment.Center) : EquationNode;

/// <summary>Something with a mark over or under it, named as in the source: hat, bar, vec, dot, ddot, tilde, overline or underline.</summary>
public sealed record EquationAccent(EquationNode Body, string Name) : EquationNode;

/// <summary>
/// Reads and writes the notation equations are typed in: a small part of LaTeX's, such as <c>x = \frac{-b \pm \sqrt{b^2-4ac}}{2a}</c>.
/// </summary>
public static class Equation
{
    // How deep the elements of a file are followed, and how deep the notation is, where one such element can take three steps.
    internal const int MaxDepth = 40;
    private const int MaxSteps = 4 * MaxDepth;

    private static readonly Dictionary<string, (string Text, SymbolClass Class)> Named = Table();
    private static readonly Dictionary<string, (string Name, SymbolClass Class)> ByText = Reverse();

    internal static readonly (string Name, double Width)[] Spaces = [("!", -0.167), (",", 0.167), (":", 0.222), (" ", 0.25), (";", 0.278), ("quad", 1), ("qquad", 2)];

    private static readonly string[] Accents = ["hat", "bar", "vec", "dot", "ddot", "tilde", "overline", "underline"];

    private static Dictionary<string, (string, SymbolClass)> Table()
    {
        var table = new Dictionary<string, (string, SymbolClass)>(StringComparer.Ordinal);
        void Add(SymbolClass kind, string list)
        {
            foreach (var pair in list.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var at = pair.IndexOf(':', StringComparison.Ordinal);
                table[at < 0 ? pair : pair[..at]] = (at < 0 ? pair : pair[(at + 1)..], kind);
            }
        }

        Add(SymbolClass.Ordinary, "alpha:α beta:β gamma:γ delta:δ epsilon:ε varepsilon:ε zeta:ζ eta:η theta:θ vartheta:ϑ iota:ι kappa:κ lambda:λ mu:μ nu:ν xi:ξ pi:π rho:ρ sigma:σ varsigma:ς tau:τ upsilon:υ phi:φ varphi:φ chi:χ psi:ψ omega:ω "
            + "Gamma:Γ Delta:Δ Theta:Θ Lambda:Λ Xi:Ξ Pi:Π Sigma:Σ Upsilon:Υ Phi:Φ Psi:Ψ Omega:Ω infty:∞ partial:∂ nabla:∇ emptyset:∅ forall:∀ exists:∃ neg:¬ hbar:ℏ ell:ℓ Re:ℜ Im:ℑ aleph:ℵ angle:∠ degree:° prime:′ ldots:… dots:… cdots:⋯ vdots:⋮ ddots:⋱ backslash:\\ |:‖");
        Add(SymbolClass.Binary, "pm:± mp:∓ times:× div:÷ cdot:⋅ ast:∗ circ:∘ bullet:• cap:∩ cup:∪ setminus:∖ wedge:∧ land:∧ vee:∨ lor:∨ oplus:⊕ otimes:⊗ dagger:†");
        Add(SymbolClass.Relation, "leq:≤ le:≤ geq:≥ ge:≥ neq:≠ ne:≠ approx:≈ equiv:≡ sim:∼ simeq:≃ cong:≅ propto:∝ ll:≪ gg:≫ in:∈ notin:∉ ni:∋ subset:⊂ supset:⊃ subseteq:⊆ supseteq:⊇ perp:⊥ parallel:∥ mid:∣ "
            + "to:→ rightarrow:→ leftarrow:← gets:← leftrightarrow:↔ Rightarrow:⇒ implies:⇒ Leftarrow:⇐ Leftrightarrow:⇔ iff:⇔ mapsto:↦ uparrow:↑ downarrow:↓");
        Add(SymbolClass.Open, "{:{ langle:⟨ lfloor:⌊ lceil:⌈");
        Add(SymbolClass.Close, "}:} rangle:⟩ rfloor:⌋ rceil:⌉");
        Add(SymbolClass.Large, "sum:∑ prod:∏ coprod:∐ bigcup:⋃ bigcap:⋂ bigoplus:⨁ bigotimes:⨂");
        Add(SymbolClass.Integral, "int:∫ iint:∬ iiint:∭ oint:∮");
        Add(SymbolClass.Function, "sin cos tan cot sec csc arcsin arccos arctan sinh cosh tanh coth log ln lg exp deg dim ker hom arg");
        Add(SymbolClass.LimitFunction, "lim limsup liminf max min sup inf det gcd Pr");
        Add(SymbolClass.Ordinary, "#:# $:$ %:% &:& _:_");
        return table;
    }

    private static Dictionary<string, (string, SymbolClass)> Reverse()
    {
        var result = new Dictionary<string, (string, SymbolClass)>(StringComparer.Ordinal);
        foreach (var (name, (text, kind)) in Named) result.TryAdd(text, (name, kind));
        return result;
    }

    /// <summary>Gets the symbol for a character or function name.</summary>
    internal static EquationSymbol Symbol(string text)
    {
        if (text.Length == 1)
        {
            var c = text[0];
            if (char.IsAsciiLetter(c)) return new EquationSymbol(text, Style: SymbolStyle.Italic);
            switch (c)
            {
                case '-' or '\u2212': return new EquationSymbol("\u2212", SymbolClass.Binary);
                case '+': return new EquationSymbol(text, SymbolClass.Binary);
                case '*': return new EquationSymbol("\u2217", SymbolClass.Binary);
                case '=' or '<' or '>' or ':': return new EquationSymbol(text, SymbolClass.Relation);
                case '(' or '[': return new EquationSymbol(text, SymbolClass.Open);
                case ')' or ']' or '!' or '?': return new EquationSymbol(text, SymbolClass.Close);
                case ',' or ';': return new EquationSymbol(text, SymbolClass.Punctuation);
                case '\'': return new EquationSymbol("\u2032");
            }
        }

        var kind = ByText.TryGetValue(text, out var known) ? known.Class : SymbolClass.Ordinary;
        return new EquationSymbol(text, kind, text.Length == 1 && text[0] is >= '\u03b1' and <= '\u03d5' ? SymbolStyle.Italic : SymbolStyle.Upright);
    }

    /// <summary>
    /// Reads an equation. It always gives one: what cannot be read is shown as it stands, and Error then says what is wrong first.
    /// </summary>
    public static (EquationNode Root, string? Error) Parse(string source)
    {
        var parser = new Parser(source);
        var root = parser.All();
        return (root, parser.Error);
    }

    /// <summary>Gets the text in an equation, without its structure.</summary>
    public static string PlainText(EquationNode node) => node switch
    {
        EquationSymbol s => s.Text,
        EquationSpace { Width: > 0 } => " ",
        EquationRow r => string.Concat(r.Items.Select(PlainText)),
        EquationFraction f => PlainText(f.Top) + " " + PlainText(f.Bottom),
        EquationRoot r => (r.Index is null ? "" : PlainText(r.Index) + " ") + PlainText(r.Body),
        EquationScripts s => PlainText(s.Base) + (s.Lower is null ? "" : PlainText(s.Lower)) + (s.Upper is null ? "" : PlainText(s.Upper)),
        EquationFence f => f.Left + PlainText(f.Body) + f.Right,
        EquationMatrix m => string.Join(' ', m.Rows.SelectMany(r => r).Select(PlainText)),
        EquationAccent a => PlainText(a.Body),
        _ => "",
    };

    /// <summary>Gets source on one line, without space around it.</summary>
    public static string Tidy(string source)
    {
        var line = string.Concat(source.Select(c => char.IsControl(c) ? ' ' : c)).TrimStart();
        var end = line.TrimEnd();
        // A backslash and a space at the end are a command: an odd number of backslashes needs its space.
        var slashes = end.Length - end.TrimEnd('\\').Length;
        return slashes % 2 == 1 && line.Length > end.Length ? end + " " : end;
    }

    /// <summary>Writes an equation in the notation <see cref="Parse"/> reads.</summary>
    public static string ToSource(EquationNode node)
    {
        var sb = new StringBuilder();
        Write(sb, node);
        return Tidy(sb.ToString());
    }

    private static void Write(StringBuilder sb, EquationNode node)
    {
        void Group(EquationNode part) { sb.Append('{'); Write(sb, part); sb.Append('}'); }
        void Rows(EquationMatrix m)
        {
            for (var r = 0; r < m.Rows.Count; r++)
            {
                if (r > 0) sb.Append(@" \\ ");
                for (var c = 0; c < m.Rows[r].Count; c++) { if (c > 0) sb.Append(" & "); Write(sb, m.Rows[r][c]); }
            }
        }

        switch (node)
        {
            case EquationRow row:
                // A row within a row must stay one thing only where scripts are concerned, and those group their base.
                foreach (var item in row.Items) Write(sb, item);
                break;
            case EquationSymbol s: WriteSymbol(sb, s); break;
            case EquationSpace space:
                sb.Append('\\').Append(Spaces.MinBy(x => Math.Abs(x.Width - space.Width)).Name).Append(space.Width >= 0.5 ? " " : "");
                break;
            case EquationFraction f:
                sb.Append(f.Line ? @"\frac" : @"\atop");
                Group(f.Top);
                Group(f.Bottom);
                break;
            case EquationRoot r:
                sb.Append(@"\sqrt");
                // Braces keep a ] in the index from ending it.
                if (r.Index is not null) { sb.Append('['); Group(r.Index); sb.Append(']'); }
                Group(r.Body);
                break;
            case EquationScripts s:
                if (s.Base is EquationSymbol or EquationFence or EquationRoot or EquationAccent) Write(sb, s.Base);
                else Group(s.Base);
                if (s.Lower is not null) { sb.Append('_'); Group(s.Lower); }
                if (s.Upper is not null) { sb.Append('^'); Group(s.Upper); }
                break;
            case EquationFence { Left: "{", Right: "", Body: EquationMatrix { Alignment: MatrixAlignment.Left } cases }:
                sb.Append(@"\begin{cases}");
                Rows(cases);
                sb.Append(@"\end{cases}");
                break;
            case EquationFence f:
                sb.Append(@"\left").Append(Bracket(f.Left)).Append(' ');
                Write(sb, f.Body);
                sb.Append(@"\right").Append(Bracket(f.Right)).Append(' ');
                break;
            case EquationMatrix m:
                var name = m.Alignment == MatrixAlignment.Relations ? "aligned" : "matrix";
                sb.Append(@"\begin{").Append(name).Append('}');
                Rows(m);
                sb.Append(@"\end{").Append(name).Append('}');
                break;
            case EquationAccent a:
                sb.Append('\\').Append(a.Name);
                Group(a.Body);
                break;
        }
    }

    private static string Bracket(string text) => text.Length == 0 ? "." : text is "(" or ")" or "[" or "]" or "|" or "/" ? text : ByText.TryGetValue(text, out var known) ? "\\" + known.Name : text;

    private static void WriteSymbol(StringBuilder sb, EquationSymbol s)
    {
        if (s.Style == SymbolStyle.Bold)
        {
            sb.Append(@"\mathbf{");
            WriteSymbol(sb, s with { Style = Symbol(s.Text).Style });
            sb.Append('}');
        }
        else if (s.Text == "\u2212") sb.Append('-');
        else if (s.Text.Length > 0 && s.Text.All(c => char.IsAsciiDigit(c) || c == '.'))
        {
            // A number after a number would run into it.
            if (sb.Length > 0 && (char.IsAsciiDigit(sb[^1]) || sb[^1] == '.')) sb.Append("{}");
            sb.Append(s.Text);
        }
        else if (s.Text.Length == 1 && char.IsAsciiLetter(s.Text[0]) && s.Style == SymbolStyle.Italic) sb.Append(s.Text);
        else if (ByText.TryGetValue(s.Text, out var known)) sb.Append('\\').Append(known.Name).Append(char.IsAsciiLetter(known.Name[^1]) ? " " : "");
        else if (new StringInfo(s.Text).LengthInTextElements == 1 && !char.IsAsciiLetter(s.Text[0]) && s.Text[0] is not ('~' or '^') && !char.IsWhiteSpace(s.Text[0])) sb.Append(s.Text);
        else
        {
            sb.Append(@"\text{");
            foreach (var c in s.Text) sb.Append(c is '{' or '}' or '\\' ? "\\" : "").Append(c);
            sb.Append('}');
        }
    }

    private sealed class Parser(string s)
    {
        private int i;
        private int depth;

        public string? Error { get; private set; }

        private void Fail(string message) => Error ??= message;

        public EquationNode All()
        {
            var parts = new List<EquationNode>();
            while (true)
            {
                parts.Add(Rows(MatrixAlignment.Relations) is { Rows: [[var only]] } ? only : lastRows!);
                if (i >= s.Length) break;
                var from = i;
                if (s[i] == '\\') Name(); else i++;
                var stray = s[from..i];
                Fail("There is a " + stray + " without its beginning.");
                parts.Add(new EquationSymbol(stray));
            }

            return Join(parts);
        }

        private EquationMatrix? lastRows;

        private EquationMatrix Rows(MatrixAlignment alignment)
        {
            var rows = new List<IReadOnlyList<EquationNode>>();
            var row = new List<EquationNode>();
            while (true)
            {
                row.Add(Row());
                if (i < s.Length && s[i] == '&') { i++; continue; }
                rows.Add(row);
                if (Next() != @"\\") break;
                i += 2;
                row = [];
            }

            if (rows.Count > 1 && rows[^1] is [EquationRow { Items.Count: 0 }]) rows.RemoveAt(rows.Count - 1);
            return lastRows = new EquationMatrix(rows, alignment);
        }

        private void Skip()
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
        }

        // The command at this place, not read yet, or nothing.
        private string Next()
        {
            if (i >= s.Length || s[i] != '\\') return "";
            var j = i + 1;
            while (j < s.Length && char.IsAsciiLetter(s[j])) j++;
            if (j == i + 1 && j < s.Length) j++;
            return s[i..j];
        }

        private string Name()
        {
            var name = Next();
            i += name.Length;
            return name.Length > 0 ? name[1..] : "";
        }

        private static EquationNode Join(List<EquationNode> items) => items.Count == 1 ? items[0] : new EquationRow(items);

        private EquationNode Row(bool bracket = false)
        {
            var items = new List<EquationNode>();
            if (TooDeep()) return Join(items);

            depth++;
            while (true)
            {
                Skip();
                if (i >= s.Length || s[i] is '}' or '&' || (bracket && s[i] == ']') || Next() is @"\\" or @"\right" or @"\end") break;
                if (Atom(false) is { } atom) items.Add(Scripts(atom));
            }

            depth--;
            return Join(items);
        }

        private EquationNode Scripts(EquationNode body)
        {
            EquationNode? lower = null, upper = null;
            while (true)
            {
                Skip();
                if (i >= s.Length) break;
                if (s[i] == '\'')
                {
                    var primes = new List<EquationNode>();
                    while (i < s.Length && s[i] == '\'') { primes.Add(new EquationSymbol("\u2032")); i++; }
                    upper = upper is null ? Join(primes) : Join([upper, .. primes]);
                    continue;
                }

                if (s[i] is not ('^' or '_')) break;
                var up = s[i++] == '^';
                var script = Argument();
                if (up && upper is not null && PlainText(upper).Trim('\u2032').Length == 0) script = Join([upper, script]);
                else if ((up ? upper : lower) is not null) Fail(up ? "There are two superscripts on one thing: use braces." : "There are two subscripts on one thing: use braces.");
                if (up) upper = script; else lower = script;
            }

            return lower is null && upper is null ? body : new EquationScripts(body, lower, upper);
        }

        private EquationNode Argument()
        {
            Skip();
            if (i < s.Length && s[i] is not ('}' or '&' or '^' or '_') && Next() is not (@"\\" or @"\right" or @"\end"))
                return Atom(true) ?? new EquationRow([]);
            Fail("Something is missing at the end of " + s[Math.Max(0, i - 12)..i].Trim() + ".");
            return new EquationRow([]);
        }

        private bool TooDeep()
        {
            if (depth < MaxSteps) return false;
            Fail("The equation is nested too deeply.");
            i = s.Length;
            return true;
        }

        private EquationNode? Atom(bool single)
        {
            if (TooDeep()) return null;
            depth++;
            var atom = ReadAtom(single);
            depth--;
            return atom;
        }

        private EquationNode? ReadAtom(bool single)
        {
            var c = s[i];
            if (c == '\\') return Command();
            if (c is '^' or '_') return new EquationRow([]);   // scripts on nothing
            i++;
            if (c == '{')
            {
                var body = Row();
                if (i < s.Length && s[i] == '}') i++;
                else Fail("A } is missing.");
                return body;
            }

            if (c == '~') return new EquationSpace(0.25);
            if (char.IsAsciiDigit(c))
            {
                var from = i - 1;
                while (!single && i < s.Length && (char.IsAsciiDigit(s[i]) || (s[i] == '.' && i + 1 < s.Length && char.IsAsciiDigit(s[i + 1])))) i++;
                return new EquationSymbol(s[from..i]);
            }

            if (char.IsHighSurrogate(c) && i < s.Length && char.IsLowSurrogate(s[i])) return Symbol(s.Substring(i++ - 1, 2));
            return Symbol(c.ToString());
        }

        private EquationNode? Command()
        {
            var name = Name();
            switch (name)
            {
                case "": Fail(@"There is nothing after the \."); return new EquationSymbol("\\");
                case "frac" or "dfrac" or "tfrac": { var top = Argument(); return new EquationFraction(top, Argument()); }
                case "atop": { var top = Argument(); return new EquationFraction(top, Argument(), false); }
                case "binom": { var top = Argument(); return new EquationFence("(", new EquationFraction(top, Argument(), false), ")"); }
                case "sqrt":
                {
                    EquationNode? index = null;
                    Skip();
                    if (i < s.Length && s[i] == '[')
                    {
                        i++;
                        index = Row(true);
                        if (i < s.Length && s[i] == ']') i++;
                        else Fail("A ] is missing.");
                    }

                    return new EquationRoot(Argument(), index);
                }
                case "text" or "textrm" or "mbox": return new EquationSymbol(Raw());
                case "mathrm" or "operatorname": return Restyle(Argument(), SymbolStyle.Upright);
                case "mathbf" or "boldsymbol" or "bm": return Restyle(Argument(), SymbolStyle.Bold);
                case "limits" or "nolimits" or "displaystyle" or "textstyle": return null;
                case "widehat": return new EquationAccent(Argument(), "hat");
                case "widetilde": return new EquationAccent(Argument(), "tilde");
                case "left": return Fence();
                case "begin": return Environment();
            }

            if (Array.IndexOf(Accents, name) >= 0) return new EquationAccent(Argument(), name);
            foreach (var (space, width) in Spaces) if (space == name) return new EquationSpace(width);
            if (Named.TryGetValue(name, out var known)) return known.Text == name ? new EquationSymbol(name, known.Class) : Symbol(known.Text) with { Class = known.Class };
            Fail("\\" + name + " is not known.");
            return new EquationSymbol("\\" + name);
        }

        private string Raw()
        {
            Skip();
            if (i >= s.Length || s[i] != '{') { Fail("Text needs braces: \\text{...}."); return ""; }
            var sb = new StringBuilder();
            for (i++; i < s.Length && s[i] != '}'; i++)
            {
                if (s[i] == '\\' && i + 1 < s.Length) i++;
                sb.Append(char.IsControl(s[i]) ? ' ' : s[i]);
            }

            if (i < s.Length) i++;
            else Fail("A } is missing.");
            return sb.ToString();
        }

        private static EquationNode Restyle(EquationNode node, SymbolStyle style)
        {
            // Letters side by side are one name.
            if (style == SymbolStyle.Upright && node is EquationRow row && row.Items.Count > 0 && row.Items.All(x => x is EquationSymbol { Class: SymbolClass.Ordinary }))
                return new EquationSymbol(PlainText(row));
            return node switch
            {
                EquationSymbol s => s with { Style = style },
                EquationRow r => new EquationRow([.. r.Items.Select(x => Restyle(x, style))]),
                EquationScripts x => new EquationScripts(Restyle(x.Base, style), x.Lower, x.Upper),
                EquationAccent a => new EquationAccent(Restyle(a.Body, style), a.Name),
                _ => node,
            };
        }

        private string Delimiter()
        {
            Skip();
            if (i >= s.Length) { Fail(@"A bracket is missing after \left or \right."); return ""; }
            if (s[i] == '\\')
            {
                var name = Name();
                if (Named.TryGetValue(name, out var known)) return known.Text;
                Fail("\\" + name + " is not a bracket.");
                return "";
            }

            var c = s[i++];
            if ("()[]|/.".Contains(c, StringComparison.Ordinal) || ByText.ContainsKey(c.ToString())) return c == '.' ? "" : c.ToString();
            Fail(c + " is not a bracket.");
            return "";
        }

        private EquationFence Fence()
        {
            var left = Delimiter();
            var body = Row();
            if (Next() == @"\right") { Name(); return new EquationFence(left, body, Delimiter()); }
            Fail(@"A \left has no \right.");
            return new EquationFence(left, body, "");
        }

        private EquationNode Environment()
        {
            var name = Raw();
            var alignment = name switch { "cases" => MatrixAlignment.Left, "aligned" or "align" or "align*" or "split" => MatrixAlignment.Relations, _ => MatrixAlignment.Center };
            var rows = Rows(alignment);
            if (Next() == @"\end")
            {
                Name();
                if (Raw() != name) Fail(@"\begin{" + name + "} ends with another name.");
            }
            else Fail(@"\begin{" + name + @"} has no \end.");

            switch (name)
            {
                case "matrix" or "aligned" or "align" or "align*" or "split": return rows;
                case "pmatrix": return new EquationFence("(", rows, ")");
                case "bmatrix": return new EquationFence("[", rows, "]");
                case "Bmatrix": return new EquationFence("{", rows, "}");
                case "vmatrix": return new EquationFence("|", rows, "|");
                case "Vmatrix": return new EquationFence("‖", rows, "‖");
                case "cases": return new EquationFence("{", rows, "");
                default: Fail(name + @" is not known after \begin."); return rows;
            }
        }
    }
}
