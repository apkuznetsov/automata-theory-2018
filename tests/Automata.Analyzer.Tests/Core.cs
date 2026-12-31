using System;
using System.Text;
using Automata.Analyzer;
using Xunit;

namespace AnalyzerTests
{
    /// <summary>
    /// Точка входа тестов в ядро анализа. Сигнатура соответствует исходному
    /// публичному методу <see cref="Analyzer.Analyze"/>.
    /// </summary>
    internal static class Core
    {
        /// <summary>
        /// Сообщения проверяются на языке по умолчанию, независимо от культуры
        /// тестового хоста.
        /// </summary>
        private static readonly System.Globalization.CultureInfo DefaultMessageCulture =
            System.Globalization.CultureInfo.GetCultureInfo("ru");

        static Core()
        {
            Automata.Analyzer.Properties.Resources.Culture = DefaultMessageCulture;
        }

        internal static Analysis Run(string input)
        {
            var result = new Analysis();

            try
            {
                bool succeeded = Analyzer.Analyze(
                    input,
                    out int position,
                    out StringBuilder idents,
                    out StringBuilder intConstants,
                    out StringBuilder anyConstants);

                result.Succeeded = succeeded;
                result.Position = position;
                result.Identifiers = idents.ToString();
                result.IntConstants = intConstants.ToString();
                result.AnyConstants = anyConstants.ToString();
            }
            catch (Exception e)
            {
                result.Failure = e;
            }

            return result;
        }

        internal static T FailureOf<T>(string input) where T : Exception
        {
            Analysis analysis = Run(input);

            Assert.IsAssignableFrom<T>(analysis.Failure);

            return (T)analysis.Failure!;
        }

        internal sealed class Analysis
        {
            public bool Succeeded { get; internal set; }

            public int Position { get; internal set; } = -1;

            public string Identifiers { get; internal set; } = string.Empty;

            public string IntConstants { get; internal set; } = string.Empty;

            public string AnyConstants { get; internal set; } = string.Empty;

            public Exception? Failure { get; internal set; }

            public string Message => Failure?.Message ?? string.Empty;
        }
    }
}
