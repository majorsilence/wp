using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class WpEquationLanguageTests
{
    [Theory]
    [InlineData("x~=~{-b} over {2a}", @"x \  = \  \frac{- b}{2 a}")]
    [InlineData("a over U4", @"\frac{a}{U4}")]
    [InlineData("S_h_S", "{S_{h}}_{S}")]
    [InlineData("P_r = n over {8 lambda ^2 r^2}", @"P_{r} = \frac{n}{8 \lambda^{2} r^{2}}")]
    [InlineData("{1/2 RI^2}", "{1 / 2 RI^{2}}")]
    [InlineData("DELTA phi sin theta", @"\Delta \phi \sin \theta")]
    [InlineData("left [ x over y right ]", @"\left[ \frac{x}{y} \right]")]
    [InlineData("left lbrace a right .", @"\left\{ a \right.")]
    [InlineData("sqrt {a^2 + 1}", @"\sqrt{a^{2} + 1}")]
    [InlineData("int from 0 to infinity f(x) dx", @"\int_{0}^{\infty} f ( x ) dx")]
    [InlineData("matrix {a & b # c & d}", @"\begin{matrix}a & b \\ c & d\end{matrix}")]
    [InlineData("stack{alignl a # alignl b}", @"\begin{matrix}a \\ b\end{matrix}")]
    [InlineData("SCALESYM 200 int 50%", @"\int 50 \%")]
    public void WordPerfects_language_becomes_the_editors(string source, string expected) =>
        Assert.Equal(expected, WpEquationLanguage.ToEditor(source));

    [Theory]
    [InlineData("} right over { left ( sqrt ^ _ &")]
    [InlineData("over over over")]
    [InlineData("{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{{")]
    public void Broken_equations_are_translated_without_failing(string source) => Assert.NotNull(WpEquationLanguage.ToEditor(source));
}
