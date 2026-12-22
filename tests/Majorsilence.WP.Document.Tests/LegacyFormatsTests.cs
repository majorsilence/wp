using Majorsilence.WP.Document.Formats;
using Majorsilence.Wpd;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class LegacyFormatsTests
{
    /// <summary>A WP5 regression document, encrypted here with WordPerfect's XOR scheme (its own inverse).</summary>
    private static (byte[] Plain, byte[] Encrypted) Sample(string password)
    {
        var plain = File.ReadAllBytes(Path.Combine(TestSet.Root!, "WP5", "AUDI_AMP.wp"));
        var data = (byte[])plain.Clone();
        var key = password.ToUpperInvariant();
        for (var i = 16; i < data.Length; i++)
            data[i] ^= (byte)(key[(i - 16) % key.Length] ^ (byte)(key.Length + 1 + (i - 16)));
        var checkSum = new WpdEncryption(password, 16).GetCheckSum();
        data[12] = (byte)(checkSum >> 8);
        data[13] = (byte)checkSum;
        return (plain, data);
    }

    [Fact]
    public void An_encrypted_document_opens_with_its_password_only()
    {
        TestSet.RequireOrSkip();
        var (plain, encrypted) = Sample("secret");
        Assert.True(LegacyFormats.IsEncrypted(encrypted));
        Assert.False(LegacyFormats.IsEncrypted(plain));
        Assert.Equal(LegacyFormats.Read(plain).GetText(), LegacyFormats.Read(encrypted, "secret").GetText());
        Assert.Throws<InvalidDataException>(() => LegacyFormats.Read(encrypted, "wrong"));
        Assert.Throws<InvalidDataException>(() => LegacyFormats.Read(encrypted));
    }

    [Fact]
    public void Tables_and_footnotes_in_old_documents_become_tables_and_footnotes()
    {
        TestSet.RequireOrSkip();
        var table = LegacyFormats.Read(File.ReadAllBytes(Path.Combine(TestSet.Root!, "WP5", "timesro_mit_Tabelle.wp")));
        var start = Enumerable.Range(0, table.Count).Select(i => table[i]).First(e => e.Kind == CodeKind.TableStart);
        var cells = Enumerable.Range(0, table.Count).Count(i => table[i].Kind == CodeKind.Cell);
        Assert.True(cells > 0 && cells % (start.Value * start.TableRows) == 0, $"{cells} cells for {start.Value}x{start.TableRows}");

        var notes = LegacyFormats.Read(File.ReadAllBytes(Path.Combine(TestSet.Root!, "WP1", "notes.wpd")));
        Assert.Contains(Enumerable.Range(0, notes.Count), i => notes[i].Kind == CodeKind.Footnote && notes[i].NoteText.Length > 0);
    }
}
