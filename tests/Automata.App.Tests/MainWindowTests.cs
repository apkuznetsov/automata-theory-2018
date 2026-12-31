using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Automata.App;
using Xunit;

namespace AutomataAppTests
{
    /// <summary>
    /// Смоук графического разбора: окно строится, таблицы заполняются, отказ
    /// подсвечивает позицию, язык переключается, история и примеры на месте.
    /// </summary>
    public class MainWindowTests : IDisposable
    {
        private readonly MainWindow window = new MainWindow();

        [AvaloniaFact]
        public void WindowIsConstructedWithControls()
        {
            Assert.False(string.IsNullOrEmpty(window.Title));
            Assert.Equal(4, window.ExampleCount);
            Assert.False(string.IsNullOrEmpty(window.OutputLabel.Text));
            Assert.False(string.IsNullOrEmpty(window.TablesLabel.Text));
        }

        [AvaloniaFact]
        public void ValidChainFillsTables()
        {
            window.Analyze("WITH A DO B := 1;");

            Assert.Contains("A, B", window.TablesText, StringComparison.Ordinal);
            Assert.Equal(string.Empty, window.MessageText);
            Assert.False(window.RejectionMarked);
        }

        [AvaloniaFact]
        public void RejectedChainNamesPositionAndMarksInput()
        {
            window.Analyze("WITH A DO B := -0;");

            Assert.Contains("Позиция в строке", window.MessageText, StringComparison.Ordinal);
            Assert.Equal(1, window.HighlightLength);
            Assert.True(window.RejectionMarked);
        }

        [AvaloniaFact]
        public void LanguageSwitchRelabelsAndRebuildsMessages()
        {
            window.ApplyLanguage("en");

            Assert.Equal("Identifier and constant tables", window.TablesLabel.Text);

            window.Analyze("WITH A DO B := -0;");
            Assert.Contains("Position in the string", window.MessageText, StringComparison.Ordinal);

            window.ApplyLanguage("ru");
            Assert.Equal("Таблица идентификаторов и констант", window.TablesLabel.Text);
        }

        [AvaloniaFact]
        public void PresetChainIsAcceptedAndRemembered()
        {
            window.Analyze("WITH A.D DO L := 18.1 + D;");
            window.Analyze("WITH A DO B := 13.3E - 10;");

            Assert.Equal(2, window.History.Count);

            window.RecallHistory(-1);
            Assert.Equal("WITH A DO B := 13.3E - 10;", window.InputText);

            window.RecallHistory(-1);
            Assert.Equal("WITH A.D DO L := 18.1 + D;", window.InputText);
        }

        [AvaloniaFact]
        public void EmptyInputIsReportedWithoutThrow()
        {
            window.Analyze(string.Empty);

            Assert.Equal("Введите любую строку.", window.MessageText);
            Assert.Equal(string.Empty, window.TablesText);
        }

        [AvaloniaFact]
        public void WindowRendersFrameWithoutDisplay()
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.Measure(new Size(660, 680));
            window.Arrange(new Rect(0, 0, 660, 680));
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();

            using WriteableBitmap? frame = window.CaptureRenderedFrame();

            Assert.NotNull(frame);
            Assert.True(frame!.PixelSize.Width >= 600);
            Assert.True(frame.PixelSize.Height >= 400);

            // Кадр должен быть залит целиком: незаполненная полоса справа или снизу
            // выглядит как «чёрная рамка» на снимках.
            using var encoded = new System.IO.MemoryStream();
            frame.Save(encoded);
            using var bitmap = SkiaSharp.SKBitmap.Decode(encoded.ToArray());

            Assert.NotNull(bitmap);
            int width = bitmap!.Width;
            int height = bitmap.Height;

            Assert.True(Luma(bitmap, width, height, width - 1, true) > 0.02, "правый столбец кадра не заполнен");
            Assert.True(Luma(bitmap, width, height, height - 1, false) > 0.02, "нижняя строка кадра не заполнен");
        }

        /// <summary>Средняя яркость последнего столбца (column=true) или строки.</summary>
        private static double Luma(SkiaSharp.SKBitmap bitmap, int width, int height, int index, bool column)
        {
            double sum = 0;
            int count = column ? height : width;

            for (int i = 0; i < count; i++)
            {
                SkiaSharp.SKColor color = column ? bitmap.GetPixel(index, i) : bitmap.GetPixel(i, index);

                sum += (0.2126 * color.Red + 0.7152 * color.Green + 0.0722 * color.Blue) / 255.0;
            }

            return sum / count;
        }

        public void Dispose()
        {
            Automata.Analyzer.Properties.Resources.Culture = null;
            GC.SuppressFinalize(this);
        }
    }
}
