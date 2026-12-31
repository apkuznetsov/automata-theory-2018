using System;
using System.IO;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Automata.App;
using SkiaSharp;

namespace Automata.Shots
{
    /// <summary>
    /// Съёмка окна без дисплея: headless-платформа со Skia отдаёт тот же кадр,
    /// который видит пользователь, и пишет его в about/. Используется README и
    /// проверкой «чистой комнаты». Кадр проверяется на заполненность: инструмент
    /// падает, если справа или снизу осталась незалитая полоса.
    /// </summary>
    public static class Program
    {
        private const int Width = 660;

        private const int Height = 680;

        public static int Main(string[] args)
        {
            string target = args.Length > 0 ? args[0] : Path.Combine("..", "..", "about");

            AppBuilder.Configure<ShotApp>()
                .UseSkia()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
                .SetupWithoutStarting();

            Directory.CreateDirectory(target);

            Save(Path.Combine(target, "app-light.png"), language: "ru", dark: false, chain: "WITH A.D DO L := 18.1 + D;");
            Save(Path.Combine(target, "app-dark.png"), language: "ru", dark: true, chain: "WITH A.D, C.M DO _A_N [-3] := 3E + 2 - _D1 [ I ];");
            Save(Path.Combine(target, "app-rejected.png"), language: "ru", dark: false, chain: "WITH A DO B := 13.3E -");
            Save(Path.Combine(target, "app-en.png"), language: "en", dark: false, chain: "WITH A DO B := 13.3E - 10;");

            Console.WriteLine("кадры записаны в " + Path.GetFullPath(target));
            return 0;
        }

        private static void Save(string path, string language, bool dark, string chain)
        {
            var window = new MainWindow
            {
                Width = Width,
                Height = Height,
                SizeToContent = SizeToContent.Manual,
            };

            window.ApplyTheme(dark);
            window.ApplyLanguage(language);
            window.Show();
            Dispatcher.UIThread.RunJobs();

            window.Analyze(chain);
            Dispatcher.UIThread.RunJobs();

            window.Measure(new Size(Width, Height));
            window.Arrange(new Rect(0, 0, Width, Height));
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();

            using WriteableBitmap? captured = window.CaptureRenderedFrame();

            if (captured is null)
            {
                throw new InvalidOperationException("Кадр не получен: " + path);
            }

            if (captured.PixelSize.Width != Width || captured.PixelSize.Height != Height)
            {
                throw new InvalidOperationException(
                    $"размер кадра {captured.PixelSize.Width}×{captured.PixelSize.Height} не равен окну {Width}×{Height}: {path}");
            }

            captured.Save(path);
            CheckFilled(path);

            Console.WriteLine($"  {Path.GetFileName(path)} — {new FileInfo(path).Length} байт");
        }

        /// <summary>
        /// Правый край и нижняя строка не должны быть незаполненными: именно так
        /// выглядела ошибка, когда размер кадра превышал размер содержимого.
        /// </summary>
        private static void CheckFilled(string path)
        {
            using var image = SKBitmap.Decode(path);

            if (image is null)
            {
                throw new InvalidOperationException("Кадр не читается: " + path);
            }

            double edge = Math.Max(AverageColumn(image, image.Width - 1), AverageRow(image, image.Height - 1));
            double centre = AverageColumn(image, image.Width / 2);

            if (edge < 0.02 && centre < 0.02)
            {
                throw new InvalidOperationException($"{Path.GetFileName(path)}: кадр пуст");
            }

            if (edge < 0.02)
            {
                throw new InvalidOperationException(
                    $"{Path.GetFileName(path)}: правый край и нижняя строка чёрные — кадр не заполнен содержимым");
            }
        }

        private static double AverageColumn(SKBitmap image, int x)
        {
            double sum = 0;

            for (int y = 0; y < image.Height; y++)
            {
                SKColor color = image.GetPixel(x, y);
                sum += Luma(color);
            }

            return sum / image.Height;
        }

        private static double AverageRow(SKBitmap image, int y)
        {
            double sum = 0;

            for (int x = 0; x < image.Width; x++)
            {
                SKColor color = image.GetPixel(x, y);
                sum += Luma(color);
            }

            return sum / image.Width;
        }

        private static double Luma(SKColor color) =>
            (0.2126 * color.Red + 0.7152 * color.Green + 0.0722 * color.Blue) / 255.0;
    }

    /// <summary>Приложение только для съёмки: тема подключается кодом.</summary>
    public class ShotApp : Application
    {
        public override void Initialize()
        {
            Styles.Add(new FluentTheme());
            RequestedThemeVariant = ThemeVariant.Default;
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.MainWindow = new MainWindow();
            }

            base.OnFrameworkInitializationCompleted();
        }
    }
}
