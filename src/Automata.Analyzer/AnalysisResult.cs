using System;
using System.Collections.Generic;
using System.Text;

namespace Automata.Analyzer
{
    /// <summary>
    /// Итог разбора одной цепочки: признак успеха, таблицы идентификаторов
    /// и констант, а при отказе — вид отказа, его текст и позиция в строке.
    /// </summary>
    public sealed class AnalysisResult
    {
        /// <summary>Цепочка принадлежит языку.</summary>
        public bool Success { get; private set; }

        /// <summary>Имя отказа без суффикса «Exception»; <see langword="null"/> при успехе.</summary>
        public string? ErrorKind { get; private set; }

        /// <summary>Текст сообщения об отказе; <see langword="null"/> при успехе.</summary>
        public string? ErrorMessage { get; private set; }

        /// <summary>Позиция в исходной строке, на которую указывает отказ.</summary>
        public int ErrorPosition { get; private set; } = -1;

        /// <summary>Таблица идентификаторов в порядке встречи.</summary>
        public IReadOnlyList<string> Identifiers { get; private set; } = Array.Empty<string>();

        /// <summary>Таблица целочисленных констант индексных скобок.</summary>
        public IReadOnlyList<string> IntConstants { get; private set; } = Array.Empty<string>();

        /// <summary>Таблица констант правой части в свободной записи.</summary>
        public IReadOnlyList<string> OtherConstants { get; private set; } = Array.Empty<string>();

        internal static AnalysisResult From(
            bool succeeded,
            StringBuilder identifiers,
            StringBuilder intConstants,
            StringBuilder anyConstants)
        {
            return new AnalysisResult
            {
                Success = succeeded,
                Identifiers = Lines(identifiers),
                IntConstants = Lines(intConstants),
                OtherConstants = Lines(anyConstants),
            };
        }

        internal static AnalysisResult FromFailure(AnalyzerException failure, int position, StringBuilder identifiers, StringBuilder intConstants, StringBuilder anyConstants)
        {
            AnalysisResult result = From(false, identifiers, intConstants, anyConstants);

            result.ErrorKind = failure.Kind;
            result.ErrorMessage = failure.Message;
            result.ErrorPosition = position;

            return result;
        }


        private static IReadOnlyList<string> Lines(StringBuilder buffer)
        {
            if (buffer == null || buffer.Length == 0)
            {
                return Array.Empty<string>();
            }

            string[] parts = buffer.ToString().Split('\n');
            var values = new List<string>(parts.Length);

            foreach (string part in parts)
            {
                string value = part.TrimEnd('\r');

                if (value.Length > 0)
                {
                    values.Add(value);
                }
            }

            return values;
        }
    }
}
