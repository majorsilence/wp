using Majorsilence.Forms;
using Majorsilence.Forms.Headless;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Majorsilence.WP.Macros;
using Xunit;

namespace Majorsilence.WP.Tests;

[Collection("process-wide UI state")]
public sealed class MacroTests : IDisposable
{
    private static readonly string? Shots = Environment.GetEnvironmentVariable("WP_SHOT_DIR");
    private readonly string oldSettings = AppSettings.FilePath, oldMacros = MacroStore.Directory;
    private readonly string dir = Directory.CreateTempSubdirectory("wp-macro-").FullName;
    private readonly MainForm form;
    private readonly List<string> messages = [];

    public MacroTests()
    {
        HeadlessRenderer.Use();
        AppSettings.FilePath = Path.Combine(dir, "settings.json");
        MacroStore.Directory = Path.Combine(dir, "macros");
        form = new MainForm { Width = 1000, Height = 700 };
        form.Show();
        form.Player.ShowMessage = messages.Add;
        form.View.Focus();
    }

    public void Dispose()
    {
        form.View.Document.Modified = false;
        form.Dispose();
        (AppSettings.FilePath, MacroStore.Directory) = (oldSettings, oldMacros);
        Directory.Delete(dir, true);
    }

    private string Text => form.View.Document.GetText();

    private void Open(string text) => form.OpenDocument(WpDocument.FromText(text), "Test");

    private string Say(string expression)
    {
        messages.Clear();
        form.Player.Play("Message(" + expression + ")");
        return Assert.Single(messages);
    }

    private MacroException Fails(string text) => Assert.Throws<MacroException>(() => form.Player.Play(text));

    [Theory]
    [InlineData("1 + 2 * 3", "7")]
    [InlineData("(1 + 2) * 3 - -1", "10")]
    [InlineData("10 / 4", "2.5")]
    [InlineData("\"a\" + 1 + 2", "a12")]
    [InlineData("1 + 2 + \"a\"", "3a")]
    [InlineData("1 < 2 And Not 2 = 3", "True")]
    [InlineData("\"a\" = \"A\" Or \"b\" > \"a\"", "True")]
    [InlineData("not true or false", "False")]
    [InlineData("Part(\"WordPerfect\", 5)", "Perfect")]
    [InlineData("Part(\"abc\", 2, 1) + Part(\"abc\", 9, 5) + Upper(\"x\")", "bX")]
    [InlineData("Position(\"abc\", \"c\")", "3")]
    [InlineData("Number(\" 2.5 \") * 2", "5")]
    [InlineData("Round(2.345, 2)", "2.35")]
    [InlineData("\"say \\\"hi\\\" \\\\\"", "say \"hi\" \\")]
    [InlineData("Length(\n  \"four\" // the text\n)", "4")]
    public void Values_are_worked_out(string expression, string expected) => Assert.Equal(expected, Say(expression));

    [Fact]
    public void Loops_conditions_and_variables_work()
    {
        form.Player.Play("""
            // Counts up, and leaves some out.
            n := 0
            while n < 6
                n := n + 1
                If n = 2
                    Type("two ")
                ElseIf n = 4
                    Type("four ")
                Else
                    Type(Text(n) + " ")
                EndIf
            EndWhile
            Repeat 2
                Type("!")
            EndRepeat
            Quit
            Type("never")
            """);
        Assert.Equal("1 two 3 four 5 6 !!", Text);
        form.View.Undo();
        Assert.Equal("", Text);   // all of it in one step
    }

    [Theory]
    [InlineData("Type(\"a\")\nNoSuch(1)", 2, "nothing named")]
    [InlineData("Type()", 1, "takes one value, not 0")]
    [InlineData("Type(\"a", 1, "closing quotation mark")]
    [InlineData("If true\nType(\"a\")", 1, "no EndIf")]
    [InlineData("Type(\"a\")\nEndIf", 2, "nothing to end")]
    [InlineData("x := ", 1, "value is missing")]
    [InlineData("Type := 1", 1, "cannot be the name")]
    [InlineData("Type(\"a\") Type(\"b\")", 1, "should end here")]
    [InlineData("Font.Bold(1)", 1, "takes no values")]
    [InlineData("Macro.Play", 1, "nothing named")]
    [InlineData("x = 1", 1, "nothing named")]
    [InlineData("Type(\"a\" # 1)", 1, "no meaning")]
    [InlineData("n := 1.2.3", 1, "not a number")]
    public void Mistakes_are_found_before_anything_is_done(string macro, int line, string message)
    {
        var mistake = Fails(macro);
        Assert.Equal(line, mistake.Line);
        Assert.Contains(message, mistake.Message, StringComparison.Ordinal);
        Assert.Equal("", Text);
    }

    [Theory]
    [InlineData("\nMessage(x)", 2, "no value yet")]
    [InlineData("n := 1 / 0", 1, "divided by zero")]
    [InlineData("Type(1)", 1, "text is needed")]
    [InlineData("If 1\nEndIf", 1, "true or false")]
    [InlineData("Font(\"Arial\")\nFontSize(9999)", 2, "out of range")]
    [InlineData("Style(\"Nope\")", 1, "no style named")]
    [InlineData("AttributeOn(\"Nope\")", 1, "no attribute named")]
    [InlineData("n := 1e", 1, "should end here")]
    [InlineData("s := \"xxxxxxxxxx\"\nWhile true\ns := s + s\nEndWhile", 3, "too long")]
    [InlineData("n := 10\nWhile true\nn := n * n\nEndWhile", 3, "too large")]
    public void Problems_while_playing_say_where(string macro, int line, string message)
    {
        var problem = Fails(macro);
        Assert.Equal(line, problem.Line);
        Assert.Contains(message, problem.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Deep_nesting_is_refused_and_does_not_crash()
    {
        foreach (var (open, close) in new[] { ("(", ")"), ("-", ""), ("Not ", ""), ("Length(", ")") })
            Fails("n := " + string.Concat(Enumerable.Repeat(open, 100_000)) + "1" + string.Concat(Enumerable.Repeat(close, 100_000)));
        Fails(string.Concat(Enumerable.Repeat("If true\n", 100_000)));
        Fails("If true\n" + string.Concat(Enumerable.Repeat("ElseIf true\n", 100_000)));
        Fails("n := 1" + string.Concat(Enumerable.Repeat("+1", 100_000)));
        var random = new Random(3);
        string[] parts = ["If", "EndIf", "Else", "While", "EndWhile", "Repeat", "x", ":=", "(", ")", "\"a\"", "1", "+", "\n", ",", "Type", "Not", "Quit", "=", "//", "\"", "."];
        for (var n = 0; n < 3000; n++)
        {
            try { MacroProgram.Parse(string.Join(' ', Enumerable.Range(0, 30).Select(_ => parts[random.Next(parts.Length)])), form.Player); }
            catch (MacroException) { }
        }
    }

    [Fact]
    public void An_endless_macro_can_be_stopped()
    {
        form.Player.AskAfter = TimeSpan.FromMilliseconds(20);
        var asked = 0;
        form.Player.AskYesNo = _ => ++asked == 2;
        form.Player.Play("While true\nEndWhile\nType(\"never\")");
        Assert.Equal(2, asked);
        Assert.Equal("", Text);
    }

    [Fact]
    public void Asking_gives_the_answer_and_cancel_ends_the_macro()
    {
        form.Player.AskText = (question, first) => question == "Name?" ? first + "Lee" : null;
        form.Player.AskYesNo = _ => true;
        form.Player.Play("name := Ask(\"Name?\", \"Ann \")\nIf Confirm(\"Sure?\")\nType(name)\nEndIf\nx := Ask(\"More?\")\nType(\"never\")");
        Assert.Equal("Ann Lee", Text);
    }

    [Fact]
    public void Text_is_found_changed_and_formatted()
    {
        Open("one two one\nthree");
        form.Player.Play("""
            count := ReplaceAll("one", "one and one")
            PosDocTop
            If Find("two")
                AttributeOn("Bold")
                AttributeOn("Bold")   // it is already
                FontSize(20)
            EndIf
            PosDocBottom
            HardReturn(2)
            Type(Text(count) + " " + Text(PageCount()) + " " + Text(WordCount()))
            """);
        Assert.Equal("one and one two one and one\nthree\n\n2 1 8", Text);
        var doc = form.View.Document;
        var two = Enumerable.Range(0, doc.Count).First(i => doc.GetText(i, 3) == "two" && doc[i].IsChar);
        Assert.True(doc.StateAt(two).Has(Attr.Bold));
        Assert.Equal(20, doc.StateAt(two).FontSize);
        form.View.Undo();
        Assert.Equal("one two one\nthree", Text);
    }

    [Fact]
    public void Commands_run_by_name_and_undo_inside_a_macro_is_safe()
    {
        form.Player.Play("Type(\"a\")\nJustify.Center\nType(\"b\")\nEdit.Undo\nType(\"c\")");
        Assert.Equal("c", Text);
        form.View.Undo();
        Assert.Equal("", Text);
        form.Player.Play("Type(\"first\")\nfile.new\nType(\"second\")");
        Assert.Equal("second", Text);
        form.View.Undo();
        Assert.Equal("", Text);
        form.RunCommand("Window.Next");
        form.View.Document.Modified = false;
    }

    [Fact]
    public void What_is_recorded_plays_the_same()
    {
        form.StartRecording("Test");
        HeadlessRenderer.KeyDown(form, Keys.Control | Keys.B);
        form.View.TypeText("T");
        form.View.TypeText("eh");
        form.View.TypeText(" ");
        HeadlessRenderer.KeyDown(form, Keys.Control | Keys.B);
        HeadlessRenderer.KeyDown(form, Keys.Enter);
        foreach (var c in "say \"x\\y\"") form.View.TypeText(c.ToString());
        for (var n = 0; n < 3; n++) HeadlessRenderer.KeyDown(form, Keys.Left);
        HeadlessRenderer.KeyDown(form, Keys.Shift | Keys.Home);
        form.RunCommand("Justify.Right");
        form.SetFontSize(14);
        form.RunCommand("Spacing.Double");
        form.View.Find("say");
        form.RunCommand("Insert.Date");
        var macro = form.StopRecording();
        Assert.Equal("""
            // Test
            Font.Bold
            Type("Teh ")
            Font.Bold
            HardReturn
            Type("say \"x\\y\"")
            PosCharPrevious(3)
            SelectLineBeg
            Justify.Right
            FontSize(14)
            Spacing.Double
            Find("say")
            Insert.Date

            """.ReplaceLineEndings("\n"), macro);
        var made = form.View.Document.Slice(0, form.View.Document.Count);
        Assert.StartsWith("The ", Text, StringComparison.Ordinal);   // QuickCorrect works in both
        form.OpenDocument(new WpDocument(), "Again");
        form.PlayMacro("Test");
        Assert.Equal(made.Select(e => (e.Kind, e.Value)), form.View.Document.Slice(0, form.View.Document.Count).Select(e => (e.Kind, e.Value)));
    }

    [Fact]
    public void The_mouse_does_not_move_the_caret_while_recording()
    {
        Open("some words to click on");
        form.View.CaretIndex = 0;
        form.StartRecording("Mouse");
        for (var x = 250; x < 400; x += 30) HeadlessRenderer.Click(form, x, 280);
        Assert.Equal(0, form.View.CaretIndex);
        Assert.Null(form.StopRecording());   // nothing to save
        Assert.Empty(MacroStore.List());
    }

    [Fact]
    public void Replace_all_ends_when_the_new_text_has_the_old_in_it()
    {
        Open("a b a");
        Assert.Equal(2, form.View.ReplaceAll("a", "aa"));
        Assert.Equal("aa b aa", Text);
    }

    [Fact]
    public void Shift_and_tab_goes_to_the_cell_before()
    {
        form.View.InsertTable(2, 2);
        form.View.TypeText("1");
        HeadlessRenderer.KeyDown(form, Keys.Tab);
        form.View.TypeText("2");
        HeadlessRenderer.KeyDown(form, Keys.Shift | Keys.Tab);
        form.View.TypeText("x");
        Assert.Equal(["x1", "2"], Text.Split('\t').Take(2).Select(t => string.Concat(t.Order().Reverse())));
    }

    [Fact]
    public void Macros_are_kept_by_safe_names()
    {
        Assert.Equal("etcpasswd", MacroStore.Clean("../../etc/passwd".Replace("..", "", StringComparison.Ordinal)));
        Assert.Equal("etcpasswd", MacroStore.Clean("/etc/passwd"));
        Assert.DoesNotContain('/', MacroStore.Clean("../../x"));
        MacroStore.Save("b", "Quit");
        MacroStore.Save("A?", "Quit");
        Assert.Equal(["A", "b"], MacroStore.List());
        MacroStore.Delete("b");
        Assert.Equal(["A"], MacroStore.List());
        Assert.Throws<IOException>(() => MacroStore.Save("..", "x"));
    }

    [Fact]
    public void The_dialogs_list_and_check_macros()
    {
        MacroStore.Save("Heading", "Style(\"Heading 1\")\n");
        MacroStore.Save("Letter end", "HardReturn(2)\nType(\"Yours sincerely,\")\n");
        using var list = new MacrosDialog(form.Player, "Letter end");
        list.Show();
        Assert.Equal("Letter end", list.Selected);
        using var edit = new MacroEditDialog("Letter end", MacroStore.Load("Letter end"), form.Player);
        edit.Show();
        Assert.Equal("", edit.Status);
        edit.SourceBox.Text += "If true\n";
        Assert.Equal("Line 3: There is no EndIf for this line.", edit.Status);
        if (Shots is null) return;
        File.WriteAllBytes(Path.Combine(Shots, "macros.png"), HeadlessRenderer.CapturePng(list, list.Width, list.Height));
        File.WriteAllBytes(Path.Combine(Shots, "macroedit.png"), HeadlessRenderer.CapturePng(edit, edit.Width, edit.Height));
    }

    // Everything the editor offers is something a macro can say.
    [Fact]
    public void Every_shape_on_offer_is_understood()
    {
        foreach (var shape in form.Player.Shapes.Where(s => s.Split(' ')[0] is not ("If" or "While" or "Repeat"))) MacroProgram.Parse(shape, form.Player);
    }

    [Fact]
    public void The_example_in_the_documentation_works()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "docs", "macros.md"))) folder = folder.Parent;
        Assert.SkipWhen(folder is null, "The documentation is not beside the tests.");
        Open("Note: one. Note: two.");
        form.Player.Play(File.ReadAllText(Path.Combine(folder!.FullName, "docs", "macros.md")).Split("```")[1]);
        Assert.Equal(["Changed 2"], messages);
        var doc = form.View.Document;
        Assert.Equal("Note:Note:", string.Concat(Enumerable.Range(0, doc.Count).Where(i => doc[i].IsChar && doc.StateAt(i).Has(Attr.Bold)).Select(i => doc.GetText(i, 1))));
    }
}
