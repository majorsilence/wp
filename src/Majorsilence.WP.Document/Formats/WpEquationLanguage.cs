using System.Text;

namespace Majorsilence.WP.Document.Formats;

/// <summary>
/// Turns WordPerfect's equation language, such as <c>x = {-b} over {2a}</c>, into the notation the editor's equations are kept in.
/// </summary>
/// <remarks>Alignment and size commands have no counterpart and are dropped.</remarks>
public static class WpEquationLanguage
{
    private const int MaxDepth = 40;

    private static readonly string[] Functions = ["sin", "cos", "tan", "cot", "sec", "csc", "arcsin", "arccos", "arctan", "sinh", "cosh", "tanh", "log", "ln", "exp", "lim", "max", "min", "det"];

    private static readonly string[] Greek = ["alpha", "beta", "gamma", "delta", "epsilon", "zeta", "eta", "theta", "iota", "kappa", "lambda", "mu", "nu", "xi", "pi", "rho", "sigma", "tau", "upsilon", "phi", "chi", "psi", "omega"];

    private static readonly string[] Ignored = ["alignl", "alignc", "alignr", "matform", "phantom", "nroot"];

    private static readonly Dictionary<string, string> Words = new(StringComparer.OrdinalIgnoreCase)
    {
        ["infinity"] = @"\infty", ["inf"] = @"\infty", ["partial"] = @"\partial", ["nabla"] = @"\nabla", ["times"] = @"\times", ["cdot"] = @"\cdot",
        ["divide"] = @"\div", ["approx"] = @"\approx", ["equiv"] = @"\equiv", ["propto"] = @"\propto", ["rarrow"] = @"\rightarrow", ["larrow"] = @"\leftarrow",
        ["sum"] = @"\sum", ["int"] = @"\int", ["prod"] = @"\prod", ["dotsaxis"] = @"\cdots", ["dotslow"] = @"\ldots", ["plusminus"] = @"\pm",
        ["lbrace"] = @"\{", ["rbrace"] = @"\}", ["langle"] = @"\langle", ["rangle"] = @"\rangle",
    };

    private static readonly Dictionary<char, string> Signs = new()
    {
        ['%'] = @"\%", ['$'] = @"\$", ['#'] = @"\#",
    };

    /// <summary>Translates an equation.</summary>
    public static string ToEditor(string source)
    {
        var tokens = Tokens(source);
        var at = 0;
        var parts = new List<string>();
        while (at < tokens.Count)
        {
            parts.Add(Sequence(tokens, ref at, 0));
            if (at < tokens.Count) at++;   // a stray closing brace, & or #
        }

        return string.Join(' ', parts.Where(p => p.Length > 0));
    }

    private static List<string> Tokens(string source)
    {
        var tokens = new List<string>();
        for (var i = 0; i < source.Length; i++)
        {
            var c = source[i];
            if (char.IsWhiteSpace(c)) continue;
            var from = i;
            if (char.IsAsciiLetter(c)) while (i + 1 < source.Length && char.IsAsciiLetter(source[i + 1])) i++;
            else if (char.IsAsciiDigit(c)) while (i + 1 < source.Length && (char.IsAsciiDigit(source[i + 1]) || (source[i + 1] == '.' && i + 2 < source.Length && char.IsAsciiDigit(source[i + 2])))) i++;
            else if (char.IsHighSurrogate(c) && i + 1 < source.Length) i++;

            // A name with digits against it, such as "U4", is one thing: "a over U4" divides by both.
            if (char.IsAsciiLetter(c) && !IsCommand(source[from..(i + 1)]))
                while (i + 1 < source.Length && char.IsAsciiDigit(source[i + 1])) i++;
            tokens.Add(source[from..(i + 1)]);
        }

        return tokens;
    }

    private static readonly string[] Commands = ["over", "left", "right", "sqrt", "from", "to", "sup", "sub", "matrix", "stack", "scalesym", "bold", "func", "roman", "ital", "overline", "bar", "hat", "vec", "tilde", "dot", "underline", .. Functions, .. Greek];

    private static bool IsCommand(string word) => Words.ContainsKey(word) || Commands.Contains(word, StringComparer.OrdinalIgnoreCase);

    private static bool Is(string token, string word) => token.Equals(word, StringComparison.OrdinalIgnoreCase);

    private static bool Ends(string token) => token is "}" or "&" or "#" || Is(token, "right");

    // Terms side by side, up to what ends them. "a over b" joins the terms on either side of it into a fraction.
    private static string Sequence(List<string> tokens, ref int at, int depth)
    {
        var terms = new List<string>();
        while (at < tokens.Count && !Ends(tokens[at]))
        {
            if (Is(tokens[at], "over"))
            {
                at++;
                var bottom = at < tokens.Count && !Ends(tokens[at]) ? Term(tokens, ref at, depth) : "";
                var top = "";
                if (terms.Count > 0)
                {
                    top = terms[^1];
                    terms.RemoveAt(terms.Count - 1);
                }

                terms.Add(@"\frac{" + Bare(top) + "}{" + Bare(bottom) + "}");
                continue;
            }

            var term = Term(tokens, ref at, depth);
            if (term.Length > 0) terms.Add(term);
        }

        return string.Join(' ', terms);
    }

    // A term without the braces that only held it together.
    private static string Bare(string term)
    {
        if (term.Length < 2 || term[0] != '{' || term[^1] != '}') return term;
        var open = 0;
        for (var i = 0; i < term.Length - 1; i++)
        {
            if (term[i] == '\\') i++;
            else if (term[i] == '{') open++;
            else if (term[i] == '}' && --open == 0) return term;
        }

        return term[1..^1];
    }

    // One thing with its subscripts, superscripts and limits.
    private static string Term(List<string> tokens, ref int at, int depth)
    {
        var term = Atom(tokens, ref at, depth);
        bool below = false, above = false;
        while (at < tokens.Count)
        {
            string script;
            if (tokens[at] is "^" or "_") script = tokens[at];
            else if (Is(tokens[at], "sup")) script = "^";
            else if (Is(tokens[at], "sub") || Is(tokens[at], "from")) script = "_";
            else if (Is(tokens[at], "to")) script = "^";
            else break;
            at++;
            var of = at < tokens.Count && !Ends(tokens[at]) ? Atom(tokens, ref at, depth + 1) : "";
            // WordPerfect takes "a_b_c"; the editor wants the first two held together.
            if (script == "_" ? below : above)
            {
                term = "{" + term + "}";
                below = above = false;
            }

            if (script == "_") below = true;
            else above = true;
            term += script + "{" + Bare(of) + "}";
        }

        return term;
    }

    private static string Atom(List<string> tokens, ref int at, int depth)
    {
        var token = tokens[at++];
        if (depth > MaxDepth) return "";
        if (token == "{")
        {
            var body = Sequence(tokens, ref at, depth + 1);
            // What ends a matrix's cells cannot end a group; skip it.
            while (at < tokens.Count && tokens[at] != "}") { at++; body += " " + Sequence(tokens, ref at, depth + 1); }
            if (at < tokens.Count) at++;
            return "{" + body + "}";
        }

        if (token == "~") return @"\ ";
        if (token == "`") return @"\,";
        if (token is "^" or "_")
        {
            at--;
            return "{}";
        }

        if (token.Length == 1) return Signs.TryGetValue(token[0], out var sign) ? sign : token == "\\" ? @"\backslash" : token;
        if (!char.IsAsciiLetter(token[0])) return token;
        if (char.IsAsciiDigit(token[^1])) return "{" + token + "}";

        bool More(List<string> t, int i) => i < t.Count && !Ends(t[i]);
        if (Is(token, "left")) return Fence(tokens, ref at, depth);
        if (Is(token, "sqrt")) return @"\sqrt{" + (More(tokens, at) ? Bare(Term(tokens, ref at, depth + 1)) : "") + "}";
        if (Is(token, "overline") || Is(token, "bar") || Is(token, "hat") || Is(token, "vec") || Is(token, "tilde") || Is(token, "dot") || Is(token, "underline"))
            return "\\" + token.ToLowerInvariant() + "{" + (More(tokens, at) ? Bare(Atom(tokens, ref at, depth + 1)) : "") + "}";
        if (Is(token, "bold") || Is(token, "func") || Is(token, "roman"))
            return (Is(token, "bold") ? @"\mathbf{" : @"\mathrm{") + (More(tokens, at) ? Bare(Atom(tokens, ref at, depth + 1)) : "") + "}";
        if (Is(token, "ital")) return "";
        if (Is(token, "scalesym") || Is(token, "horz") || Is(token, "vert"))
        {
            if (at < tokens.Count && char.IsAsciiDigit(tokens[at][0])) at++;
            return "";
        }

        if ((Is(token, "matrix") || Is(token, "stack")) && at < tokens.Count && tokens[at] == "{") return Matrix(tokens, ref at, depth);
        if (Ignored.Any(w => Is(token, w))) return "";
        if (Functions.FirstOrDefault(w => Is(token, w)) is { } function) return "\\" + function;
        // Greek letters are named; a name in capitals is the capital letter.
        if (Greek.FirstOrDefault(w => Is(token, w)) is { } greek)
            return "\\" + (token.All(char.IsAsciiLetterUpper) && greek is "gamma" or "delta" or "theta" or "lambda" or "xi" or "pi" or "sigma" or "upsilon" or "phi" or "psi" or "omega"
                ? char.ToUpperInvariant(greek[0]) + greek[1..] : greek);
        return Words.TryGetValue(token, out var word) ? word : token;
    }

    // "left ( ... right )", with any bracket, or "." for none.
    private static string Fence(List<string> tokens, ref int at, int depth)
    {
        static string Bracket(List<string> t, ref int i)
        {
            if (i >= t.Count) return ".";
            var token = t[i++];
            if (token is "(" or ")" or "[" or "]" or "|" or "/" or ".") return token;
            if (token is "{" || Is(token, "lbrace")) return @"\{";
            if (token is "}" || Is(token, "rbrace")) return @"\}";
            if (Is(token, "langle") || token == "<") return @"\langle";
            if (Is(token, "rangle") || token == ">") return @"\rangle";
            if (Is(token, "line")) return "|";
            i--;
            return ".";
        }

        var open = Bracket(tokens, ref at);
        var body = new StringBuilder(Sequence(tokens, ref at, depth + 1));
        while (at < tokens.Count && !Is(tokens[at], "right"))
        {
            at++;
            body.Append(' ').Append(Sequence(tokens, ref at, depth + 1));
        }

        var close = ".";
        if (at < tokens.Count)
        {
            at++;
            close = Bracket(tokens, ref at);
        }

        return @"\left" + open + " " + body + @" \right" + close;
    }

    // "matrix { a & b # c & d }"; a stack is a matrix of one column.
    private static string Matrix(List<string> tokens, ref int at, int depth)
    {
        at++;
        var text = new StringBuilder(@"\begin{matrix}");
        while (at < tokens.Count && tokens[at] != "}")
        {
            text.Append(Sequence(tokens, ref at, depth + 1));
            if (at >= tokens.Count || tokens[at] == "}") break;
            text.Append(tokens[at] == "&" ? " & " : tokens[at] == "#" ? @" \\ " : " ");
            at++;
        }

        if (at < tokens.Count) at++;
        return text.Append(@"\end{matrix}").ToString();
    }
}
