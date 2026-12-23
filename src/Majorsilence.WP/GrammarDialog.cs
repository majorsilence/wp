using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>Steps through what the grammar server found, from the caret: replace, skip, or skip everything one rule finds.</summary>
internal sealed class GrammarDialog : Form
{
    private readonly DocumentView view;
    private readonly GrammarClient client;
    private readonly CancellationTokenSource closing = new();
    private readonly TextBox message = new() { Left = 12, Top = 12, Width = 330, Height = 66, Multiline = true, ReadOnly = true };
    private readonly ListBox suggestions = new() { Left = 12, Top = 110, Width = 330, Height = 116 };
    private readonly Label status = new() { Left = 12, Top = 236, Width = 440, Height = 40, Text = "" };
    private readonly Button replace;
    private readonly Button skip;
    private readonly Button skipRule;
    private readonly Button again;
    private readonly HashSet<string> skippedRules = [];
    private List<GrammarMatch> matches = [];
    private GrammarMatch? current;
    private int searchFrom;

    /// <summary>Creates the dialog, which disposes the client when it closes.</summary>
    public GrammarDialog(DocumentView view, GrammarClient client)
    {
        this.view = view;
        this.client = client;
        searchFrom = view.Selection.Start;
        Text = "Grammar Check";
        Width = 476;
        Height = 320;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Controls.Add(message);
        Controls.Add(new Label { Text = "Replace with:", Left = 12, Top = 84, Width = 200 });
        Controls.Add(suggestions);
        Controls.Add(status);
        replace = AddButton("Replace", 12, Replace);
        skip = AddButton("Skip", 44, Skip);
        skipRule = AddButton("Skip Rule", 76, SkipRule);
        again = AddButton("Check Again", 108, () => _ = CheckAsync());
        var close = new Button { Text = "Close", Left = 354, Top = 198, Width = 98, DialogResult = DialogResult.Cancel };
        Controls.Add(close);
        CancelButton = close;
        suggestions.DoubleClick += (_, _) => Replace();
        Shown += (_, _) => _ = CheckAsync();
        FormClosed += (_, _) => closing.Cancel();
        ShowCurrent();
    }

    internal string Message => message.Text;

    internal string Status => status.Text;

    internal ListBox SuggestionList => suggestions;

    private Button AddButton(string text, int y, Action click)
    {
        var b = new Button { Text = text, Left = 354, Top = y, Width = 98 };
        b.Click += (_, _) => click();
        Controls.Add(b);
        return b;
    }

    /// <summary>Sends the text to the server and goes to the first thing it found.</summary>
    internal async Task CheckAsync()
    {
        matches = [];
        current = null;
        ShowCurrent();
        again.Enabled = false;
        status.Text = "Checking...";
        try
        {
            var found = await client.CheckAsync(view.Document, closing.Token);
            matches = [.. found.Where(m => !skippedRules.Contains(m.Rule))];
            again.Enabled = true;
            Next();
        }
        catch (GrammarException e)
        {
            again.Enabled = true;
            status.Text = e.Message;
        }
        catch (OperationCanceledException)
        {
            // The dialog was closed.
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

        view.Select(c.Start, c.End);
        searchFrom = c.Start;
    }

    private void ShowCurrent()
    {
        suggestions.Items.Clear();
        message.Text = current?.Message ?? "";
        foreach (var r in current?.Replacements ?? []) suggestions.Items.Add(r.Length == 0 ? "(delete)" : r);
        if (suggestions.Items.Count > 0) suggestions.SelectedIndex = 0;
        replace.Enabled = suggestions.Items.Count > 0;
        skip.Enabled = skipRule.Enabled = current is not null;
        status.Text = current is null ? "" : (matches.Count == 1 ? "1 left." : matches.Count + " left.") + (suggestions.Items.Count == 0 ? " No suggestions; close to edit the text." : "");
    }

    /// <summary>Goes on without a change.</summary>
    internal void Skip()
    {
        if (current is not { } c) return;
        matches.Remove(c);
        Next();
    }

    /// <summary>Goes on, leaving out everything the same rule finds while the dialog is open.</summary>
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
        var before = view.Document.Count;
        view.ReplaceDifference(c.Start, c.End, c.Replacements[chosen], "Grammar");
        var moved = view.Document.Count - before;
        // What overlapped the old text no longer applies; Check Again finds anything still wrong.
        matches = [.. matches.Where(m => m.End <= c.Start || m.Start >= c.End).Select(m => m.Start >= c.End ? m with { Start = m.Start + moved, End = m.End + moved } : m)];
        searchFrom = c.End + moved;
        Next();
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            closing.Cancel();
            client.Dispose();
            closing.Dispose();
        }

        base.Dispose(disposing);
    }
}
