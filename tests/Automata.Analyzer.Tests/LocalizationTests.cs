using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using System.Resources;
using Automata.Analyzer;
using Xunit;

namespace AnalyzerTests
{
    /// <summary>
    /// Локализация текстов отказа: русский язык по умолчанию, английская
    /// сателлитная сборка, подставляемые значения в сообщениях с параметрами.
    /// </summary>
    public class LocalizationTests
    {
        private static readonly ResourceManager Manager = new ResourceManager(
            "Automata.Analyzer.Resources",
            typeof(Automata.Analyzer.Analyzer).Assembly);

                private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en");

        private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru");

        [Fact]
        public void EnglishSatelliteCarriesEveryKey()
        {
            Automata.Analyzer.Properties.Resources.Culture = Russian;
            ResourceSet? neutral = Manager.GetResourceSet(CultureInfo.InvariantCulture, true, true);
            ResourceSet? english = Manager.GetResourceSet(English, true, true);

            Assert.NotNull(neutral);
            // набор читается из сателлита — проверка, что он вообще подключился
            Assert.NotNull(english);

            string[] keys = neutral!.Cast<DictionaryEntry>().Select(entry => (string)entry.Key!).ToArray();

            Assert.Equal(32, keys.Length);
            Assert.All(keys, key =>
            {
                string? value = Manager.GetString(key, English);

                Assert.False(string.IsNullOrEmpty(value));
                Assert.NotEqual(Manager.GetString(key, CultureInfo.InvariantCulture), value);
            });
        }

        [Fact]
        public void EnglishIsReachedThroughCultureSwitchToo()
        {
            var resources = typeof(Automata.Analyzer.Properties.Resources);

            Automata.Analyzer.Properties.Resources.Culture = English;
            string englishMessage = Automata.Analyzer.Properties.Resources.IsNotOneToNineExceptionMessage;

            Automata.Analyzer.Properties.Resources.Culture = Russian;
            string russianMessage = Automata.Analyzer.Properties.Resources.IsNotOneToNineExceptionMessage;

            Assert.Contains("digit from 1 to 9", englishMessage, StringComparison.Ordinal);
            Assert.Contains("цифра от 1 до 9", russianMessage, StringComparison.Ordinal);

            Automata.Analyzer.Properties.Resources.Culture = Russian;
        }

        [Fact]
        public void ReservedWordMessageNamesTheWord()
        {
            Automata.Analyzer.Properties.Resources.Culture = Russian;
            AnalysisResult result = Analyzer.Analyze("WITH DO DO := 1;");

            Assert.Equal("MatchedIdentWithResWord", result.ErrorKind);
            Assert.Contains("DO", result.ErrorMessage, StringComparison.Ordinal);
        }

        [Fact]
        public void TooLongIdentifierMessageNamesTheLimit()
        {
            Automata.Analyzer.Properties.Resources.Culture = Russian;
            AnalysisResult result = Analyzer.Analyze("WITH A DO VERYLONGIDENT := 1;");

            Assert.Equal("IdentifierTooLong", result.ErrorKind);
            Assert.Contains("8", result.ErrorMessage, StringComparison.Ordinal);
            Assert.Contains("идентификатор", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void OutOfRangeMessageNamesBothBounds()
        {
            Automata.Analyzer.Properties.Resources.Culture = Russian;
            AnalysisResult result = Analyzer.Analyze("WITH A DO B[32768] := 1;");

            Assert.Equal("IntegerConstantOutOfRange", result.ErrorKind);
            Assert.Contains("-32768", result.ErrorMessage, StringComparison.Ordinal);
            Assert.Contains("32767", result.ErrorMessage, StringComparison.Ordinal);
        }
    }
}
