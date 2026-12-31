using System;
using System.Collections.Generic;
using System.Globalization;
using System.Resources;
using Automata.Analyzer;
using AnalyzerCore = Automata.Analyzer.Analyzer;
using AnalyzerResources = Automata.Analyzer.Properties.Resources;

namespace Automata.Cli
{
    /// <summary>
    /// Интерактивный разбор цепочек автоматного языка: строки читаются из стандартного
    /// ввода до его конца, на каждую печатаются таблицы идентификаторов и констант
    /// либо описание отказа с позицией. Код возврата — 0, если отказа не было, и 2,
    /// если хотя бы одна цепочка отвергнута.
    /// </summary>
    public static class Program
    {
        private const int RejectedExitCode = 2;

        private static readonly ResourceManager Strings =
            new ResourceManager("Automata.Cli.CliStrings", typeof(Program).Assembly);

        public static int Main(string[] args)
        {
            for (int index = 0; index + 1 < args.Length; index++)
            {
                if (args[index] == "--lang")
                {
                    AnalyzerResources.Culture = CultureInfo.GetCultureInfo(args[index + 1]);
                }
            }

            bool rejected = false;
            string? line;

            Console.Out.WriteLine(Text("PromptLine"));

            while ((line = Console.In.ReadLine()) != null)
            {
                if (line.Length == 0)
                {
                    Console.Out.WriteLine(Text("EmptyLineHint"));
                    continue;
                }

                AnalysisResult result = AnalyzerCore.Analyze(line);
                Console.Out.WriteLine(Describe(result));

                if (!result.Success)
                {
                    rejected = true;
                }
            }

            return rejected ? RejectedExitCode : 0;
        }

        private static string Describe(AnalysisResult result)
        {
            if (result.ErrorKind != null)
            {
                return string.Format(
                    MessageCulture,
                    "{0}\n{1}",
                    result.ErrorMessage,
                    string.Format(MessageCulture, Text("PositionHint"), result.ErrorPosition));
            }

            if (!result.Success)
            {
                return Text("InvalidStatement");
            }

            return string.Format(
                MessageCulture,
                "{0}: {1}\n{2}: {3}\n{4}: {5}",
                Text("IdentifiersLabel"), Join(result.Identifiers),
                Text("IntConstantsLabel"), Join(result.IntConstants),
                Text("AnyConstantsLabel"), Join(result.OtherConstants));
        }

        private static string Join(IReadOnlyList<string> values)
        {
            return values.Count == 0 ? Text("NoneValue") : string.Join(", ", values);
        }

        private static CultureInfo MessageCulture => AnalyzerResources.Culture ?? CultureInfo.CurrentCulture;

        private static string Text(string key) => Strings.GetString(key, MessageCulture) ?? key;
    }
}
