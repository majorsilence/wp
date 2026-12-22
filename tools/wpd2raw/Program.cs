// Ported from libwpd (src/conv/raw/wpd2raw.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.

using Majorsilence.Wpd;
using Majorsilence.Wpd.Revenge;
using Majorsilence.Wpd.Streams;

const string Usage = """
    Usage: wpd2raw [OPTION] FILE

    Prints what is read from the WordPerfect document FILE.

      --callgraph        print only a score of how well the open and close calls pair up
      --password TEXT    the password of an encrypted document
      --help             show this text
    """;

var callGraph = false;
string? password = null, file = null;
for (var i = 0; i < args.Length; i++)
{
    if (args[i] == "--callgraph") callGraph = true;
    else if (args[i] == "--password" && i + 1 < args.Length) password = args[++i];
    else if (file is null && !args[i].StartsWith("--", StringComparison.Ordinal)) file = args[i];
    else
    {
        Console.WriteLine(Usage);
        return args[i] == "--help" ? 0 : 1;
    }
}

if (file is null)
{
    Console.Error.WriteLine(Usage);
    return 1;
}

RvngMemoryInputStream input;
try
{
    input = RvngMemoryInputStream.FromFile(file);
}
catch (Exception e) when (e is IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"ERROR: {e.Message}");
    return 1;
}

WpdResult result;
using (var generator = new RvngRawTextGenerator(Console.Out, callGraph))
    result = WpdDocument.Parse(input, generator, password);

if (result == WpdResult.Ok) return 0;
Console.Error.WriteLine($"ERROR: {result}");
return 1;
