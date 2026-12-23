using System.Globalization;
using System.Text;

namespace Majorsilence.WP.Macros;

/// <summary>Writes down what is done as the statements of a macro.</summary>
internal sealed class MacroRecorder
{
    private readonly List<(string Name, object[] Values, bool Counts)> steps = [];
    private int held;

    /// <summary>Gets the number of statements so far.</summary>
    public int Count => steps.Count;

    /// <summary>Until <see cref="Release"/>, nothing is written down: it is part of something that is.</summary>
    public void Hold() => held++;

    /// <summary>Ends <see cref="Hold"/>.</summary>
    public void Release() => held--;

    /// <summary>Writes a step down.</summary>
    /// <param name="name">The statement.</param>
    /// <param name="values">Its values.</param>
    /// <param name="counts">Whether it takes how often to do it, so that the same step again only counts up.</param>
    public void Add(string name, object[] values, bool counts = false)
    {
        if (held > 0) return;
        if (steps.Count > 0 && steps[^1] is var last && last.Name == name)
        {
            if (name == "Type" && last.Values[0] is string before && values[0] is string more) { steps[^1] = (name, [before + more], false); return; }
            if (counts && last.Counts) { steps[^1] = (name, [last.Values.Length == 0 ? 2.0 : (double)last.Values[0] + 1], true); return; }
        }

        steps.Add((name, values, counts));
    }

    /// <summary>Gets the macro.</summary>
    public string Text => string.Concat(steps.Select(s => s.Name + (s.Values.Length == 0 ? "" : "(" + string.Join(", ", s.Values.Select(Literal)) + ")") + "\n"));

    /// <summary>Writes a value as it stands in a macro.</summary>
    public static string Literal(object value)
    {
        if (value is not string text) return value is double d ? d.ToString("0.##########", CultureInfo.InvariantCulture) : MacroProgram.Text(value);
        var s = new StringBuilder("\"");
        foreach (var c in text) s.Append(c switch { '"' => "\\\"", '\\' => "\\\\", '\n' => "\\n", '\t' => "\\t", '\r' => "", _ => c.ToString() });
        return s.Append('"').ToString();
    }
}
