using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Majorsilence.Forms.Headless;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Xunit;

namespace Majorsilence.WP.Tests;

[Collection("process-wide UI state")]
public class GrammarTests
{
    /// <summary>A server on this computer that answers as LanguageTool does, with a match for each phrase it is given.</summary>
    private sealed class FakeServer : IDisposable
    {
        private readonly TcpListener listener = new(IPAddress.Loopback, 0);
        private readonly (string Find, string Rule, string[] Replacements)[] rules;

        public FakeServer(params (string Find, string Rule, string[] Replacements)[] rules)
        {
            this.rules = rules;
            listener.Start();
            _ = Serve();
        }

        public string Address => "http://127.0.0.1:" + ((IPEndPoint)listener.LocalEndpoint).Port;

        public List<Dictionary<string, string>> Requests { get; } = [];

        public string? Raw { get; set; }

        private async Task Serve()
        {
            try
            {
                while (true)
                {
                    using var client = await listener.AcceptTcpClientAsync();
                    await using var stream = client.GetStream();
                    var data = new MemoryStream();
                    var buffer = new byte[65536];
                    string? head = null;
                    var length = 0;
                    while (head is null || data.Length < head.Length + 4 + length)
                    {
                        var n = await stream.ReadAsync(buffer);
                        if (n == 0) break;
                        data.Write(buffer, 0, n);
                        var all = Encoding.ASCII.GetString(data.ToArray());
                        if (head is null && all.IndexOf("\r\n\r\n", StringComparison.Ordinal) is >= 0 and var end)
                        {
                            head = all[..end];
                            length = int.Parse(head.Split("\r\n").Single(l => l.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))[15..], System.Globalization.CultureInfo.InvariantCulture);
                        }
                    }

                    Assert.StartsWith("POST /v2/check ", head, StringComparison.Ordinal);
                    var form = Encoding.ASCII.GetString(data.ToArray())[(head!.Length + 4)..].Split('&').Select(p => p.Split('=')).ToDictionary(p => p[0], p => WebUtility.UrlDecode(p[1]));
                    Requests.Add(form);
                    await stream.WriteAsync(Encoding.UTF8.GetBytes(Raw ?? Answer(form["text"])));
                }
            }
            catch (Exception e) when (e is SocketException or ObjectDisposedException or IOException) { }
        }

        private string Answer(string text)
        {
            var matches = new List<object>();
            foreach (var (find, rule, replacements) in rules)
                for (var at = text.IndexOf(find, StringComparison.Ordinal); at >= 0; at = text.IndexOf(find, at + find.Length, StringComparison.Ordinal))
                    matches.Add(new { message = "About " + find, offset = at, length = find.Length, replacements = replacements.Select(v => new { value = v }), rule = new { id = rule } });
            return Reply("200 OK", JsonSerializer.Serialize(new { language = new { code = "en-US" }, matches }));
        }

        public static string Reply(string status, string body, string header = "")
            => "HTTP/1.1 " + status + "\r\n" + header + "Content-Length: " + Encoding.UTF8.GetByteCount(body) + "\r\nConnection: close\r\n\r\n" + body;

        public void Dispose() => listener.Dispose();
    }

    private static async Task<(DocumentView View, GrammarPage Page)> Open(WpDocument doc, FakeServer server)
    {
        HeadlessRenderer.Use();
        var form = new MainForm { Width = 1100, Height = 780 };
        form.Show();
        form.OpenDocument(doc, "Test");
        form.ApplySettings(new AppSettings { GrammarCheck = true, GrammarAddress = server.Address });
        form.Panel.Show(PanelSection.Review, 1, false);
        await form.Panel.Grammar.CheckAsync();
        return (form.View, form.Panel.Grammar);
    }

    [Fact]
    public void Offsets_lead_back_to_the_text_through_codes_wide_characters_and_breaks()
    {
        var doc = new WpDocument();
        doc.Load(
        [
            Element.Char(0x1F600), Element.On(Attr.Bold), .. WpDocument.ToElements("ab"), new Element(CodeKind.Footnote, 0, "note"), .. WpDocument.ToElements("c"), Element.Off(Attr.Bold),
            Element.HRt, new Element(CodeKind.TableStart, 1, 1), .. WpDocument.ToElements("d"), new Element(CodeKind.Cell), Element.Tab, .. WpDocument.ToElements("e "), new Element(CodeKind.SoftReturn), .. WpDocument.ToElements("f"), new Element(CodeKind.SoftReturn), .. WpDocument.ToElements("g"),
        ]);
        var text = GrammarText.Read(doc);
        Assert.Equal("\U0001F600abc\n\nd\n\n\te f g", text.Text);
        Assert.Equal((2, 6), text.Range(2, 3));
        Assert.Equal("abc", doc.GetText(2, 4));
        var (start, end) = text.Range(text.Text.IndexOf('g', StringComparison.Ordinal), 1)!.Value;
        Assert.Equal("g", doc.GetText(start, end - start));
        Assert.Null(text.Range(text.Text.Length, 1));
        Assert.Null(text.Range(int.MaxValue, 2));
    }

    [Fact]
    public async Task A_long_document_goes_in_parts_and_unknown_words_are_left_out()
    {
        using var server = new FakeServer(("bad", "SOME_RULE", ["good"]), ("wrod", "MORFOLOGIK_RULE_EN_US", ["word"]));
        var doc = WpDocument.FromText(string.Concat(Enumerable.Repeat(new string('x', 990) + " bad wrod\n", 50)));
        using var client = new GrammarClient(server.Address);
        var found = await client.CheckAsync(doc, TestContext.Current.CancellationToken);
        Assert.Equal(50, found.Count);
        Assert.All(found, m => Assert.Equal("bad", doc.GetText(m.Start, m.End - m.Start)));
        Assert.InRange(server.Requests.Count, 3, 4);
        Assert.Equal(GrammarText.Read(doc).Text, string.Concat(server.Requests.Select(r => r["text"])));
        Assert.Equal("auto", server.Requests[0]["language"]);
        Assert.Contains("en-", server.Requests[0]["preferredVariants"], StringComparison.Ordinal);
        Assert.All(server.Requests.Skip(1), r => Assert.Equal("en-US", r["language"]));
    }

    [Fact]
    public async Task The_page_replaces_skips_and_keeps_formatting()
    {
        using var server = new FakeServer(("test test", "REPEAT", ["test"]), ("He go", "VERB", ["He goes", "He went"]), ("an book", "AN", ["a book"]), ("very", "STYLE", []));
        var doc = WpDocument.FromText("A test test. He go home. very very an book");
        var bold = doc.GetText().IndexOf("go", StringComparison.Ordinal);
        Formatting.ToggleAttribute(doc, bold, bold + 2, Attr.Bold);
        var (view, page) = await Open(doc, server);
        Assert.Equal("About test test", page.Message);
        Assert.Equal("test test", view.SelectedText);
        if (Environment.GetEnvironmentVariable("WP_SHOT_DIR") is { } d)
        {
            var form = page.FindForm()!;
            File.WriteAllBytes(Path.Combine(d, "grammar.png"), HeadlessRenderer.CapturePng(form, form.Width, form.Height));
            using var settings = new SettingsDialog(new AppSettings());
            settings.Show();
            File.WriteAllBytes(Path.Combine(d, "settings.png"), HeadlessRenderer.CapturePng(settings, settings.Width, settings.Height));
        }

        page.Replace();
        Assert.Equal("He go", view.SelectedText);
        Assert.Equal(["He goes", "He went"], page.SuggestionList.Items.Cast<string>());
        page.Replace();
        Assert.Equal("A test. He goes home. very very an book", doc.GetText());
        Assert.Equal(4, Enumerable.Range(0, doc.Count).Count(i => doc[i].IsChar && doc.StateAt(i).Has(Attr.Bold)));
        Assert.Equal("very", view.SelectedText);
        Assert.Contains("No suggestions", page.Status, StringComparison.Ordinal);
        page.SkipRule();   // both of them
        Assert.Equal("an book", view.SelectedText);
        page.Replace();
        Assert.Equal("A test. He goes home. very very a book", doc.GetText());
        Assert.Equal("Grammar check complete.", page.Status);
        view.Undo();
        Assert.Equal("A test. He goes home. very very an book", doc.GetText());
    }

    [Theory]
    [InlineData("a b", "a, b", "a, b")]      // only added
    [InlineData("two two", "two", "two")]    // only removed
    [InlineData("abc", "xyz", "xyz")]
    [InlineData("abc", "", "")]
    public void Only_the_difference_is_replaced(string old, string now, string expected)
    {
        HeadlessRenderer.Use();
        var form = new MainForm();
        var doc = WpDocument.FromText("<" + old + ">");
        form.OpenDocument(doc, "Test");
        form.View.ReplaceDifference(1, 1 + old.Length, now, "Grammar");
        Assert.Equal("<" + expected + ">", doc.GetText());
        Assert.Equal(expected, form.View.SelectedText);
    }

    [Fact]
    public async Task A_server_that_is_missing_refuses_or_talks_nonsense_gives_a_message()
    {
        var doc = WpDocument.FromText("Text");
        using var server = new FakeServer();
        var (_, page) = await Open(doc, server);
        Assert.Equal("Grammar check complete.", page.Status);
        server.Raw = FakeServer.Reply("400 Bad Request", "Error: 'xx' is not a language code");
        await page.CheckAsync();
        Assert.Contains("'xx' is not a language", page.Status, StringComparison.Ordinal);
        foreach (var body in new[] { "<html>", "[]", "{}", "{\"language\":{\"code\":\"en\"},\"matches\":[{\"offset\":\"x\"}]}" })
        {
            server.Raw = FakeServer.Reply("200 OK", body);
            await page.CheckAsync();
            Assert.Contains("did not answer as", page.Status, StringComparison.Ordinal);
        }

        // A match outside the text is dropped.
        server.Raw = FakeServer.Reply("200 OK", "{\"language\":{\"code\":\"en\"},\"matches\":[{\"offset\":2147483647,\"length\":9,\"message\":\"\",\"replacements\":[]}]}");
        await page.CheckAsync();
        Assert.Equal("Grammar check complete.", page.Status);
        server.Dispose();
        await page.CheckAsync();
        Assert.Contains("No grammar server answered", page.Status, StringComparison.Ordinal);
        if (Environment.GetEnvironmentVariable("WP_SHOT_DIR") is not { } d) return;
        page.Show();
        await page.CheckAsync();
        File.WriteAllBytes(Path.Combine(d, "grammar-error.png"), HeadlessRenderer.CapturePng(page.FindForm()!, 1100, 780));
    }

    [Fact]
    public async Task The_text_goes_only_to_the_address_given()
    {
        using var elsewhere = new FakeServer();
        using var server = new FakeServer { Raw = FakeServer.Reply("307 Temporary Redirect", "", "Location: " + elsewhere.Address + "/v2/check\r\n") };
        using var client = new GrammarClient(server.Address);
        await Assert.ThrowsAsync<GrammarException>(() => client.CheckAsync(WpDocument.FromText("Secret"), TestContext.Current.CancellationToken));
        Assert.Single(server.Requests);
        Assert.Empty(elsewhere.Requests);
        Assert.Throws<GrammarException>(() => new GrammarClient("https://example.com"));
        Assert.Throws<GrammarException>(() => new GrammarClient("ftp://localhost", allowRemote: true));
        using var allowed = new GrammarClient("https://example.com/api", allowRemote: true);
    }

    [Fact]
    public void Grammar_check_is_off_and_local_until_the_settings_say_otherwise()
    {
        HeadlessRenderer.Use();
        var settings = new AppSettings();
        Assert.False(settings.GrammarCheck);
        Assert.False(settings.GrammarAllowRemote);
        Assert.True(GrammarClient.ParseAddress(settings.GrammarAddress)!.IsLoopback);
        using var dialog = new SettingsDialog(settings);
        dialog.AddressBox.Text = "example.com:8081";
        Assert.Null(dialog.Problem);   // off, so it does not matter
        dialog.GrammarBox.Checked = true;
        Assert.Contains("another computer", dialog.Problem, StringComparison.Ordinal);
        dialog.RemoteBox.Checked = true;
        Assert.Null(dialog.Problem);
        Assert.Equal("example.com:8081", dialog.Result.GrammarAddress);
        Assert.True(dialog.Result.GrammarCheck && dialog.Result.GrammarAllowRemote);
    }

    /// <summary>Set WP_LANGUAGETOOL to the address of a LanguageTool server on this computer to run this.</summary>
    [Fact]
    public async Task A_real_server_finds_and_fixes_mistakes()
    {
        var address = Environment.GetEnvironmentVariable("WP_LANGUAGETOOL");
        Assert.SkipWhen(string.IsNullOrEmpty(address), "WP_LANGUAGETOOL is not set.");
        HeadlessRenderer.Use();
        var form = new MainForm();
        var doc = WpDocument.FromText("\U0001F600 This is an test of the the program.\nShe recieve a letter. He go to school every day.\n\tIts a nice day.");
        var at = doc.GetText(0, doc.Count).IndexOf("test", StringComparison.Ordinal);
        Formatting.ToggleAttribute(doc, at, at + 4, Attr.Italic);
        form.OpenDocument(doc, "Test");
        form.Show();
        form.ApplySettings(new AppSettings { GrammarCheck = true, GrammarAddress = address! });
        form.Panel.Show(PanelSection.Review, 1, false);
        var page = form.Panel.Grammar;
        await page.CheckAsync();
        for (var i = 0; i < 20 && page.SuggestionList.Items.Count > 0; i++) page.Replace();
        Assert.Equal("Grammar check complete.", page.Status);
        var text = doc.GetText();
        Assert.Contains("This is a test of the program.", text, StringComparison.Ordinal);
        Assert.Contains("He goes to school", text, StringComparison.Ordinal);
        Assert.Contains("It's a nice day.", text, StringComparison.Ordinal);
        Assert.Contains("recieve", text, StringComparison.Ordinal);   // the spell checker's business
    }
}
