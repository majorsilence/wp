// Ported from librevenge (src/lib/RVNGProperty.cpp, RVNGPropertyList.cpp), https://sourceforge.net/p/libwpd/librevenge
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2004 William Lachance, 2005 Net Integration Technologies, and other librevenge contributors.

using System.Globalization;
using System.Text;

namespace Majorsilence.Wpd.Revenge;

/// <summary>The unit a property value was given in. Mirrors <c>RVNGUnit</c>.</summary>
public enum RvngUnit
{
    /// <summary>Inches.</summary>
    Inch,
    /// <summary>A fraction where 1.0 is 100 %.</summary>
    Percent,
    /// <summary>Points.</summary>
    Point,
    /// <summary>Twips (1/20 point).</summary>
    Twip,
    /// <summary>A plain number.</summary>
    Generic,
    /// <summary>The property has no numeric unit (string, boolean, binary).</summary>
    UnitError,
}

/// <summary>A typed property value. Mirrors <c>RVNGProperty</c>; <see cref="Str"/> is what the raw generator prints.</summary>
public abstract class RvngProperty
{
    /// <summary>The value as an integer (0 for non-numeric properties).</summary>
    public abstract int IntValue { get; }

    /// <summary>The value as a double (0 for non-numeric properties).</summary>
    public abstract double DoubleValue { get; }

    /// <summary>The unit, or <see cref="RvngUnit.UnitError"/> when there is none.</summary>
    public abstract RvngUnit Unit { get; }

    /// <summary>The value as librevenge prints it, e.g. <c>0.7167in</c> or <c>100.0000%</c>.</summary>
    public abstract string Str { get; }

    /// <summary>Formats like librevenge's <c>doubleToString</c>: four decimals, tiny values as 0.0000.</summary>
    internal static string FormatDouble(double value)
    {
        if (double.IsNaN(value)) return "nan";
        if (double.IsPositiveInfinity(value)) return "inf";
        if (double.IsNegativeInfinity(value)) return "-inf";
        if (value < 0.0001 && value > -0.0001) return "0.0000";
        return value.ToString("F4", CultureInfo.InvariantCulture);
    }

    /// <summary>Creates a string property (no parsing; see <see cref="RvngPropertyList.Insert(string, string)"/> for that).</summary>
    public static RvngProperty NewString(string value) => new StringProperty(value);

    /// <summary>Creates a base64-printing binary property.</summary>
    public static RvngProperty NewBinary(RvngBinaryData data) => new BinaryProperty(data);

    /// <summary>Creates an integer property.</summary>
    public static RvngProperty NewInt(int value) => new IntProperty(value);

    /// <summary>Creates a boolean property, printed as <c>true</c> / <c>false</c>.</summary>
    public static RvngProperty NewBool(bool value) => new BoolProperty(value);

    /// <summary>Creates a plain double property, printed with four decimals.</summary>
    public static RvngProperty NewDouble(double value) => new DoubleProperty(value);

    /// <summary>Creates an inch property.</summary>
    public static RvngProperty NewInch(double value) => new InchProperty(value);

    /// <summary>Creates a percent property; <paramref name="value"/> 1.0 prints as 100.0000%.</summary>
    public static RvngProperty NewPercent(double value) => new PercentProperty(value);

    /// <summary>Creates a point property.</summary>
    public static RvngProperty NewPoint(double value) => new PointProperty(value);

    /// <summary>Creates a twip property, printed as <c>N*</c>.</summary>
    public static RvngProperty NewTwip(double value) => new TwipProperty(value);

    private sealed class StringProperty(string value) : RvngProperty
    {
        public override int IntValue => 0;
        public override double DoubleValue => 0;
        public override RvngUnit Unit => RvngUnit.UnitError;
        public override string Str => value;
    }

    private sealed class BinaryProperty(RvngBinaryData data) : RvngProperty
    {
        public override int IntValue => 0;
        public override double DoubleValue => 0;
        public override RvngUnit Unit => RvngUnit.UnitError;
        public override string Str => data.GetBase64Data();
    }

    private class IntProperty(int value) : RvngProperty
    {
        public override int IntValue => value;
        public override double DoubleValue => value;
        public override RvngUnit Unit => RvngUnit.Generic;
        public override string Str => value.ToString(CultureInfo.InvariantCulture);
    }

    private sealed class BoolProperty(bool value) : IntProperty(value ? 1 : 0)
    {
        public override RvngUnit Unit => RvngUnit.UnitError;
        public override string Str => IntValue != 0 ? "true" : "false";
    }

    private class DoubleProperty(double value) : RvngProperty
    {
        public override int IntValue
        {
            get
            {
                if (double.IsNaN(value)) return 0;
                if (value >= int.MaxValue) return int.MaxValue;
                if (value <= int.MinValue) return int.MinValue;
                return (int)value;
            }
        }

        public override double DoubleValue => value;
        public override RvngUnit Unit => RvngUnit.Generic;
        public override string Str => FormatDouble(value);
    }

    private sealed class InchProperty(double value) : DoubleProperty(value)
    {
        public override RvngUnit Unit => RvngUnit.Inch;
        public override string Str => FormatDouble(DoubleValue) + "in";
    }

    private sealed class PercentProperty(double value) : DoubleProperty(value)
    {
        public override RvngUnit Unit => RvngUnit.Percent;
        public override string Str => FormatDouble(DoubleValue * 100.0) + "%";
    }

    private sealed class PointProperty(double value) : DoubleProperty(value)
    {
        public override RvngUnit Unit => RvngUnit.Point;
        public override string Str => FormatDouble(DoubleValue) + "pt";
    }

    private sealed class TwipProperty(double value) : DoubleProperty(value)
    {
        public override RvngUnit Unit => RvngUnit.Twip;
        public override string Str => IntValue.ToString(CultureInfo.InvariantCulture) + "*";
    }
}

/// <summary>
/// An ordered-by-key bag of properties, each either a value or a nested <see cref="RvngPropertyListVector"/>.
/// Mirrors <c>RVNGPropertyList</c>. Keys sort by ordinal byte order, as the C++ <c>std::map</c> does, because the
/// printed form (and so the regression files) depends on it.
/// </summary>
public sealed class RvngPropertyList
{
    private readonly SortedDictionary<string, (RvngProperty? Prop, RvngPropertyListVector? Vec)> map = new(StringComparer.Ordinal);

    /// <summary>Gets whether the list has no entries.</summary>
    public bool Empty => map.Count == 0;

    /// <summary>Gets the number of entries.</summary>
    public int Count => map.Count;

    /// <summary>Copies a list (deeply for nested vectors, as librevenge's copy constructor does).</summary>
    public RvngPropertyList Clone()
    {
        var copy = new RvngPropertyList();
        foreach (var (key, (prop, vec)) in map)
            copy.map[key] = (prop, vec?.Clone());
        return copy;
    }

    /// <summary>Sets a property, replacing any value or vector under the key.</summary>
    public void Insert(string name, RvngProperty prop) => map[name] = (prop, null);

    /// <summary>Sets an integer property.</summary>
    public void Insert(string name, int value) => Insert(name, RvngProperty.NewInt(value));

    /// <summary>Inserts an unsigned integer (without this it would widen to a length in inches).</summary>
    public void Insert(string name, uint value) => Insert(name, RvngProperty.NewInt(unchecked((int)value)));

    /// <summary>Inserts a length in inches, librevenge's default unit for a double.</summary>
    public void Insert(string name, double value) => Insert(name, RvngProperty.NewInch(value));

    /// <summary>Sets a boolean property.</summary>
    public void Insert(string name, bool value) => Insert(name, RvngProperty.NewBool(value));

    /// <summary>Sets a numeric property in the given unit. A <see cref="RvngUnit.UnitError"/> unit stores nothing, as upstream.</summary>
    public void Insert(string name, double value, RvngUnit unit)
    {
        switch (unit)
        {
            case RvngUnit.Inch: Insert(name, RvngProperty.NewInch(value)); break;
            case RvngUnit.Percent: Insert(name, RvngProperty.NewPercent(value)); break;
            case RvngUnit.Point: Insert(name, RvngProperty.NewPoint(value)); break;
            case RvngUnit.Twip: Insert(name, RvngProperty.NewTwip(value)); break;
            case RvngUnit.Generic: Insert(name, RvngProperty.NewDouble(value)); break;
            case RvngUnit.UnitError: break;
        }
    }

    /// <summary>Sets a binary property, printed as base64.</summary>
    public void Insert(string name, RvngBinaryData data) => Insert(name, RvngProperty.NewBinary(data));

    /// <summary>Sets a nested vector (copied).</summary>
    public void Insert(string name, RvngPropertyListVector vector) => map[name] = (null, vector.Clone());

    /// <summary>
    /// Sets a property from text, with librevenge's guessing: text that is wholly an integer becomes an integer,
    /// a number with <c>pt</c>, <c>in</c>, <c>*</c>, <c>%</c>, <c>cm</c> or <c>mm</c> becomes that unit, a bare number a
    /// double, <c>true</c>/<c>false</c> a boolean, anything else a string. So <c>"1.5"</c> prints as <c>1.5000</c>.
    /// </summary>
    public void Insert(string name, string value)
    {
        if (RvngTextParse.TryInt(value, out var i)) { Insert(name, i); return; }
        if (RvngTextParse.TryDouble(value, out var d, out var unit)) { Insert(name, d, unit); return; }
        if (RvngTextParse.TryBool(value, out var b)) { Insert(name, b); return; }
        Insert(name, RvngProperty.NewString(value));
    }

    /// <summary>Gets the value property under a key, or null.</summary>
    public RvngProperty? this[string name] => map.TryGetValue(name, out var e) ? e.Prop : null;

    /// <summary>Gets the nested vector under a key, or null.</summary>
    public RvngPropertyListVector? Child(string name) => map.TryGetValue(name, out var e) ? e.Vec : null;

    /// <summary>Removes a key.</summary>
    public void Remove(string name) => map.Remove(name);

    /// <summary>Removes everything.</summary>
    public void Clear() => map.Clear();

    /// <summary>Gets the keys in printed order.</summary>
    public IEnumerable<string> Keys => map.Keys;

    /// <summary>Prints <c>key: value, key: value</c>, the form the raw generator and regression files use.</summary>
    public string GetPropString()
    {
        var sb = new StringBuilder();
        var first = true;
        foreach (var (key, (prop, vec)) in map)
        {
            if (!first) sb.Append(", ");
            first = false;
            sb.Append(key).Append(": ");
            sb.Append(vec is not null ? vec.GetPropString() : prop!.Str);
        }

        return sb.ToString();
    }

    /// <inheritdoc/>
    public override string ToString() => GetPropString();
}

/// <summary>A list of property lists, printed <c>((a: 1), (b: 2))</c>. Mirrors <c>RVNGPropertyListVector</c>.</summary>
public sealed class RvngPropertyListVector
{
    private readonly List<RvngPropertyList> items = [];

    /// <summary>Gets the number of lists.</summary>
    public int Count => items.Count;

    /// <summary>Gets whether the vector is empty.</summary>
    public bool Empty => items.Count == 0;

    /// <summary>Gets a list by index.</summary>
    public RvngPropertyList this[int index] => items[index];

    /// <summary>Appends a copy of a list.</summary>
    public void Append(RvngPropertyList list) => items.Add(list.Clone());

    /// <summary>Appends copies of all the lists in another vector.</summary>
    public void Append(RvngPropertyListVector other)
    {
        foreach (var l in other.items) items.Add(l.Clone());
    }

    /// <summary>Removes everything.</summary>
    public void Clear() => items.Clear();

    /// <summary>Copies the vector and the lists in it.</summary>
    public RvngPropertyListVector Clone()
    {
        var copy = new RvngPropertyListVector();
        copy.Append(this);
        return copy;
    }

    /// <summary>Prints <c>((k: v), (k: v))</c>, or <c>()</c> when empty.</summary>
    public string GetPropString()
    {
        var sb = new StringBuilder("(");
        for (var i = 0; i < items.Count; i++)
        {
            if (i > 0) sb.Append(", ");
            sb.Append('(').Append(items[i].GetPropString()).Append(')');
        }

        return sb.Append(')').ToString();
    }

    /// <inheritdoc/>
    public override string ToString() => GetPropString();
}
