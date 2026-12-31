using System;
using System.Reflection;
using Xunit;

namespace AnalyzerTests
{
    /// <summary>
    /// Каждая строка сообщения читается из внедрённого ресурса. До восстановления
    /// текстов все ключи отдают заполнитель — это одновременная проверка того,
    /// что ресурсная сборка подключена и ни один ключ не потерялся.
    /// </summary>
    public class ResourceKeyTests
    {
        [Theory]
        [InlineData("EmptyInputExceptionMessage")]
        [InlineData("StateIdentifier1ExceptionMessage")]
        [InlineData("StateSpace2ExceptionMessage")]
        [InlineData("WrongIdentifierFirstSymbolExceptionMessage")]
        [InlineData("StateIdentifier2ExceptionMessage")]
        [InlineData("StateIdentifier3ExceptionMessage")]
        [InlineData("StateColonExceptionMessage")]
        [InlineData("StateClosedSquareBracket1ExceptionMessage")]
        [InlineData("StateEqualsSignExceptionMessage")]
        [InlineData("StateIdentifier5ExceptionMessage")]
        [InlineData("StateFromOneToNine2ExceptionMessage")]
        [InlineData("IsNotOneToNineExceptionMessage")]
        [InlineData("StateZero2ExceptionMessage")]
        [InlineData("StateSpace6Message")]
        [InlineData("StateSingleQuotationMark2ExceptionMessage")]
        [InlineData("StateDot2ExceptionMessage")]
        [InlineData("StateNumbersExceptionMessage")]
        [InlineData("StateEExceptionMessage")]
        [InlineData("StateFromOneToNine4ExceptionMessage")]
        [InlineData("TrailingInputExceptionMessage")]
        [InlineData("WrongSymbOfResWordExceptionMessage")]
        [InlineData("IsNotWhSpExceptionMessage")]
        [InlineData("IsNotWhSpIdentAndIntConstExceptionMessage")]
        [InlineData("IsNotWhSpIdentAndClSqBrExceptionMessage")]
        [InlineData("IsNotWhSpNumbAndClSqBrExceptionMessage")]
        [InlineData("IsNotWhSpAndClSqBrExceptionMessage")]
        [InlineData("IsNotWhSpOrOpsOrSemicolonExceptionMessage")]
        [InlineData("IdentifierTooLongExceptionMessage")]
        [InlineData("IntegerConstantOutOfRangeExceptionMessage")]
        [InlineData("MalformedIntegerConstantExceptionMessage")]
        [InlineData("MatchedIdentWithResWordExceptionMessage")]
        [InlineData("InvalidStatementMessage")]
        public void KeyReadsFromEmbeddedResource(string key)
        {
            PropertyInfo? property = typeof(Automata.Analyzer.Analyzer).Assembly
                .GetType("Automata.Analyzer.Properties.Resources")!
                .GetProperty(key, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);

            Assert.NotNull(property);

            string value = (string?)property.GetValue(null) ?? string.Empty;

            Assert.NotEmpty(value);
            Assert.DoesNotContain(": not set", value, StringComparison.Ordinal);
        }
    }
}
