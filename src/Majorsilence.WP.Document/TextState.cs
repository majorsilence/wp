namespace Majorsilence.WP.Document;

/// <summary>The formatting in force at one point of the document: what the codes before it add up to.</summary>
public sealed class TextState
{
    /// <summary>The typeface when nothing has set one.</summary>
    public const string DefaultFont = "Times New Roman";

    /// <summary>The size in points when nothing has set one.</summary>
    public const double DefaultSize = 12;

    /// <summary>Gets or sets the attributes that are on, one bit per <see cref="Attr"/> number.</summary>
    public uint Attributes { get; set; }

    /// <summary>Gets or sets the typeface.</summary>
    public string FontName { get; set; } = DefaultFont;

    /// <summary>Gets or sets the base size in points, before size attributes such as Large apply.</summary>
    public double FontSize { get; set; } = DefaultSize;

    /// <summary>Gets or sets the colour as 0xRRGGBB.</summary>
    public int Color { get; set; }

    /// <summary>Gets or sets the justification.</summary>
    public Justification Justification { get; set; }

    /// <summary>Gets or sets the line spacing (1 = single).</summary>
    public double LineSpacing { get; set; } = 1.0;

    /// <summary>Gets whether an attribute is on.</summary>
    public bool Has(int attribute) => (Attributes & (1u << attribute)) != 0;

    /// <summary>Gets the size in points after size attributes (Large, Small, Superscript...) are applied.</summary>
    public double EffectiveSize
    {
        get
        {
            var size = FontSize;
            if (Has(Attr.ExtraLarge)) size *= 2.0;
            else if (Has(Attr.VeryLarge)) size *= 1.5;
            else if (Has(Attr.Large)) size *= 1.2;
            else if (Has(Attr.Small)) size *= 0.8;
            else if (Has(Attr.Fine)) size *= 0.6;
            if (Has(Attr.Superscript) || Has(Attr.Subscript)) size *= 0.6;
            return size;
        }
    }

    /// <summary>Makes the state a document starts with.</summary>
    public TextState() { }

    /// <summary>Makes the state a document starts with, given its initial font.</summary>
    public TextState(string fontName, double size)
    {
        FontName = fontName;
        FontSize = size;
    }

    /// <summary>Copies the state.</summary>
    public TextState Clone() => (TextState)MemberwiseClone();

    /// <summary>Applies one element to the state.</summary>
    public void Apply(in Element e)
    {
        switch (e.Kind)
        {
            case CodeKind.AttrOn: Attributes |= 1u << e.Value; break;
            case CodeKind.AttrOff: Attributes &= ~(1u << e.Value); break;
            case CodeKind.Justification: Justification = (Justification)e.Value; break;
            case CodeKind.LineSpacing: LineSpacing = e.Value / 100.0; break;
            case CodeKind.Font:
                FontName = e.Data as string ?? (e.Data as RawCode)?.Label ?? FontName;
                if (e.Value > 0) FontSize = e.Value / 100.0;
                break;
            case CodeKind.FontSize: FontSize = e.Value / 100.0; break;
            case CodeKind.Color: Color = e.Value; break;
        }
    }
}
