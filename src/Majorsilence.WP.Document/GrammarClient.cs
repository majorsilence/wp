using System.Globalization;
using System.Text.Json;

namespace Majorsilence.WP.Document;

/// <summary>Something a grammar checker found, as element indices into the document.</summary>
/// <param name="Start">The index of its first element.</param>
/// <param name="End">The index after its last element.</param>
/// <param name="Text">The text it is about.</param>
/// <param name="Message">What is wrong.</param>
/// <param name="Replacements">What could stand there instead, best first; may be empty.</param>
/// <param name="Rule">The identifier of the rule that found it.</param>
public sealed record GrammarMatch(int Start, int End, string Text, string Message, IReadOnlyList<string> Replacements, string Rule);

/// <summary>The grammar server could not be used; the message says why, for the user.</summary>
public sealed class GrammarException : Exception
{
    /// <summary>Creates the exception.</summary>
    public GrammarException() { }

    /// <summary>Creates the exception with a message for the user.</summary>
    public GrammarException(string message) : base(message) { }

    /// <summary>Creates the exception with a message for the user and its cause.</summary>
    public GrammarException(string message, Exception innerException) : base(message, innerException) { }
}

/// <summary>
/// Checks grammar with a LanguageTool server (https://languagetool.org), which the user runs. The text of the document is sent
/// to the server's address and nowhere else: redirections are not followed, and a local address never goes through a proxy.
/// </summary>
public sealed class GrammarClient : IDisposable
{
    /// <summary>The address a LanguageTool server has when started as its documentation describes.</summary>
    public const string DefaultAddress = "http://localhost:8081";

    /// <summary>The language setting that lets the server work the language out from the text.</summary>
    public const string AutoLanguage = "auto";

    private const int PartSize = 20_000;
    private const int MaxReplacements = 15;

    // The languages whose spelling and rules differ by country; the server refuses a country it does not know.
    private static readonly string[] Variants = ["en-US", "en-GB", "en-CA", "en-AU", "en-NZ", "en-ZA", "de-DE", "de-AT", "de-CH", "pt-PT", "pt-BR"];

    private readonly HttpClient http;
    private readonly Uri address;
    private readonly string language;

    /// <summary>Creates a client.</summary>
    /// <param name="address">The server's address, such as http://localhost:8081.</param>
    /// <param name="language">A language tag such as en-GB, or "auto".</param>
    /// <param name="allowRemote">Whether the text may be sent to another computer.</param>
    /// <exception cref="GrammarException">The address cannot be used, or is another computer's and that is not allowed.</exception>
    public GrammarClient(string address, string language = AutoLanguage, bool allowRemote = false)
    {
        this.address = ParseAddress(address) ?? throw new GrammarException("\"" + address + "\" is not the address of a server. Use one such as " + DefaultAddress + ".");
        if (!this.address.IsLoopback && !allowRemote) throw new GrammarException(this.address.Host + " is another computer, and sending it the text of your documents is not allowed in Tools > Settings.");
        this.language = string.IsNullOrWhiteSpace(language) ? AutoLanguage : language.Trim();
        http = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false, UseProxy = !this.address.IsLoopback, ConnectTimeout = TimeSpan.FromSeconds(10) })
        {
            Timeout = TimeSpan.FromMinutes(2),   // a server's first check loads its rules
            MaxResponseContentBufferSize = 64 * 1024 * 1024,
        };
    }

    /// <summary>Reads a server address, with http:// assumed when no scheme is given; null when it is not one.</summary>
    public static Uri? ParseAddress(string text)
    {
        text = text.Trim();
        if (!text.Contains("://", StringComparison.Ordinal)) text = "http://" + text;
        if (!Uri.TryCreate(text.TrimEnd('/') + "/", UriKind.Absolute, out var uri)) return null;
        return uri.Scheme is "http" or "https" && uri.Host.Length > 0 && uri.Query.Length == 0 && uri.Fragment.Length == 0 && uri.UserInfo.Length == 0 ? uri : null;
    }

    /// <summary>Checks a document's body text. Unknown words are left to the spell checker.</summary>
    /// <exception cref="GrammarException">The server could not be reached or did not answer as it should.</exception>
    public async Task<IReadOnlyList<GrammarMatch>> CheckAsync(WpDocument doc, CancellationToken cancel = default)
    {
        var text = GrammarText.Read(doc);
        var result = new List<GrammarMatch>();
        var tag = language;
        foreach (var (offset, part) in text.Parts(PartSize))
        {
            var body = await PostAsync(part, tag, cancel);
            try
            {
                using var json = JsonDocument.Parse(body);
                // The rest of the document is in the language of its beginning.
                if (tag == AutoLanguage) tag = json.RootElement.GetProperty("language").GetProperty("code").GetString() ?? tag;
                foreach (var m in json.RootElement.GetProperty("matches").EnumerateArray())
                    if (Read(m, text, offset) is { } match) result.Add(match);
            }
            catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
            {
                throw new GrammarException("The program at " + address.Authority + " did not answer as a LanguageTool server does.", e);
            }
        }

        return [.. result.OrderBy(m => m.Start).ThenBy(m => m.End)];
    }

    private static GrammarMatch? Read(JsonElement m, GrammarText text, int offset)
    {
        var rule = m.TryGetProperty("rule", out var r) ? r.GetProperty("id").GetString() ?? "" : "";
        // These are the server's dictionary look-ups. Its other rules of type "misspelling" are real ones, such as its/it's.
        if (rule.Contains("MORFOLOGIK", StringComparison.Ordinal) || rule.Contains("HUNSPELL", StringComparison.Ordinal) || rule.Contains("SPELLER_RULE", StringComparison.Ordinal)) return null;
        var start = m.GetProperty("offset").GetInt32();
        var length = m.GetProperty("length").GetInt32();
        if (start < 0 || length <= 0 || start > text.Text.Length - offset || text.Range(offset + start, length) is not var (from, to)) return null;
        var replacements = m.GetProperty("replacements").EnumerateArray().Take(MaxReplacements).Select(x => x.GetProperty("value").GetString() ?? "").ToList();
        return new GrammarMatch(from, to, text.Text.Substring(offset + start, length), m.GetProperty("message").GetString() ?? "", replacements, rule);
    }

    private async Task<string> PostAsync(string text, string tag, CancellationToken cancel)
    {
        var fields = new Dictionary<string, string> { ["text"] = text, ["language"] = tag };
        if (tag == AutoLanguage) fields["preferredVariants"] = PreferredVariants(CultureInfo.CurrentCulture.Name);
        try
        {
            using var content = new FormUrlEncodedContent(fields);
            using var response = await http.PostAsync(new Uri(address, "v2/check"), content, cancel);
            var body = await response.Content.ReadAsStringAsync(cancel);
            if (response.IsSuccessStatusCode) return body;
            // The server explains a refusal, such as an unknown language, in a line of text.
            var reason = body.StartsWith("Error: ", StringComparison.Ordinal) ? body["Error: ".Length..].Split('\n')[0] : "it answered with status " + ((int)response.StatusCode).ToString(CultureInfo.InvariantCulture);
            throw new GrammarException("The grammar server refused the text: " + (reason.Length > 160 ? reason[..160] + "..." : reason));
        }
        catch (HttpRequestException e)
        {
            throw new GrammarException("No grammar server answered at " + address.Authority + ". Start LanguageTool there, or change the address in Tools > Settings.", e);
        }
        catch (OperationCanceledException e) when (!cancel.IsCancellationRequested)
        {
            throw new GrammarException("The grammar server at " + address.Authority + " took too long to answer.", e);
        }
    }

    /// <summary>Gets the country variants to assume for a detected language: the user's own where it is one, else the first of each.</summary>
    internal static string PreferredVariants(string culture)
        => string.Join(',', Variants.GroupBy(v => v[..2]).Select(g => g.FirstOrDefault(v => v == culture) ?? g.First()));

    /// <inheritdoc/>
    public void Dispose() => http.Dispose();
}
