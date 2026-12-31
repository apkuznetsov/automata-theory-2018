using System;
using Avalonia;

namespace Automata.App
{
    /// <summary>
    /// Точка входа графического разбора: окно ввода цепочки, таблицы идентификаторов
    /// и констант, описание отказа.
    /// </summary>
    public static class Program
    {
        [STAThread]
        public static void Main(string[] args) => BuildAvaloniaApp()
            .StartWithClassicDesktopLifetime(args);

        public static AppBuilder BuildAvaloniaApp()
            => AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .LogToTrace();
    }
}
