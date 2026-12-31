using System;
using Automata.Analyzer;
using Xunit;

namespace AnalyzerTests
{
    /// <summary>
    /// Ветка знака в правой части: цифра продолжает число, иные символы
    /// разбираются состоянием. Ноль после знака остаётся отвергнутым —
    /// он не входит в ветку цифры ни в одном из двух состояний.
    /// </summary>
    public class SignedConstantTests
    {
        [Theory]
        [InlineData("WITH A DO B := -18;", "-18\n")]
        [InlineData("WITH A DO B := 13.3E-10;", "13.3E-10\n")]
        [InlineData("WITH A DO B := 2E+3;", "2E+3\n")]
        public void DigitAfterSignContinuesNumber(string input, string expectedConstant)
        {
            Core.Analysis analysis = Core.Run(input);

            Assert.True(analysis.Succeeded);
            Assert.Equal(expectedConstant, analysis.AnyConstants);
        }

        [Fact]
        public void MinusZeroRejected()
        {
            // known 2018 limitation: состояние знака принимает только 1..9
            Core.Analysis analysis = Core.Run("WITH A DO B := -0;");

            Assert.False(analysis.Succeeded);
            Assert.IsAssignableFrom<IsNotOneToNineException>(analysis.Failure);
        }

        [Fact]
        public void QuotedConstantWithTypographicQuotesRejectedAtEquals()
        {
            // known 2018 limitation: знак оператора допускает только апостроф,
            // типографская кавычка из текста задания уходит в отказ
            Core.Analysis analysis = Core.Run("WITH A DO B := ‘x’;");

            Assert.False(analysis.Succeeded);
            Assert.IsAssignableFrom<StateEqualsSignException>(analysis.Failure);
        }
    }
}
