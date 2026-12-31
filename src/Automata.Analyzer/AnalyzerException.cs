using System;

namespace Automata.Analyzer
{
    /// <summary>
    /// Общий базовый класс отказа синтаксического анализа автоматного языка
    /// операторов присоединения. Наследуются как состояниевые отказы (по одному
    /// классу на состояние автомата), так и отказы границ разбора.
    /// </summary>
    public abstract class AnalyzerException : Exception
    {
        protected AnalyzerException()
        {
        }

        protected AnalyzerException(string message) : base(message)
        {
        }

        protected AnalyzerException(string message, Exception innerException) : base(message, innerException)
        {
        }

        /// <summary>
        /// Позиция в исходной строке, на которую указал анализатор в момент отказа.
        /// Заполняется границей разбора.
        /// </summary>
        public int Position { get; internal set; } = -1;

        /// <summary>
        /// Имя состояния или вида отказа без суффикса «Exception».
        /// </summary>
        public string Kind => GetType().Name.Replace("Exception", string.Empty, StringComparison.Ordinal);
    }

    /// <summary>
    /// Пустая строка: анализатору нечего разбирать.
    /// </summary>
    public sealed class EmptyInputException : AnalyzerException
    {
        public EmptyInputException() { }
        public EmptyInputException(string message) : base(message) { }
        public EmptyInputException(string message, Exception innerException) : base(message, innerException) { }
    }

    /// <summary>
    /// Цепочка разобрана до конца, но после завершающей точки с запятой
    /// остались необработанные символы.
    /// </summary>
    public sealed class TrailingInputException : AnalyzerException
    {
        public TrailingInputException() { }
        public TrailingInputException(string message) : base(message) { }
        public TrailingInputException(string message, Exception innerException) : base(message, innerException) { }
    }

    /// <summary>
    /// Идентификатор длиннее допустимого предела.
    /// </summary>
    public sealed class IdentifierTooLongException : AnalyzerException
    {
        public IdentifierTooLongException() { }
        public IdentifierTooLongException(string message) : base(message) { }
        public IdentifierTooLongException(string message, Exception innerException) : base(message, innerException) { }
    }

    /// <summary>
    /// Целочисленная константа вне диапазона языка.
    /// </summary>
    public sealed class IntegerConstantOutOfRangeException : AnalyzerException
    {
        public IntegerConstantOutOfRangeException() { }
        public IntegerConstantOutOfRangeException(string message) : base(message) { }
        public IntegerConstantOutOfRangeException(string message, Exception innerException) : base(message, innerException) { }
    }

    /// <summary>
    /// Скопированная в таблицу последовательность символов не является целым числом.
    /// </summary>
    public sealed class MalformedIntegerConstantException : AnalyzerException
    {
        public MalformedIntegerConstantException() { }
        public MalformedIntegerConstantException(string message) : base(message) { }
        public MalformedIntegerConstantException(string message, Exception innerException) : base(message, innerException) { }
    }
}
