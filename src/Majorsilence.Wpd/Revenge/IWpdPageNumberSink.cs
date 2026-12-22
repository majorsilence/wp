namespace Majorsilence.Wpd.Revenge;

/// <summary>
/// An addition to libwpd: a consumer that also implements this is told where a WordPerfect 5 header or footer puts the page
/// number. libwpd drops that code, so it is not part of <see cref="IRvngTextInterface"/> and the raw output is unchanged.
/// </summary>
public interface IWpdPageNumberSink
{
    /// <summary>The page number goes here, within the current header or footer.</summary>
    void InsertPageNumber();
}
