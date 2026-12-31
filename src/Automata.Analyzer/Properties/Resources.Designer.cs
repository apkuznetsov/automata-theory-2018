#nullable enable

using System.Globalization;
using System.Resources;

namespace Automata.Analyzer.Properties
{
    /// <summary>
    /// Хранитель текстов сообщений об ошибках синтаксического анализа.
    /// Класс написан вручную (не порождается генератором) и читает строки
    /// из внедрённого ресурса <c>Automata.Analyzer.Resources.resources</c>.
    /// Языком по умолчанию является русский; английская версия подключается
    /// сателлитной сборкой <c>Resources.en</c>.
    /// </summary>
    public static class Resources
    {
        private const string ResourceName = "Automata.Analyzer.Resources";

        private static readonly ResourceManager Manager =
            new ResourceManager(ResourceName, typeof(Resources).Assembly);

        /// <summary>
        /// Культура, для которой читаются сообщения. <see langword="null"/> — CurrentUICulture системы.
        /// </summary>
        public static CultureInfo? Culture { get; set; }

        private static string Get(string key)
        {
            return Manager.GetString(key, Culture) ?? key;
        }

        public static string EmptyInputExceptionMessage => Get(nameof(EmptyInputExceptionMessage));
        public static string StateIdentifier1ExceptionMessage => Get(nameof(StateIdentifier1ExceptionMessage));
        public static string StateSpace2ExceptionMessage => Get(nameof(StateSpace2ExceptionMessage));
        public static string WrongIdentifierFirstSymbolExceptionMessage => Get(nameof(WrongIdentifierFirstSymbolExceptionMessage));
        public static string StateIdentifier2ExceptionMessage => Get(nameof(StateIdentifier2ExceptionMessage));
        public static string StateIdentifier3ExceptionMessage => Get(nameof(StateIdentifier3ExceptionMessage));
        public static string StateColonExceptionMessage => Get(nameof(StateColonExceptionMessage));
        public static string StateClosedSquareBracket1ExceptionMessage => Get(nameof(StateClosedSquareBracket1ExceptionMessage));
        public static string StateEqualsSignExceptionMessage => Get(nameof(StateEqualsSignExceptionMessage));
        public static string StateIdentifier5ExceptionMessage => Get(nameof(StateIdentifier5ExceptionMessage));
        public static string StateFromOneToNine2ExceptionMessage => Get(nameof(StateFromOneToNine2ExceptionMessage));
        public static string IsNotOneToNineExceptionMessage => Get(nameof(IsNotOneToNineExceptionMessage));
        public static string StateZero2ExceptionMessage => Get(nameof(StateZero2ExceptionMessage));
        public static string StateSpace6Message => Get(nameof(StateSpace6Message));
        public static string StateSingleQuotationMark2ExceptionMessage => Get(nameof(StateSingleQuotationMark2ExceptionMessage));
        public static string StateDot2ExceptionMessage => Get(nameof(StateDot2ExceptionMessage));
        public static string StateNumbersExceptionMessage => Get(nameof(StateNumbersExceptionMessage));
        public static string StateEExceptionMessage => Get(nameof(StateEExceptionMessage));
        public static string StateFromOneToNine4ExceptionMessage => Get(nameof(StateFromOneToNine4ExceptionMessage));
        public static string TrailingInputExceptionMessage => Get(nameof(TrailingInputExceptionMessage));
        public static string WrongSymbOfResWordExceptionMessage => Get(nameof(WrongSymbOfResWordExceptionMessage));
        public static string IsNotWhSpExceptionMessage => Get(nameof(IsNotWhSpExceptionMessage));
        public static string IsNotWhSpIdentAndIntConstExceptionMessage => Get(nameof(IsNotWhSpIdentAndIntConstExceptionMessage));
        public static string IsNotWhSpIdentAndClSqBrExceptionMessage => Get(nameof(IsNotWhSpIdentAndClSqBrExceptionMessage));
        public static string IsNotWhSpNumbAndClSqBrExceptionMessage => Get(nameof(IsNotWhSpNumbAndClSqBrExceptionMessage));
        public static string IsNotWhSpAndClSqBrExceptionMessage => Get(nameof(IsNotWhSpAndClSqBrExceptionMessage));
        public static string IsNotWhSpOrOpsOrSemicolonExceptionMessage => Get(nameof(IsNotWhSpOrOpsOrSemicolonExceptionMessage));
        public static string IdentifierTooLongExceptionMessage => Get(nameof(IdentifierTooLongExceptionMessage));
        public static string IntegerConstantOutOfRangeExceptionMessage => Get(nameof(IntegerConstantOutOfRangeExceptionMessage));
        public static string MalformedIntegerConstantExceptionMessage => Get(nameof(MalformedIntegerConstantExceptionMessage));
        public static string MatchedIdentWithResWordExceptionMessage => Get(nameof(MatchedIdentWithResWordExceptionMessage));
        public static string InvalidStatementMessage => Get(nameof(InvalidStatementMessage));
    }
}
