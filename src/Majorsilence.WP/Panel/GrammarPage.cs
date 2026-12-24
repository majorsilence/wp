using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>
/// Goes through what the grammar server found. The text is sent when the command is given or Check is pressed, not when the
/// page is only looked at.
/// </summary>
internal sealed class GrammarPage : PanelPage
{
    private const string Off = "Grammar check is off. It needs a LanguageTool server, a free program you can run on this computer. Once it is running, turn grammar check on in Tools > Settings.";
    private readonly Func<GrammarClient?> connect;
    private readonly Label message;
    private readonly ListBox suggestions;
    private readonly Label status;
    private readonly Button replace;
    private readonly Button skip;
    private readonly Button skipRule;
    private readonly Button check;
    private readonly HashSet<string> skippedRules = [];
    private readonly List<DocumentChange> meanwhile = [];
    private CancellationTokenSource? checking;
    private List<GrammarMatch> matches = [];
    private GrammarMatch? current;
    private int searchFrom;
    private bool dropped;

    /// <summary>Creates the page.</summary>
    /// <param name="view">The view of the document.</param>
    /// <param name="connect">Gets the server to use, or null when grammar check is off.</param>
    public GrammarPage(DocumentView view, Func<GrammarClient?> connect) : base(view)
    {
        this.connect = connect;
        message = Strong("", 13, 100, 6);
        suggestions = List("Replace with", 134);
        var pair = Buttons(true, ("Replace", Replace), ("Skip", Skip));
        (replace, skip) = (pair[0], pair[1]);
        pair = Buttons(false, ("Skip rule", SkipRule), ("Check", () => _ = CheckAsync()));
        (skipRule, check) = (pair[0], pair[1]);
        status = Note("", 100);
        suggestions.DoubleClick += (_, _) => Replace();
        ShowCurrent();
    }

    public override Control First => suggestions.Items.Count > 0 ? suggestions : skip.Enabled ? skip : check;

    internal string Message => message.Text;

    internal string Status => status.Text;

    internal ListBox SuggestionList => suggestions;

    public override void Opened(bool byCommand)
    {
        if (byCommand) _ = CheckAsync();
        else if (matches.Count == 0 && checking is null) status.Text = "Check sends the text to the grammar server.";
    }

    public override void DocumentShown()
    {
        Stop();
        matches = [];
        current = null;
        ShowCurrent();
    }

    public override void Closed()
    {
        Stop();
        skippedRules.Clear();
    }

    private void Stop()
    {
        checking?.Cancel();
        checking = null;
        check.Enabled = true;
    }

    public override void DocumentEdited(DocumentChange change)
    {
        if (checking is not null) meanwhile.Add(change);
        searchFrom = Moved(searchFrom, change);
        matches = After(matches, change);
        if (current is not { } c) return;
        current = After([c], change).FirstOrDefault();
        dropped |= current is null;
    }

    // What was found in text that changed no longer applies.
    private static List<GrammarMatch> After(List<GrammarMatch> found, DocumentChange change)
        => [.. found.Where(m => !Touches(m.Start, m.End, change)).Select(m => m with { Start = Moved(m.Start, change), End = Moved(m.End, change) })];

    public override void Sync()
    {
        if (!dropped) return;
        ShowCurrent();
        skip.Enabled = matches.Count > 0;
        skip.Text = "Go on";
        status.Text = "The text was changed.";
    }

    public override bool PressEnter(Control field, bool shift)
    {
        Replace();
        return true;
    }

    /// <summary>Sends the text to the server and goes to the first thing it found after the caret.</summary>
    internal async Task CheckAsync()
    {
        Stop();
        matches = [];
        current = null;
        searchFrom = View.Selection.Start;
        ShowCurrent();
        GrammarClient? client;
        try { client = connect(); }
        catch (GrammarException e) { status.Text = e.Message; return; }

        if (client is null) { status.Text = Off; return; }
        using var _ = client;
        using var mine = checking = new CancellationTokenSource();
        meanwhile.Clear();
        check.Enabled = false;
        status.Text = "Checking...";
        try
        {
            var found = await client.CheckAsync(View.Document, mine.Token);
            if (checking != mine) return;
            matches = [.. found.Where(m => !skippedRules.Contains(m.Rule))];
            foreach (var change in meanwhile) matches = After(matches, change);
            Stop();
            Next();
        }
        catch (GrammarException e) when (checking == mine)
        {
            Stop();
            status.Text = e.Message;
        }
        catch (Exception e) when (e is OperationCanceledException or GrammarException)
        {
            // Another document is shown, the panel was closed, or a newer check has taken its place.
        }
    }

    private void Next()
    {
        current = matches.Find(m => m.Start >= searchFrom) ?? matches.FirstOrDefault();
        ShowCurrent();
        if (current is not { } c)
        {
            status.Text = "Grammar check complete.";
            return;
        }

        View.Select(c.Start, c.End);
        searchFrom = c.Start;
    }

    private void ShowCurrent()
    {
        dropped = false;
        suggestions.Items.Clear();
        message.Text = current?.Message ?? "";
        foreach (var r in current?.Replacements ?? []) suggestions.Items.Add(r.Length == 0 ? "(delete)" : r);
        if (suggestions.Items.Count > 0) suggestions.SelectedIndex = 0;
        replace.Enabled = suggestions.Items.Count > 0;
        skip.Text = "Skip";
        skip.Enabled = skipRule.Enabled = current is not null;
        status.Text = current is null ? "" : (matches.Count == 1 ? "1 left." : matches.Count + " left.") + (suggestions.Items.Count == 0 ? " No suggestions: correct it in the text." : "");
    }

    /// <summary>Goes on without a change.</summary>
    internal void Skip()
    {
        if (current is { } c) matches.Remove(c);
        Next();
    }

    /// <summary>Goes on, leaving out everything the same rule finds while the page is open.</summary>
    internal void SkipRule()
    {
        if (current is not { } c) return;
        skippedRules.Add(c.Rule);
        matches.RemoveAll(m => m.Rule == c.Rule);
        Next();
    }

    /// <summary>Puts the chosen text in the document.</summary>
    internal void Replace()
    {
        if (current is not { } c || suggestions.SelectedIndex is not (>= 0 and var chosen) || chosen >= c.Replacements.Count) return;
        // What overlaps the old text no longer applies; another check finds anything still wrong.
        matches.RemoveAll(m => m.End > c.Start && m.Start < c.End);
        current = null;
        View.ReplaceDifference(c.Start, c.End, c.Replacements[chosen], "Grammar");
        searchFrom = View.Selection.End;
        Next();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Stop();
        base.Dispose(disposing);
    }
}
