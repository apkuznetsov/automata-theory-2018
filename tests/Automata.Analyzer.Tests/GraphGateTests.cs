using System;
using System.Linq;
using Automata.GraphGen;
using Xunit;

namespace AnalyzerTests
{
    /// <summary>
    /// Гейтон актуальности диаграммы: граф строится из исходника анализатора,
    /// поэтому расхождение «диаграмма рисовалась отдельно» невозможно незаметно.
    /// </summary>
    public class GraphGateTests
    {
        private static readonly string[] States = TransitionExtractor.States().ToArray();

        private static readonly Transition[] Transitions =
            TransitionExtractor.Transitions(System.IO.File.ReadAllText(TransitionExtractor.LocateAnalyzerSource())).ToArray();

        [Fact]
        public void EveryDeclaredStateIsReachableInGraph()
        {
            // терминальное состояние отказа достижимо только броском, рёбер в него нет
            string[] expected = States.Where(state => state != "Error").ToArray();

            foreach (string state in expected)
            {
                Assert.True(
                    Transitions.Any(transition => transition.From == state) ||
                    Transitions.Any(transition => transition.To == state),
                    $"состояние {state} не участвует ни в одном переходе");
            }
        }

        [Fact]
        public void SourceAndTargetStatesAreDeclared()
        {
            Assert.All(Transitions, transition =>
            {
                Assert.Contains(transition.From, States);
                Assert.Contains(transition.To, States);
            });
        }

        [Fact]
        public void StartHasOutgoingAndFinishHasIncoming()
        {
            Assert.Contains(States, state => state == "Start");
            Assert.Contains(States, state => state == "Finish");
            Assert.Contains(Transitions, transition => transition.From == "Start");
            Assert.Contains(Transitions, transition => transition.To == "Finish");
        }

        [Fact]
        public void GraphIsRicherThanTwentyStatesAndFortyTransitions()
        {
            Assert.Equal(52, States.Length);
            Assert.True(Transitions.Length > 40, $"переходов найдено: {Transitions.Length}");
        }

        [Fact]
        public void RenderingIsDeterministic()
        {
            string source = System.IO.File.ReadAllText(TransitionExtractor.LocateAnalyzerSource());

            string first = TransitionExtractor.ToDot(States, TransitionExtractor.Transitions(source));
            string second = TransitionExtractor.ToDot(States, TransitionExtractor.Transitions(source));

            Assert.Equal(first, second);
        }
    }
}
