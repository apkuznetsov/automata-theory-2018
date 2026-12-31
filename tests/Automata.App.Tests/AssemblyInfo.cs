using Xunit;

// Тесты переключают культуру — параллельное выполнение делает их плавающими.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
