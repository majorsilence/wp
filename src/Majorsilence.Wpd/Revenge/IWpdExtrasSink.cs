namespace Majorsilence.Wpd.Revenge;

/// <summary>
/// Content of a file that librevenge has no events for, so libwpd drops it. A text interface that also implements this
/// is given it; the events of <see cref="IRvngTextInterface"/> are unchanged.
/// </summary>
public interface IWpdExtrasSink
{
    /// <summary>An equation box of a WordPerfect 5 file, in WordPerfect's equation language.</summary>
    void InsertEquation(string source);

    /// <summary>The start of text marked for the table of contents, at a level counted from 1.</summary>
    void StartContentsMark(int level);

    /// <summary>The end of the marked text.</summary>
    void EndContentsMark();
}
