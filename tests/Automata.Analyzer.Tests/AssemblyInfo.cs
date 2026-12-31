using Xunit;

// Тесты переключают культуру сообщений — параллельное выполнение классов
// сделало бы такие проверки плавающими.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
