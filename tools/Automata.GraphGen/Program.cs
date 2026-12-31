using System;
using System.IO;

namespace Automata.GraphGen
{
    /// <summary>
    /// Строит описание автомата по его исходнику: about/graph.dot для отрисовки и
    /// about/transitions.csv для сверки. Выход детерминирован — повторный запуск
    /// даёт те же байты.
    /// </summary>
    public static class Program
    {
        public static int Main(string[] args)
        {
            string target = args.Length > 0
                ? args[0]
                : Path.Combine("..", "..", "about");

            Directory.CreateDirectory(target);

            string source = File.ReadAllText(TransitionExtractor.LocateAnalyzerSource());
            string dot = TransitionExtractor.ToDot(TransitionExtractor.States(), TransitionExtractor.Transitions(source));
            string csv = TransitionExtractor.ToCsv(TransitionExtractor.Transitions(source));

            string mermaid = TransitionExtractor.ToMermaid(TransitionExtractor.States(), TransitionExtractor.Transitions(source));

            File.WriteAllText(Path.Combine(target, "graph.dot"), dot);
            File.WriteAllText(Path.Combine(target, "graph.mmd"), mermaid);
            File.WriteAllText(Path.Combine(target, "transitions.csv"), csv);

            Console.WriteLine($"состояний: {TransitionExtractor.States().Count}, переходов: {TransitionExtractor.Transitions(source).Count}");
            Console.WriteLine("записано: " + Path.GetFullPath(Path.Combine(target, "graph.dot")));

            return 0;
        }
    }
}
