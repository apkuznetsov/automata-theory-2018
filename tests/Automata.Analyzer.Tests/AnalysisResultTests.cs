using System;
using Automata.Analyzer;
using Xunit;

namespace AnalyzerTests
{
    /// <summary>
    /// Публичная граница разбора: результат вместо набора выходных параметров
    /// и вместо отказов среды выполнения.
    /// </summary>
    public class AnalysisResultTests
    {
        [Fact]
        public void SuccessfulChainReportsTablesAsLists()
        {
            AnalysisResult result = Analyzer.Analyze("WITH A.D, C.M DO _A_N [-3] := 3E + 2 - _D1 [ I ];");

            Assert.True(result.Success);
            Assert.Null(result.ErrorKind);
            Assert.Equal(new[] { "A", "D", "C", "M", "_A_N", "_D1", "I" }, result.Identifiers);
            Assert.Equal(new[] { "-3" }, result.IntConstants);
            Assert.Equal(new[] { "3E+2" }, result.OtherConstants);
        }

        [Fact]
        public void ChainWithoutSemicolonReportsFailureWithoutException()
        {
            AnalysisResult result = Analyzer.Analyze("WITH A DO B := 1");

            Assert.False(result.Success);
            Assert.Null(result.ErrorKind);
            Assert.Equal(new[] { "A", "B" }, result.Identifiers);
        }

        [Fact]
        public void EmptyInputReportsDomainFailureWithPosition()
        {
            AnalysisResult result = Analyzer.Analyze(string.Empty);

            Assert.False(result.Success);
            Assert.Equal("EmptyInput", result.ErrorKind);
            Assert.Equal(0, result.ErrorPosition);
            Assert.False(string.IsNullOrEmpty(result.ErrorMessage));
        }

        [Theory]
        [InlineData("WITH A DO B := -0;")]
        [InlineData("WITH A DO B := ‘текст’;")]
        [InlineData("WITH A DO VERYLONGIDENT := 1;")]
        [InlineData("WITH A DO B := 1; junk")]
        [InlineData("WITH A DO B[32768] := 1;")]
        public void RejectedChainReportsKindAndPosition(string input)
        {
            AnalysisResult result = Analyzer.Analyze(input);

            Assert.False(result.Success);
            Assert.NotNull(result.ErrorKind);
            Assert.NotNull(result.ErrorMessage);
            Assert.InRange(result.ErrorPosition, 0, input.Length);
        }

        [Fact]
        public void FailureCarriesPartialTablesUpToRejection()
        {
            AnalysisResult result = Analyzer.Analyze("WITH A, B DO C := -0;");

            Assert.False(result.Success);
            Assert.Equal("IsNotOneToNine", result.ErrorKind);
            Assert.Equal(new[] { "A", "B", "C" }, result.Identifiers);
        }

        [Fact]
        public void FailureExposesPositionOnBaseClass()
        {
            var failure = Record.Exception(() => Analyzer.Analyze("WITH A DO B := -18;"));

            // границы публичного API не бросают: отказ возвращётся результатом
            Assert.Null(failure);

            try
            {
                Analyzer.Analyze("WITH A DO B := -0;", out int position, out _, out _, out _);
            }
            catch (AnalyzerException e)
            {
                Assert.InRange(e.Position, -1, 30);
                Assert.Equal("IsNotOneToNine", e.Kind);
                return;
            }

            Assert.Fail("ожидался отказ базового разбора");
        }

        [Fact]
        public void NullInputIsRejectedAsArgument()
        {
            Assert.Throws<ArgumentNullException>(() => Analyzer.Analyze(null!));
        }
    }
}
