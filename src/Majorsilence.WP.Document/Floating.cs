namespace Majorsilence.WP.Document;

/// <summary>Something that can sit beside the text instead of in it: a picture or a text box.</summary>
public interface IFloating
{
    /// <summary>Gets how far, in points, it sits right of where its alignment would put it.</summary>
    double FloatOffset { get; }

    /// <summary>Gets how far, in points, it sits below the top of its paragraph.</summary>
    double FloatDrop { get; }

    /// <summary>Gets where one placed on the page sits, in points below the top margin, or null when it goes with its paragraph.</summary>
    double? PageTop { get; }
}

// Where a file says something floats: the values of IFloating, and 1, 2 or 3 for the left, centre or right (0: in the line).
internal readonly record struct FloatPlace(int Side, double Offset = 0, double Drop = 0, double? PageTop = null);
