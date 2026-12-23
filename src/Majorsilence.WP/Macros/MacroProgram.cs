using System.Globalization;
using System.Text;

namespace Majorsilence.WP.Macros;

/// <summary>A mistake in a macro, or something that went wrong while playing it.</summary>
internal sealed class MacroException(int line, string message) : Exception(message)
{
    /// <summary>Gets the line, counted from 1.</summary>
    public int Line { get; } = line;
}

/// <summary>Ends a macro without that being a mistake: Quit, or the user pressed Cancel.</summary>
internal sealed class MacroStopped : Exception;

/// <summary>How a statement or function is called.</summary>
/// <param name="Name">Its name, written as it should be.</param>
/// <param name="Least">The fewest values it takes.</param>
/// <param name="Most">The most values it takes.</param>
internal sealed record MacroSignature(string Name, int Least, int Most);

/// <summary>What a macro can do: everything it knows beyond arithmetic comes from here.</summary>
internal interface IMacroHost
{
    /// <summary>Finds a statement, function or command by name in any case, or returns null.</summary>
    MacroSignature? Find(string name);

    /// <summary>Carries it out. The values and the result are a double, a string or a bool.</summary>
    object Call(string name, object[] values);

    /// <summary>Called before every statement; throws <see cref="MacroStopped"/> to end the macro.</summary>
    void Step();
}

/// <summary>
/// A macro: plain text, one statement to a line. It can only do what <see cref="IMacroHost"/> offers, so it cannot run programs or
/// open files by itself.
/// </summary>
internal sealed class MacroProgram
{
    /// <summary>The longest text a macro can make, so that a loop cannot use up the memory.</summary>
    public const int MostText = 1_000_000;

    private const int MostDepth = 60;

    // ---- the parts of a program ----------------------------------------------------------------------------------------

    private abstract record Expression(int Line);
    private sealed record Constant(int Line, object Value) : Expression(Line);
    private sealed record Variable(int Line, string Name) : Expression(Line);
    private sealed record Call(int Line, string Name, Expression[] Values) : Expression(Line);
    private sealed record Unary(int Line, string Operator, Expression Value) : Expression(Line);
    private sealed record Binary(int Line, string Operator, Expression Left, Expression Right) : Expression(Line);

    private abstract record Statement(int Line);
    private sealed record Assign(int Line, string Name, Expression Value) : Statement(Line);
    private sealed record Run(int Line, Call Call) : Statement(Line);
    private sealed record If(int Line, Expression Condition, List<Statement> Then, List<Statement> Otherwise) : Statement(Line);
    private sealed record While(int Line, Expression Condition, List<Statement> Body) : Statement(Line);
    private sealed record Repeat(int Line, Expression Count, List<Statement> Body) : Statement(Line);
    private sealed record Quit(int Line) : Statement(Line);

    private readonly List<Statement> statements;
    private readonly IMacroHost host;

    private MacroProgram(List<Statement> statements, IMacroHost host) => (this.statements, this.host) = (statements, host);

    /// <summary>Reads a macro. Throws <see cref="MacroException"/> for the first mistake.</summary>
    public static MacroProgram Parse(string text, IMacroHost host) => new(new Parser(Tokens(text), host).Program(), host);

    // ---- reading -------------------------------------------------------------------------------------------------------

    private enum Kind { Name, Number, Text, Sign, End }

    // A sign of "\n" is the end of a line.
    private readonly record struct Token(Kind Kind, string Text, int Line, double Number = 0);

    private static List<Token> Tokens(string text)
    {
        var tokens = new List<Token>();
        var line = 1;
        var brackets = 0;
        for (var i = 0; i < text.Length;)
        {
            var c = text[i];
            if (c == '\n')
            {
                // A statement goes on while a bracket is open.
                if (brackets == 0) tokens.Add(new Token(Kind.Sign, "\n", line));
                line++;
                i++;
            }
            else if (char.IsWhiteSpace(c) || c == '\uFEFF') i++;
            else if (c == '/' && i + 1 < text.Length && text[i + 1] == '/') while (i < text.Length && text[i] != '\n') i++;
            else if (c == '"')
            {
                var value = new StringBuilder();
                for (i++; ; i++)
                {
                    if (i >= text.Length || text[i] is '\n' or '\r') throw new MacroException(line, "The text has no closing quotation mark.");
                    if (text[i] == '"') break;
                    if (text[i] != '\\') { value.Append(text[i]); continue; }
                    i++;
                    value.Append((i < text.Length ? text[i] : ' ') switch
                    {
                        'n' => '\n',
                        't' => '\t',
                        '"' => '"',
                        '\\' => '\\',
                        _ => throw new MacroException(line, "In a text, write \\\\ for a backslash, \\\" for a quotation mark, \\n for a new line and \\t for a tab."),
                    });
                }

                i++;
                tokens.Add(new Token(Kind.Text, value.ToString(), line));
            }
            else if (char.IsAsciiDigit(c))
            {
                var start = i;
                while (i < text.Length && (char.IsAsciiDigit(text[i]) || text[i] == '.')) i++;
                if (!double.TryParse(text.AsSpan(start, i - start), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) || !double.IsFinite(number)) throw new MacroException(line, "\"" + text[start..i] + "\" is not a number.");
                tokens.Add(new Token(Kind.Number, text[start..i], line, number));
            }
            else if (char.IsLetter(c) || c == '_')
            {
                var start = i;
                while (i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] is '_' or '.')) i++;
                tokens.Add(new Token(Kind.Name, text[start..i], line));
            }
            else
            {
                var two = i + 1 < text.Length ? text.Substring(i, 2) : "";
                var sign = two is ":=" or "<>" or "<=" or ">=" ? two : c.ToString();
                if (sign.Length == 1 && !"+-*/(),=<>".Contains(c, StringComparison.Ordinal)) throw new MacroException(line, "\"" + c + "\" has no meaning here.");
                if (sign == "(") brackets++;
                if (sign == ")" && brackets > 0) brackets--;
                tokens.Add(new Token(Kind.Sign, sign, line));
                i += sign.Length;
            }
        }

        tokens.Add(new Token(Kind.Sign, "\n", line));
        tokens.Add(new Token(Kind.End, "", line));
        return tokens;
    }

    private sealed class Parser(List<Token> tokens, IMacroHost host)
    {
        private static readonly string[] Ends = ["Else", "ElseIf", "EndIf", "EndWhile", "EndRepeat"];
        private static readonly string[] Words = [.. Ends, "If", "While", "Repeat", "Quit", "And", "Or", "Not", "True", "False"];
        private int at;
        private int depth;

        private Token Now => tokens[at];

        private bool IsSign(string sign) => Now.Kind == Kind.Sign && Now.Text == sign;

        private bool IsWord(string word) => Now.Kind == Kind.Name && Now.Text.Equals(word, StringComparison.OrdinalIgnoreCase);

        private bool Take(bool here)
        {
            if (here) at++;
            return here;
        }

        private MacroException Mistake(string message) => new(Now.Line, message);

        private string Seen() => Now.Kind == Kind.End || IsSign("\n") ? "the end of the line" : "\"" + Now.Text + "\"";

        private void Expect(string sign, string message)
        {
            if (!Take(IsSign(sign))) throw Mistake(message + ", not " + Seen() + ".");
        }

        private void EndOfLine() => Expect("\n", "The line should end here");

        public List<Statement> Program()
        {
            var all = Block();
            return Now.Kind == Kind.End ? all : throw Mistake(Now.Text + " has nothing to end or go with.");
        }

        // Statements up to a word that ends them, which is left for the caller.
        private List<Statement> Block()
        {
            if (++depth > MostDepth) throw Mistake("There are too many blocks inside each other.");
            var list = new List<Statement>();
            while (true)
            {
                while (Take(IsSign("\n"))) { }
                if (Now.Kind == Kind.End || Ends.Any(IsWord)) break;
                list.Add(One());
            }

            depth--;
            return list;
        }

        private void End(string word, int line)
        {
            if (!Take(IsWord(word))) throw new MacroException(line, "There is no " + word + " for this line.");
            EndOfLine();
        }

        private Statement One()
        {
            var line = Now.Line;
            if (Now.Kind != Kind.Name) throw Mistake("A line starts with a name, not " + Seen() + ".");
            if (Take(IsWord("If"))) return Choice(line);
            if (Take(IsWord("While")))
            {
                var condition = Value();
                EndOfLine();
                var body = Block();
                End("EndWhile", line);
                return new While(line, condition, body);
            }

            if (Take(IsWord("Repeat")))
            {
                var count = Value();
                EndOfLine();
                var body = Block();
                End("EndRepeat", line);
                return new Repeat(line, count, body);
            }

            if (Take(IsWord("Quit"))) { EndOfLine(); return new Quit(line); }

            var name = Now.Text;
            at++;
            if (Take(IsSign(":=")))
            {
                if (name.Contains('.', StringComparison.Ordinal) || Words.Contains(name, StringComparer.OrdinalIgnoreCase) || host.Find(name) is not null) throw new MacroException(line, "\"" + name + "\" cannot be the name of a variable.");
                var value = Value();
                EndOfLine();
                return new Assign(line, name, value);
            }

            var call = CallOf(name, line);
            EndOfLine();
            return new Run(line, call);
        }

        private If Choice(int line)
        {
            if (++depth > MostDepth) throw Mistake("There are too many blocks inside each other.");
            var condition = Value();
            EndOfLine();
            var then = Block();
            var otherwise = new List<Statement>();
            var next = Now.Line;
            if (Take(IsWord("ElseIf"))) otherwise.Add(Choice(next));   // which takes the EndIf
            else
            {
                if (Take(IsWord("Else"))) { EndOfLine(); otherwise = Block(); }
                End("EndIf", line);
            }

            depth--;
            return new If(line, condition, then, otherwise);
        }

        private Call CallOf(string name, int line)
        {
            var signature = host.Find(name) ?? throw new MacroException(line, "There is nothing named \"" + name + "\".");
            var values = new List<Expression>();
            if (Take(IsSign("(")) && !Take(IsSign(")")))
            {
                do values.Add(Value());
                while (Take(IsSign(",")));
                Expect(")", "A closing bracket is missing");
            }

            if (values.Count < signature.Least || values.Count > signature.Most)
            {
                var wanted = signature.Most == 0 ? "no values" : signature.Least == signature.Most ? signature.Least == 1 ? "one value" : signature.Least + " values" : signature.Least + " to " + signature.Most + " values";
                throw new MacroException(line, signature.Name + " takes " + wanted + ", not " + values.Count + ".");
            }

            return new Call(line, signature.Name, [.. values]);
        }

        private static readonly string[][] Levels = [["Or"], ["And"], ["=", "<>", "<", ">", "<=", ">="], ["+", "-"], ["*", "/"]];

        private Expression Value(int level = 0)
        {
            if (level == Levels.Length) return Single();
            if (level == 0 && ++depth > MostDepth) throw Mistake("There are too many brackets inside each other.");
            var left = Value(level + 1);
            for (var count = 0; Levels[level].FirstOrDefault(o => char.IsLetter(o[0]) ? IsWord(o) : IsSign(o)) is { } found; count++)
            {
                if (count > 500) throw Mistake("The line is too long.");
                var line = Now.Line;
                at++;
                left = new Binary(line, found, left, Value(level + 1));
            }

            if (level == 0) depth--;
            return left;
        }

        private Expression Single()
        {
            var token = Now;
            if (IsWord("Not") || IsSign("-"))
            {
                if (++depth > MostDepth) throw Mistake("The line is too long.");
                at++;
                // "Not" takes a whole comparison, a minus sign only what follows it.
                var value = token.Text == "-" ? Single() : Value(2);
                depth--;
                return new Unary(token.Line, token.Text == "-" ? "-" : "Not", value);
            }

            if (Take(IsSign("(")))
            {
                var inside = Value();
                Expect(")", "A closing bracket is missing");
                return inside;
            }

            switch (token.Kind)
            {
                case Kind.Number: at++; return new Constant(token.Line, token.Number);
                case Kind.Text: at++; return new Constant(token.Line, token.Text);
                case Kind.Name:
                    if (IsWord("True") || IsWord("False")) { at++; return new Constant(token.Line, token.Text.Equals("True", StringComparison.OrdinalIgnoreCase)); }
                    if (Words.Contains(token.Text, StringComparer.OrdinalIgnoreCase)) break;
                    at++;
                    return IsSign("(") ? CallOf(token.Text, token.Line) : new Variable(token.Line, token.Text);
            }

            throw Mistake("A value is missing before " + Seen() + ".");
        }
    }

    // ---- playing -------------------------------------------------------------------------------------------------------

    /// <summary>Plays the macro. Throws <see cref="MacroException"/> when something goes wrong; Quit and Cancel just end it.</summary>
    public void Play()
    {
        try { Do(statements, new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)); }
        catch (MacroStopped) { }
    }

    private void Do(List<Statement> list, Dictionary<string, object> variables)
    {
        foreach (var statement in list)
        {
            host.Step();
            switch (statement)
            {
                case Assign s: variables[s.Name] = Work(s.Value, variables); break;
                case Run s: Work(s.Call, variables); break;
                case If s: Do(Truth(s.Condition, variables) ? s.Then : s.Otherwise, variables); break;
                case While s:
                    while (Truth(s.Condition, variables)) { host.Step(); Do(s.Body, variables); }
                    break;
                case Repeat s:
                    var count = Number(Work(s.Count, variables), s.Line, "Repeat");
                    for (var n = 1; n <= count; n++) { host.Step(); Do(s.Body, variables); }
                    break;
                case Quit: throw new MacroStopped();
            }
        }
    }

    private bool Truth(Expression e, Dictionary<string, object> variables) => Work(e, variables) is bool b ? b : throw new MacroException(e.Line, "This needs a condition that is true or false.");

    private static double Number(object value, int line, string what) => value is double d ? d : throw new MacroException(line, what + " needs a number, not " + Describe(value) + ".");

    private static string Describe(object value) => value is string s ? "the text \"" + (s.Length > 30 ? s[..30] + "..." : s) + "\"" : Text(value);

    /// <summary>Writes a value as text.</summary>
    public static string Text(object value) => value switch
    {
        string s => s,
        bool b => b ? "True" : "False",
        double d => d.ToString("0.##########", CultureInfo.InvariantCulture),
        _ => "",
    };

    private object Work(Expression e, Dictionary<string, object> variables)
    {
        switch (e)
        {
            case Constant c: return c.Value;
            case Variable v: return variables.TryGetValue(v.Name, out var known) ? known : throw new MacroException(v.Line, "The variable \"" + v.Name + "\" has no value yet.");
            case Unary { Operator: "-" } u: return -Number(Work(u.Value, variables), u.Line, "The minus sign");
            case Unary u: return !Truth(u.Value, variables);
            case Binary { Operator: "And" } b: return Truth(b.Left, variables) && Truth(b.Right, variables);
            case Binary { Operator: "Or" } b: return Truth(b.Left, variables) || Truth(b.Right, variables);
            case Binary b: return Combine(b, Work(b.Left, variables), Work(b.Right, variables));
            case Call c:
                var values = new object[c.Values.Length];
                for (var i = 0; i < values.Length; i++) values[i] = Work(c.Values[i], variables);
                try { return host.Call(c.Name, values); }
                catch (MacroException x) when (x.Line == 0) { throw new MacroException(c.Line, x.Message); }
            default: throw new InvalidOperationException();
        }
    }

    private static object Combine(Binary b, object left, object right)
    {
        if (b.Operator == "+" && (left is string || right is string))
        {
            var (first, second) = (Text(left), Text(right));
            return first.Length + second.Length <= MostText ? first + second : throw new MacroException(b.Line, "The text has become too long.");
        }

        if (b.Operator is "=" or "<>") return Equals(left, right) == (b.Operator == "=");
        if (b.Operator is "<" or ">" or "<=" or ">=")
        {
            var order = left is string l && right is string r ? CultureInfo.CurrentCulture.CompareInfo.Compare(l, r) : Number(left, b.Line, b.Operator).CompareTo(Number(right, b.Line, b.Operator));
            return b.Operator switch { "<" => order < 0, ">" => order > 0, "<=" => order <= 0, _ => order >= 0 };
        }

        var (x, y) = (Number(left, b.Line, b.Operator), Number(right, b.Line, b.Operator));
        if (b.Operator == "/" && y == 0) throw new MacroException(b.Line, "A number cannot be divided by zero.");
        var result = b.Operator switch { "+" => x + y, "-" => x - y, "*" => x * y, _ => x / y };
        return double.IsFinite(result) ? result : throw new MacroException(b.Line, "The number has become too large.");
    }
}
