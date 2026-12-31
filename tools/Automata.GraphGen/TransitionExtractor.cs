using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Automata.GraphGen
{
    /// <summary>Один переход автомата: состояние-источник, состояние-приёмник и условие.</summary>
    public readonly struct Transition
    {
        public Transition(string from, string to, string condition)
        {
            From = from;
            To = to;
            Condition = condition;
        }

        public string From { get; }

        public string To { get; }

        public string Condition { get; }
    }

    /// <summary>
    /// Извлечение переходов из исходника анализатора: состояния берутся из вложенного
    /// перечисления <c>States</c>, рёбра — из ветвей <c>switch (state)</c>. Разметка
    /// строится по коду, поэтому граф не может разойтись с автоматом молча.
    /// </summary>
    public static class TransitionExtractor
    {
        private static readonly Regex CaseState = new(@"case\s+States\.([A-Za-z0-9_]+)\s*:", RegexOptions.Compiled);

        private static readonly Regex Assignment = new(@"(?:state|currentState)\s*=\s*States\.([A-Za-z0-9_]+)", RegexOptions.Compiled);

        private static readonly Regex HelperCall = new(@"\b(?<name>By[A-Za-z0-9_]*)\([^;]*?,\s*out\s+(?:state|currentState)\s*,(?<args>[^;]*)\)", RegexOptions.Compiled);

        /// <summary>Условия переходов по порядку аргументов каждого помощника.</summary>
        private static readonly Dictionary<string, string[]> HelperConditions = new Dictionary<string, string[]>
        {
            ["ByWhSp"] = new[] { "пробел" },
            ["ByWhSpAndIdent"] = new[] { "пробел", "буква или _" },
            ["ByWhSpIdentAndIntConst"] = new[] { "пробел", "буква или _", "1-9", "минус", "0" },
            ["ByWhSpIdentAndClSqBr"] = new[] { "пробел", "буква или цифра", "]" },
            ["ByWhSpNumbAndClSqBr"] = new[] { "пробел", "цифра", "]" },
            ["ByFromOneToNine"] = new[] { "1-9" },
            ["ByWhSpAndClSqBr"] = new[] { "пробел", "]" },
            ["ByWhSpOpsAndSemicolon"] = new[] { "пробел", "операция", ";" },
        };

        private static readonly Regex StateArgument = new(@"States\.([A-Za-z0-9_]+)", RegexOptions.Compiled);

        private static readonly Regex CharCase = new(@"case\s+'((?:\\.|[^'\\])*)'\s*:", RegexOptions.Compiled);

        private static readonly Regex CharLiteral = new(@"symb\s*==\s*'((?:\\.|[^'\\])*)'", RegexOptions.Compiled);

        private static readonly Regex Predicate = new(@"if\s*\(((?:[^()]|\([^()]*\))*)\)", RegexOptions.Compiled);

        /// <summary>Человеческие названия предикатов, которыми автомат различает символы.</summary>
        private static readonly (string Pattern, string Label)[] Predicates =
        {
            ("char.IsLetterOrDigit(symb) || symb == '_'", "буква, цифра или _"),
            ("char.IsLetter(symb) || symb == '_'", "буква или _"),
            ("char.IsWhiteSpace(symb)", "пробел"),
            ("char.IsDigit(symb) && symb != '0'", "цифра 1-9"),
            ("char.IsDigit(symb)", "цифра"),
            ("char.IsLetter(symb)", "буква"),
        };

        /// <summary>Имена состояний из перечисления <c>States</c> в порядке объявления.</summary>
        public static IReadOnlyList<string> States()
        {
            Type? statesType = typeof(Automata.Analyzer.Analyzer)
                .GetNestedType("States", System.Reflection.BindingFlags.NonPublic);

            if (statesType is null || !statesType.IsEnum)
            {
                throw new InvalidOperationException("Перечисление состояний не найдено в сборке анализатора.");
            }

            return Enum.GetNames(statesType);
        }

        /// <summary>Переходы, найденные в теле разбора по состояниям.</summary>
        public static IReadOnlyList<Transition> Transitions(string analyzerSource)
        {
            var result = new List<Transition>();

            foreach (var block in SplitByStateCase(analyzerSource))
            {
                foreach ((string to, string condition) in ReadBlock(block.Value))
                {
                    result.Add(new Transition(block.Key, to, condition));
                }
            }

            return result
                .OrderBy(transition => transition.From, StringComparer.Ordinal)
                .ThenBy(transition => transition.To, StringComparer.Ordinal)
                .ThenBy(transition => transition.Condition, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>Переходы из исходника репозитория: путь находится вверх от исполняемого файла.</summary>
        public static string LocateAnalyzerSource()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory is not null)
            {
                string candidate = Path.Combine(directory.FullName, "src", "Automata.Analyzer", "Analyzer.cs");

                if (File.Exists(candidate))
                {
                    return candidate;
                }

                directory = directory.Parent;
            }

            throw new FileNotFoundException("Исходник анализатора не найден ниже корня репозитория.");
        }

        /// <summary>Текст Graphviz: узлы — состояния, рёбра — переходы с условиями.</summary>
        public static string ToDot(IReadOnlyList<string> states, IReadOnlyList<Transition> transitions)
        {
            var builder = new StringBuilder();

            builder.Append("digraph Automaton {\n")
                .Append("  rankdir=LR;\n")
                .Append("  node [shape=box, fontname=\"Helvetica\", fontsize=14];\n")
                .Append("  edge [fontname=\"Helvetica\", fontsize=11];\n");

            foreach (string state in states)
            {
                string shape = state == "Start" ? "oval" : state == "Finish" ? "doublecircle" : "box";
                builder.Append($"  {Label(state)} [shape={shape}];\n");
            }

            foreach (Transition transition in transitions)
            {
                string condition = transition.Condition.Length == 0 ? "—" : transition.Condition;

                builder.Append($"  {Label(transition.From)} -> {Label(transition.To)} [label={Quote(condition)}];\n");
            }

            builder.Append("}\n");

            return builder.ToString();
        }

        /// <summary>Текст Mermaid: диаграмма состояний, которую GitHub рисует прямо в README.</summary>
        public static string ToMermaid(IReadOnlyList<string> states, IReadOnlyList<Transition> transitions)
        {
            var builder = new StringBuilder();

            builder.Append("stateDiagram-v2\n");

            foreach (string state in states)
            {
                builder.Append($"  {state} : {state}\n");
            }

            foreach (Transition transition in transitions)
            {
                string condition = transition.Condition.Length == 0 ? "—" : transition.Condition.Replace(":", " ");

                builder.Append($"  {transition.From} --> {transition.To}: {condition}\n");
            }

            return builder.ToString();
        }

        /// <summary>Текст CSV для сверки и ручной проверки: источник, приёмник, условие.</summary>
        public static string ToCsv(IReadOnlyList<Transition> transitions)
        {
            var builder = new StringBuilder("from,to,condition\n");

            foreach (Transition transition in transitions)
            {
                builder.Append($"{transition.From},{transition.To},{Quote(transition.Condition)}\n");
            }

            return builder.ToString();
        }

        private static Dictionary<string, string> SplitByStateCase(string source)
        {
            var blocks = new Dictionary<string, string>();
            var matches = new List<Match>();

            foreach (Match match in CaseState.Matches(source))
            {
                matches.Add(match);
            }

            for (int index = 0; index < matches.Count; index++)
            {
                int start = matches[index].Index;
                int end = index + 1 < matches.Count ? matches[index + 1].Index : source.Length;
                blocks[matches[index].Groups[1].Value] = source.Substring(start, end - start);
            }

            return blocks;
        }

        private static IEnumerable<(string To, string Condition)> ReadBlock(string block)
        {
            var seen = new HashSet<string>();

            foreach (Match match in Assignment.Matches(block))
            {
                string to = match.Groups[1].Value;
                string condition = ConditionBefore(block, match.Index);

                if (to != "Error" && seen.Add(to + "|" + condition))
                {
                    yield return (to, condition);
                }
            }

            foreach (Match call in HelperCall.Matches(block))
            {
                foreach ((string to, string condition) in ReadHelperCall(call))
                {
                    if (to != "Error" && seen.Add(to + "|" + condition))
                    {
                        yield return (to, condition);
                    }
                }
            }
        }

        private static IEnumerable<(string To, string Condition)> ReadHelperCall(Match call)
        {
            string helper = call.Groups["name"].Value;
            string arguments = call.Groups["args"].Value;

            var states = new List<string>();

            foreach (Match argument in StateArgument.Matches(arguments))
            {
                states.Add(argument.Groups[1].Value);
            }

            if (helper == "ByReservedWordLetter")
            {
                Match letter = Regex.Match(arguments, @"'((?:\.|[^'\\])*)'");

                string condition = letter.Success ? "буква " + letter.Groups[1].Value : "ключевое слово";

                foreach (string state in states)
                {
                    yield return (state, condition);
                }

                yield break;
            }

            string[] conditions = HelperConditions.TryGetValue(helper, out string[]? known) ? known : Array.Empty<string>();

            for (int index = 0; index < states.Count; index++)
            {
                string condition = index < conditions.Length ? conditions[index] : helper;

                yield return (states[index], condition);
            }
        }

        private static string ConditionBefore(string block, int index)
        {
            string head = block.Substring(0, index);

            Match? charCase = Last(CharCase.Matches(head));
            Match? charLiteral = Last(CharLiteral.Matches(head));
            Match? helper = Last(HelperCall.Matches(head));
            Match? predicate = Last(Predicate.Matches(head));

            int bestIndex = -1;
            string bestLabel = helper is not null ? "иное" : string.Empty;

            if (charCase is not null && charCase.Index > bestIndex)
            {
                bestIndex = charCase.Index;
                bestLabel = Describe(charCase.Groups[1].Value);
            }

            if (charLiteral is not null && charLiteral.Index > bestIndex)
            {
                bestIndex = charLiteral.Index;
                bestLabel = Describe(charLiteral.Groups[1].Value);
            }

            if (predicate is not null)
            {
                string? named = NamedPredicate(predicate.Groups[1].Value);
                bool coversLiteral = charLiteral is not null
                    && predicate.Index <= charLiteral.Index
                    && charLiteral.Index < predicate.Index + predicate.Length;

                if (named is not null && (coversLiteral || predicate.Index > bestIndex))
                {
                    bestLabel = named;
                }
            }

            return bestLabel;
        }

        private static string? NamedPredicate(string expression)
        {
            string normalized = string.Join(' ', expression.Split(' ', StringSplitOptions.RemoveEmptyEntries));

            foreach ((string pattern, string label) in Predicates)
            {
                if (normalized.Contains(pattern, StringComparison.Ordinal))
                {
                    return label;
                }
            }

            return null;
        }

        private static Match? Last(MatchCollection matches)
        {
            Match? last = null;

            foreach (Match match in matches)
            {
                last = match;
            }

            return last;
        }

        private static string Describe(string literal)
        {
            string unescaped = literal.Replace("\\'", "'").Replace("\\\\", "\\");

            return unescaped switch
            {
                " " => "пробел",
                "" => "иное",
                "'" => "апостроф",
                "\\" => "обратный слэш",
                _ => unescaped,
            };
        }

        private static string Label(string state) => "S_" + state;

        private static string Quote(string value) =>
            "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
    }
}
