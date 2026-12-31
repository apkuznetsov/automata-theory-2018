using System;
using Automata.Analyzer;
using Xunit;

namespace AnalyzerTests
{
    /// <summary>
    /// Сбор таблиц идентификаторов и констант. Границы токена вычисляются
    /// по накопителю, а не по числу пройденных символов, поэтому текст
    /// каждого токена извлекается целиком и проверки идентификаторов работают
    /// для всех позиций, а не только для первой.
    /// </summary>
    public class TableExtractionTests
    {
        [Fact]
        public void TwoIdentifierChainBuildsTables()
        {
            Core.Analysis analysis = Core.Run("WITH A DO B := 1;");

            Assert.True(analysis.Succeeded);
            Assert.Equal("A\nB\n", analysis.Identifiers);
            Assert.Equal(string.Empty, analysis.IntConstants);
            Assert.Equal("1\n", analysis.AnyConstants);
            Assert.Equal(17, analysis.Position);
        }

        [Fact]
        public void ChainWithThreeIdentifiersBuildsTables()
        {
            Core.Analysis analysis = Core.Run("WITH A, B DO C := 1;");

            Assert.True(analysis.Succeeded);
            Assert.Equal("A\nB\nC\n", analysis.Identifiers);
        }

        [Fact]
        public void TablesHoldOneValuePerLine()
        {
            Core.Analysis analysis = Core.Run("WITH A.D DO L := 18.1 + D;");

            Assert.True(analysis.Succeeded);
            Assert.Equal(new[] { "A", "D", "L", "D", string.Empty },
                analysis.Identifiers.Split('\n'));
        }

        [Fact]
        public void IntegerInRightHandPartGoesToAnyConstantTable()
        {
            // Целочисленная константа правой части не проходит проверку диапазона
            // -32768..32767: диапазон относится к константам в квадратных скобках.
            Core.Analysis analysis = Core.Run("WITH A DO B := 32768;");

            Assert.True(analysis.Succeeded);
            Assert.Equal("32768\n", analysis.AnyConstants);
            Assert.Equal(string.Empty, analysis.IntConstants);
        }

        [Fact]
        public void MissingSemicolonReturnsFalseWithoutThrow()
        {
            Core.Analysis analysis = Core.Run("WITH A DO B := 1");

            Assert.Null(analysis.Failure);
            Assert.False(analysis.Succeeded);
            Assert.Equal("A\nB\n", analysis.Identifiers);
        }

        [Fact]
        public void LongIdentifierRejectedAsTooLong()
        {
            Core.Analysis analysis = Core.Run("WITH A DO VERYLONGIDENT := 1;");

            Assert.IsAssignableFrom<IdentifierTooLongException>(analysis.Failure);
        }

        [Fact]
        public void IdentifierMatchingReservedWordRejected()
        {
            Core.Analysis analysis = Core.Run("WITH DO DO := 1;");

            Assert.NotNull(analysis.Failure);
            Assert.Equal("MatchedIdentWithResWordException", analysis.Failure.GetType().Name);
            Assert.Contains("словом «DO»", analysis.Failure.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void LaterIdentifierMatchingReservedWordRejected()
        {
            Core.Analysis analysis = Core.Run("WITH A, DO DO X := 1;");

            Assert.Equal("MatchedIdentWithResWordException", analysis.Failure?.GetType().Name);
        }

        [Fact]
        public void TrailingInputAfterSemicolonRejected()
        {
            Core.Analysis analysis = Core.Run("WITH A DO B := 1; junk");

            var failure = Assert.IsAssignableFrom<TrailingInputException>(analysis.Failure);
            Assert.Contains("точк", failure.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void EmptyInputIsRejectedBeforeReadingSymbols()
        {
            Core.Analysis analysis = Core.Run(string.Empty);

            Assert.IsAssignableFrom<EmptyInputException>(analysis.Failure);
        }

        [Fact]
        public void IndexBracketRightAfterIdentifierAccepted()
        {
            Core.Analysis analysis = Core.Run("WITH A DO B[3] := 1;");

            Assert.True(analysis.Succeeded);
            Assert.Contains("3", analysis.IntConstants, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData("WITH A DO B [3] := 1;", "3\n")]
        [InlineData("WITH A DO B [-3] := 1;", "-3\n")]
        public void IndexBracketAfterSpaceAccepted(string input, string expectedInt)
        {
            Core.Analysis analysis = Core.Run(input);

            Assert.True(analysis.Succeeded);
            Assert.Equal(expectedInt, analysis.IntConstants);
        }

        [Theory]
        [InlineData("WITH A DO B [32768] := 1;")]
        [InlineData("WITH A, B DO C [I J] := 1;")]
        public void IndexBracketAfterSpaceStillChecked(string input)
        {
            Core.Analysis analysis = Core.Run(input);

            Assert.False(analysis.Succeeded);
        }

        [Fact]
        public void IndexBracketInRightHandPartAccepted()
        {
            Core.Analysis analysis = Core.Run("WITH A DO B := 1 [2];");

            Assert.True(analysis.Succeeded);
            Assert.Equal("2\n", analysis.IntConstants);
        }

        [Theory]
        [InlineData("WITH A, B DO C[32767] := 1;")]
        [InlineData("WITH A, B DO C[-32768] := 1;")]
        public void BracketedConstantWithinRangeAccepted(string input)
        {
            Core.Analysis analysis = Core.Run(input);

            Assert.True(analysis.Succeeded);
        }

        [Theory]
        [InlineData("WITH A, B DO C[32768] := 1;")]
        [InlineData("WITH A, B DO C[-32769] := 1;")]
        public void BracketedConstantOutsideRangeRejected(string input)
        {
            Core.Analysis analysis = Core.Run(input);

            Assert.IsAssignableFrom<IntegerConstantOutOfRangeException>(analysis.Failure);
        }

        [Fact]
        public void BracketedIdentifierGoesToIdentifierTable()
        {
            Core.Analysis analysis = Core.Run("WITH A, B DO C[I] := 1;");

            Assert.True(analysis.Succeeded);
            Assert.Equal("A\nB\nC\nI\n", analysis.Identifiers);
            Assert.Equal(string.Empty, analysis.IntConstants);
        }
    }
}
