using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class EquationTests
{
    public static TheoryData<string> Samples => new(
        @"x = \frac{-b \pm \sqrt{b^2-4ac}}{2a}",
        @"\sum_{i=1}^{n} i^2 = \frac{n(n+1)(2n+1)}{6}",
        @"\int_0^\infty e^{-x^2}\,dx = \frac{\sqrt{\pi}}{2}",
        @"\lim_{x \to 0} \frac{\sin x}{x} = 1",
        @"f(x) = \begin{cases} x & \text{if } x \ge 0 \\ -x & \text{otherwise} \end{cases}",
        @"\begin{pmatrix} a & b \\ c & d \end{pmatrix}^{-1} \ne \left[ \frac12 \right)",
        @"\begin{aligned} a &= b + 3.14 \\ &= c \end{aligned}",
        @"\hat{x} + \vec{v}' + \overline{AB} + \sqrt[3]{y} + \binom{n}{k} \in \mathbf{R}_{10}^{2 3}",
        @"\left| x \right| \{1, 2\} \mathrm{d}x \oint f \quad 50\% \to \text{a \{b\} \\ c}",
        "\\prod_k {a+b}^2 \u4e2d \\operatorname{rank} A");

    private static string Normal(string source)
    {
        var (root, error) = Equation.Parse(source);
        Assert.Null(error);
        return Equation.ToSource(root);
    }

    [Theory]
    [MemberData(nameof(Samples))]
    public void Source_is_the_same_after_it_is_written_and_read(string source)
    {
        var once = Normal(source);
        Assert.Equal(once, Normal(once));
        Assert.Equal(Equation.PlainText(Equation.Parse(source).Root), Equation.PlainText(Equation.Parse(once).Root));
    }

    [Theory]
    [MemberData(nameof(Samples))]
    public void Docx_odt_and_mathml_give_the_equation_back(string source)
    {
        var doc = WpDocument.FromText("Then  holds");
        doc.Insert(5, new Element(CodeKind.Equation, 0, new EquationData(source, false)));
        doc.Insert(doc.Count, Element.HRt);
        doc.Insert(doc.Count, new Element(CodeKind.Equation, 0, new EquationData(source)));
        foreach (var back in new[] { DocxFormat.Read(DocxFormat.Write(doc)), OdtFormat.Read(OdtFormat.Write(doc)) })
        {
            var found = Enumerable.Range(0, back.Count).Select(i => back[i].Data).OfType<EquationData>().ToList();
            Assert.Equal([false, true], found.Select(f => f.Display));
            Assert.All(found, f => Assert.Equal(Normal(source), Normal(f.Source)));
            Assert.Equal("Then  holds\n", back.GetText());
        }

        // Without the source kept beside it, as another program leaves it.
        var math = EquationXml.ToMathMl(new EquationData(source));
        math.Descendants(EquationXml.Ml + "annotation").Remove();
        var read = EquationXml.FromMathMl(math).Source;
        Assert.Null(Equation.Parse(read).Error);
        Assert.Equal(Equation.PlainText(Equation.Parse(source).Root).Replace(" ", "", StringComparison.Ordinal), Equation.PlainText(Equation.Parse(read).Root).Replace(" ", "", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(@"\frac{a", "missing")]
    [InlineData(@"\frac{a}", "missing")]
    [InlineData(@"x^", "missing")]
    [InlineData(@"\nosuch x", "not known")]
    [InlineData(@"a } b", "without its beginning")]
    [InlineData(@"\right) x", "without its beginning")]
    [InlineData(@"\left( x", "no \\right")]
    [InlineData(@"\begin{matrix} a & b", "no \\end")]
    [InlineData(@"\begin", "braces")]
    [InlineData(@"x^2^3", "two superscripts")]
    [InlineData(@"\", "nothing after")]
    public void Mistakes_are_explained_and_the_rest_is_still_shown(string source, string says)
    {
        var (root, error) = Equation.Parse(source);
        Assert.Contains(says, error, StringComparison.Ordinal);
        Equation.ToSource(root);
        EquationXml.ToMathMl(new EquationData(source));
    }

    [Fact]
    public void Any_text_at_all_can_be_read()
    {
        var random = new Random(7);
        string[] parts = ["{", "}", "\\", "^", "_", "&", "\\\\", "\\left", "\\right", "(", ")", "[", "]", "\\begin{matrix}", "\\end{matrix}", "\\frac", "\\sqrt", "x", "1", " ", "'", "\\text", "\\sum", "\ud835", "~", "\\hat", "."];
        for (var n = 0; n < 5000; n++)
        {
            var source = string.Concat(Enumerable.Range(0, random.Next(1, 14)).Select(_ => parts[random.Next(parts.Length)]));
            var (root, error) = Equation.Parse(source);
            if (error is not null) continue;
            var written = Equation.ToSource(root);
            Assert.True(Equation.Parse(written).Error is null, source + " became " + written);
        }

        Assert.Equal("x\\ ", Equation.Tidy(" x\\ \n "));
        Assert.Equal("x\\\\", Equation.Tidy("x\\\\ "));
        Assert.NotNull(Equation.Parse(new string('{', 100_000)).Error);
        // Each way one thing can hold another, far deeper than anyone types: a file must not be able to crash the program.
        foreach (var part in new[] { "\\sqrt", "\\sqrt[", "\\hat", "\\frac", "\\mathbf", "\\left(", "\\begin{matrix}", "x^{" })
            Assert.NotNull(Equation.Parse(string.Concat(Enumerable.Repeat(part, 100_000))).Error);
        var nested = new XElement(EquationXml.M + "r", new XElement(EquationXml.M + "t", "x"));
        for (var n = 0; n < 300; n++) nested = new XElement(EquationXml.M + (n % 2 == 0 ? "limLow" : "rad"), new XElement(EquationXml.M + "e", nested));
        Equation.ToSource(EquationXml.FromOffice(new XElement(EquationXml.M + "oMath", nested)));
        Assert.NotNull(Equation.Parse(string.Concat(Enumerable.Repeat("x^", 100_000))).Error);
    }

    [Fact]
    public void Equations_word_makes_are_read()
    {
        // As Word writes them: runs of several characters, properties left out, slanted Unicode letters, m:func and m:eqArr.
        const string M = "xmlns:m=\"http://schemas.openxmlformats.org/officeDocument/2006/math\"";
        string Read(string inside) => Equation.ToSource(EquationXml.FromOffice(XElement.Parse($"<m:oMath {M}>{inside}</m:oMath>")));
        Assert.Equal("a+2b=10", Read("<m:r><m:t>a+2b=10</m:t></m:r>"));
        Assert.Equal(@"\int _{0}^{1}x", Read("<m:nary><m:naryPr><m:limLoc m:val=\"subSup\"/><m:ctrlPr/></m:naryPr><m:sub><m:r><m:t>0</m:t></m:r></m:sub><m:sup><m:r><m:t>1</m:t></m:r></m:sup><m:e><m:r><m:t>\U0001D465</m:t></m:r></m:e></m:nary>"));
        Assert.Equal(@"\sin x", Read("<m:func><m:fName><m:r><m:rPr><m:sty m:val=\"p\"/></m:rPr><m:t>sin</m:t></m:r></m:fName><m:e><m:r><m:t>x</m:t></m:r></m:e></m:func>"));
        Assert.Equal(@"\left( \frac{1}{2}\right)", Read("<m:d><m:e><m:f><m:num><m:r><m:t>1</m:t></m:r></m:num><m:den><m:r><m:t>2</m:t></m:r></m:den></m:f></m:e></m:d>"));
        Assert.Equal(@"\begin{aligned}x & =1 \\ y & =2\end{aligned}", Read("<m:eqArr><m:e><m:r><m:t>x&amp;=1</m:t></m:r></m:e><m:e><m:r><m:t>y&amp;=2</m:t></m:r></m:e></m:eqArr>"));
    }

    [Fact]
    public void Redaction_takes_out_an_equation_that_names_what_must_go()
    {
        var doc = WpDocument.FromText("ab");
        doc.Insert(1, new Element(CodeKind.Equation, 0, new EquationData(@"\text{Smith} = 2")));
        doc.Insert(1, new Element(CodeKind.Equation, 0, new EquationData("x^2")));
        var (clean, places) = Redaction.Apply(doc, new RedactionOptions { Words = ["smith"] });
        Assert.Equal(1, places);
        Assert.Equal("x^2", Assert.Single(Enumerable.Range(0, clean.Count).Select(i => clean[i].Data).OfType<EquationData>()).Source);
    }

    [Fact]
    public void Docx_uses_office_math_and_an_ebook_says_it_has_mathml()
    {
        var doc = WpDocument.FromText("a");
        doc.Insert(1, new Element(CodeKind.Equation, 0, new EquationData("x^2")));
        static string Entry(byte[] zip, string name)
        {
            using var archive = new ZipArchive(new MemoryStream(zip));
            using var reader = new StreamReader(archive.GetEntry(name)!.Open(), Encoding.UTF8);
            return reader.ReadToEnd();
        }

        Assert.Contains("<m:sSup>", Entry(DocxFormat.Write(doc), "word/document.xml"), StringComparison.Ordinal);
        Assert.Contains("properties=\"mathml\"", Entry(EpubFormat.Write(doc, new EpubInfo("T")), "EPUB/package.opf"), StringComparison.Ordinal);
    }
}
