using System;
using System.Linq;
using System.Reflection;
using Automata.Analyzer;
using Xunit;

namespace AnalyzerTests
{
    /// <summary>
    /// Состав типов отказа и набор строк ресурсов. Инвентарь служит гейтоном
    /// последующих правок: число типов и ключей меняется только вместе с планом.
    /// </summary>
    public class InventoryTests
    {
        private const int FailureTypeCount = 31;

        private const int ResourceKeyCount = 32;

        private static readonly Assembly CoreAssembly = typeof(Automata.Analyzer.Analyzer).Assembly;

        [Fact]
        public void CoreDefinesThirtyOneFailureTypes()
        {
            Assert.Equal(FailureTypeCount, FailureTypes().Length);
        }

        [Fact]
        public void AllFailuresShareOneBaseClass()
        {
            Type? boundary = CoreAssembly.GetType("Automata.Analyzer.AnalyzerException");

            Assert.NotNull(boundary);
            Assert.True(boundary!.IsAbstract);
            Assert.All(FailureTypes(), type => Assert.True(boundary.IsAssignableFrom(type)));
        }

        [Fact]
        public void EachFailureTypeHasThreeConstructors()
        {
            Assert.All(FailureTypes(), type => Assert.Equal(3, type.GetConstructors().Length));
        }

        [Fact]
        public void CoreExposesThirtyTwoResourceStrings()
        {
            Assert.Equal(ResourceKeyCount, ResourceProperties().Length);
        }

        [Fact]
        public void EveryFailureMessageComesFromResource()
        {
            // каждое сообщение читается из ресурса; у состояния Space6 ключ
            // исторически назван без суффикса «Exception»
            Assert.All(FailureTypes(), type =>
            {
                string key = type.Name + "Message";

                if (key == "StateSpace6ExceptionMessage")
                {
                    key = "StateSpace6Message";
                }

                PropertyInfo? property = ResourceProperties().FirstOrDefault(p => p.Name == key);

                Assert.NotNull(property);
                Assert.False(string.IsNullOrEmpty((string?)property.GetValue(null)));
            });
        }

        private static Type[] FailureTypes()
        {
            string? coreNamespace = typeof(Automata.Analyzer.Analyzer).Namespace;

            return CoreAssembly.GetTypes()
                .Where(type => type.Namespace == coreNamespace
                    && typeof(Exception).IsAssignableFrom(type)
                    && type.IsClass
                    && type.IsPublic
                    && !type.IsAbstract)
                .ToArray();
        }

        private static PropertyInfo[] ResourceProperties()
        {
            Type? resources = CoreAssembly.GetType("Automata.Analyzer.Properties.Resources");

            Assert.NotNull(resources);

            return resources!.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                .Where(property => property.PropertyType == typeof(string))
                .ToArray();
        }
    }
}
