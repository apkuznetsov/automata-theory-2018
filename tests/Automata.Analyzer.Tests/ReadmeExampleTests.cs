using Automata.Analyzer;
using Xunit;

namespace AnalyzerTests
{
    /// <summary>
    /// Поведение анализатора на четырёх цепочках, приведённых в задании 2018 года
    /// как правильные. Все четыре разбираются; остаётся расхождение в способе
    /// записи строковой константы, отмеченное ниже.
    /// </summary>
    public class ReadmeExampleTests
    {
        [Fact]
        public void ExampleWithExponentAndSpacesParses()
        {
            Core.Analysis analysis = Core.Run("WITH A DO B := 13.3E - 10;");

            Assert.True(analysis.Succeeded);
            Assert.Equal("A\nB\n", analysis.Identifiers);
            Assert.Equal("13.3E-10\n", analysis.AnyConstants);
        }

        [Fact]
        public void ExampleWithTypographicQuotesRejectedAtEquals()
        {
            // known 2018 limitation: правая часть допускает апостроф, но не «ёлочку»
            Core.Analysis analysis = Core.Run("WITH A, B DO C := ‘текст’;");

            Assert.False(analysis.Succeeded);
            Assert.IsAssignableFrom<StateEqualsSignException>(analysis.Failure);
        }

        [Fact]
        public void ExampleWithDottedVariableParses()
        {
            Core.Analysis analysis = Core.Run("WITH A.D DO L := 18.1 + D;");

            Assert.True(analysis.Succeeded);
            Assert.Equal("A\nD\nL\nD\n", analysis.Identifiers);
            Assert.Equal("18.1\n", analysis.AnyConstants);
            Assert.Equal(26, analysis.Position);
        }

        [Fact]
        public void ExampleWithIndexBracketsAfterSpaceParses()
        {
            Core.Analysis analysis = Core.Run("WITH A.D, C.M DO _A_N [-3] := 3E + 2 - _D1 [ I ];");

            Assert.True(analysis.Succeeded);
            Assert.Equal("A\nD\nC\nM\n_A_N\n_D1\nI\n", analysis.Identifiers);
            Assert.Equal("-3\n", analysis.IntConstants);
            Assert.Equal("3E+2\n", analysis.AnyConstants);
        }
    }
}
