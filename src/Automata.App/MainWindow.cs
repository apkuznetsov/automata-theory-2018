using System;
using System.Collections.Generic;
using System.Globalization;
using System.Resources;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Automata.Analyzer;
using AnalyzerResources = Automata.Analyzer.Properties.Resources;

namespace Automata.App
{
    /// <summary>
    /// Окно разбора: поле ввода, таблицы идентификаторов и констант, описание отказа
    /// с подсветкой позиции, переключатель языка и темы, история ввода (стрелки
    /// вверх/вниз) и примеры из задания. Дерево управления строится кодом.
    /// </summary>
    public class MainWindow : Window
    {
        private static readonly SolidColorBrush RejectionBrush = new(Color.Parse("#B3261E"));

        private static readonly ResourceManager Strings =
            new ResourceManager("Automata.App.AppStrings", typeof(MainWindow).Assembly);

        private static readonly string[] Examples =
        {
            "WITH A DO B := 13.3E - 10;",
            "WITH A, B DO C := 'текст';",
            "WITH A.D DO L := 18.1 + D;",
            "WITH A.D, C.M DO _A_N [-3] := 3E + 2 - _D1 [ I ];",
        };

        private readonly List<string> history = new List<string>();

        private readonly TextBlock languageLabel;

        private readonly TextBlock inputLabel;

        private readonly TextBox inputBox;

        private readonly ComboBox languageBox;

        private readonly ToggleButton themeToggle;

        private readonly ComboBox presetBox;

        private readonly TextBox messageArea;

        private readonly Border tablesBorder;

        private readonly TextBox tablesBox;

        private readonly TextBlock authorLabel;

        private readonly Button aboutButton;

        private readonly Button analyzeButton;

        private readonly Button clearButton;

        private int historyCursor;

        public MainWindow()
        {
            Title = Text("WindowTitle");
            Width = 660;
            Height = 680;
            MinWidth = 520;
            MinHeight = 460;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            var root = new DockPanel { Margin = new Thickness(16) };

            var toolbar = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 10,
                Margin = new Thickness(0, 0, 0, 12),
            };

            toolbar.Children.Add(new TextBlock { VerticalAlignment = VerticalAlignment.Center });
            languageLabel = (TextBlock)toolbar.Children[0];

            languageBox = new ComboBox { MinWidth = 120 };
            languageBox.SelectionChanged += OnLanguageChanged;
            toolbar.Children.Add(languageBox);

            themeToggle = new ToggleButton { VerticalAlignment = VerticalAlignment.Center };
            themeToggle.IsCheckedChanged += (sender, e) => ApplyTheme(themeToggle.IsChecked == true);
            toolbar.Children.Add(themeToggle);

            DockPanel.SetDock(toolbar, Dock.Top);
            root.Children.Add(toolbar);

            var footer = new Grid { Margin = new Thickness(0, 12, 0, 0) };
            footer.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            footer.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

            authorLabel = new TextBlock
            {
                VerticalAlignment = VerticalAlignment.Center,
                Opacity = 0.75,
            };

            aboutButton = new Button { HorizontalAlignment = HorizontalAlignment.Right };
            aboutButton.Click += OnAboutClick;
            Grid.SetColumn(aboutButton, 1);

            footer.Children.Add(authorLabel);
            footer.Children.Add(aboutButton);
            DockPanel.SetDock(footer, Dock.Bottom);
            root.Children.Add(footer);

            var body = new StackPanel { Spacing = 12 };

            inputLabel = new TextBlock { FontWeight = FontWeight.SemiBold };
            body.Children.Add(inputLabel);

            inputBox = new TextBox { AcceptsReturn = false };
            inputBox.KeyDown += OnInputKeyDown;
            body.Children.Add(inputBox);

            var actions = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                Margin = new Thickness(0, 8, 0, 0),
            };

            analyzeButton = new Button { Classes = { "accent" } };
            analyzeButton.Click += OnAnalyzeClick;
            actions.Children.Add(analyzeButton);

            clearButton = new Button();
            clearButton.Click += OnClearClick;
            actions.Children.Add(clearButton);

            var presetLabel = new TextBlock
            {
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 0, 0),
            };
            actions.Children.Add(presetLabel);

            presetBox = new ComboBox { MinWidth = 240 };
            presetBox.SelectionChanged += OnPresetSelected;
            actions.Children.Add(presetBox);

            body.Children.Add(actions);

            var outputLabel = new TextBlock { FontWeight = FontWeight.SemiBold, Text = Text("OutputLabel") };
            body.Children.Add(outputLabel);

            messageArea = new TextBox
            {
                IsReadOnly = true,
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                MinHeight = 76,
                Foreground = RejectionBrush,
                BorderThickness = new Thickness(0),
                Background = Brushes.Transparent,
            };
            body.Children.Add(messageArea);

            var tablesLabel = new TextBlock { FontWeight = FontWeight.SemiBold, Text = Text("TablesLabel") };
            body.Children.Add(tablesLabel);

            tablesBox = new TextBox
            {
                IsReadOnly = true,
                AcceptsReturn = true,
                MinHeight = 180,
                FontFamily = new FontFamily("Menlo,Consolas,Cascadia Mono,monospace"),
                BorderThickness = new Thickness(0),
                Background = Brushes.Transparent,
            };

            tablesBorder = new Border
            {
                CornerRadius = new CornerRadius(6),
                BorderThickness = new Thickness(1),
                BorderBrush = Brushes.Transparent,
                Padding = new Thickness(1),
                Child = tablesBox,
            };
            body.Children.Add(tablesBorder);

            root.Children.Add(body);
            Content = root;

            PresetLabel = presetLabel;
            OutputLabel = outputLabel;
            TablesLabel = tablesLabel;

            BuildSelectors();
            ApplyLanguage("ru");
        }

        /// <summary>Подпись над примерами.</summary>
        internal TextBlock PresetLabel { get; }

        /// <summary>Подпись над областью сообщений.</summary>
        internal TextBlock OutputLabel { get; }

        /// <summary>Подпись над таблицами.</summary>
        internal TextBlock TablesLabel { get; }

        /// <summary>Текст области сообщений.</summary>
        internal string MessageText => messageArea.Text ?? string.Empty;

        /// <summary>Текст таблиц.</summary>
        internal string TablesText => tablesBox.Text ?? string.Empty;

        /// <summary>Содержимое поля ввода.</summary>
        internal string InputText => inputBox.Text ?? string.Empty;

        /// <summary>Позиция подсветки в поле ввода.</summary>
        internal int HighlightStart => inputBox.SelectionStart;

        /// <summary>Длина выделения: ноль — подсветки нет.</summary>
        internal int HighlightLength => inputBox.SelectionEnd - inputBox.SelectionStart;

        /// <summary>Подсветка отказа включена рамкой таблиц.</summary>
        internal bool RejectionMarked => tablesBorder.BorderBrush == RejectionBrush;

        /// <summary>История введённых цепочек, новые в конце.</summary>
        internal IReadOnlyList<string> History => history;

        /// <summary>Число примеров из задания в раскрывающемся списке.</summary>
        internal int ExampleCount => Examples.Length;

        /// <summary>Ключевые слова, которые окно считает занятые (для проверки сообщений).</summary>
        internal static string Text(string key) => Strings.GetString(key, CultureInfo.CurrentCulture) ?? key;

        private void BuildSelectors()
        {
            languageBox.Items.Add(new ComboBoxItem { Content = Text("LanguageRu"), Tag = "ru" });
            languageBox.Items.Add(new ComboBoxItem { Content = Text("LanguageEn"), Tag = "en" });
            languageBox.SelectedIndex = 0;

            presetBox.Items.Add(new ComboBoxItem { Content = Text("InputWatermark"), Tag = string.Empty });

            foreach (string example in Examples)
            {
                presetBox.Items.Add(new ComboBoxItem { Content = example, Tag = example });
            }
        }

        /// <summary>
        /// Переключает культуру сообщений ядра и подписей окна.
        /// </summary>
        public void ApplyLanguage(string twoLetterLanguageName)
        {
            CultureInfo culture = CultureInfo.GetCultureInfo(twoLetterLanguageName);

            AnalyzerResources.Culture = culture;
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;

            Title = Text("WindowTitle");
            languageLabel.Text = Text("LanguageLabel");
            themeToggle.Content = Text("ThemeToggle");
            inputLabel.Text = Text("InputGroupHeader");
            inputBox.Watermark = Text("InputWatermark");
            analyzeButton.Content = Text("Analyze");
            clearButton.Content = Text("Clear");
            aboutButton.Content = Text("About");
            PresetLabel.Text = Text("PresetLabel");
            OutputLabel.Text = Text("OutputLabel");
            TablesLabel.Text = Text("TablesLabel");
            authorLabel.Text = Text("Author");

            if (!string.IsNullOrEmpty(inputBox.Text))
            {
                Analyze(inputBox.Text);
            }
        }

        /// <summary>Включает тёмную или светлую схему оформления.</summary>
        public void ApplyTheme(bool dark)
        {
            RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;

            // Фон окна задаётся явно: без него область под внешним отступом
            // остаётся незаполненной, и на снимках появляются чёрные полосы.
            Background = new SolidColorBrush(Color.Parse(dark ? "#272727" : "#F3F3F3"));
        }

        /// <summary>
        /// Разбирает цепочку: заполняет таблицы, а при отказе — сообщение и подсветку
        /// символа, на котором автомат остановился.
        /// </summary>
        public void Analyze(string input)
        {
            if (string.IsNullOrEmpty(input))
            {
                messageArea.Text = Text("EmptyInput");
                tablesBox.Text = string.Empty;
                ClearHighlight();

                return;
            }

            if (inputBox.Text != input)
            {
                inputBox.Text = input;
            }

            if (history.Count == 0 || history[history.Count - 1] != input)
            {
                history.Add(input);
            }

            historyCursor = history.Count;

            AnalysisResult result = Automata.Analyzer.Analyzer.Analyze(input);

            if (result.ErrorKind != null)
            {
                messageArea.Text = string.Format(
                    CultureInfo.CurrentCulture,
                    "{0}\n{1}",
                    result.ErrorMessage,
                    string.Format(CultureInfo.CurrentCulture, Text("PositionHint"), result.ErrorPosition));
                Highlight(result.ErrorPosition);
            }
            else if (!result.Success)
            {
                messageArea.Text = Text("InvalidStatement");
                ClearHighlight();
            }
            else
            {
                messageArea.Text = string.Empty;
                ClearHighlight();
            }

            tablesBox.Text = string.Format(
                CultureInfo.CurrentCulture,
                "{0}: {1}\n{2}: {3}\n{4}: {5}",
                Text("Identifiers"), Join(result.Identifiers),
                Text("IntConstants"), Join(result.IntConstants),
                Text("AnyConstants"), Join(result.OtherConstants));
        }

        /// <summary>Листает историю ввода: -1 — старше, +1 — новее.</summary>
        public void RecallHistory(int step)
        {
            if (history.Count == 0)
            {
                return;
            }

            historyCursor = Math.Clamp(historyCursor + step, 0, history.Count - 1);
            inputBox.Text = history[historyCursor];
        }

        private static string Join(IReadOnlyList<string> values)
        {
            return values.Count == 0 ? Text("NoneValue") : string.Join(", ", values);
        }

        private void Highlight(int position)
        {
            string text = inputBox.Text ?? string.Empty;
            int start = Math.Clamp(position, 0, Math.Max(text.Length - 1, 0));

            if (text.Length == 0)
            {
                return;
            }

            inputBox.SelectionStart = start;
            inputBox.SelectionEnd = Math.Min(start + 1, text.Length);
            tablesBorder.BorderBrush = RejectionBrush;
        }

        private void ClearHighlight()
        {
            inputBox.SelectionStart = inputBox.CaretIndex;
            inputBox.SelectionEnd = inputBox.CaretIndex;
            tablesBorder.BorderBrush = Brushes.Transparent;
        }

        private void OnAnalyzeClick(object? sender, RoutedEventArgs e)
        {
            Analyze(inputBox.Text ?? string.Empty);
        }

        private void OnClearClick(object? sender, RoutedEventArgs e)
        {
            inputBox.Clear();
            messageArea.Clear();
            tablesBox.Clear();
            ClearHighlight();
            inputBox.Focus();
        }

        private void OnAboutClick(object? sender, RoutedEventArgs e)
        {
            var close = new Button
            {
                Content = Text("Close"),
                HorizontalAlignment = HorizontalAlignment.Right,
            };

            var about = new Window
            {
                Title = Text("About"),
                Width = 580,
                Height = 540,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Content = AboutContent(close),
            };

            close.Click += (_, _) => about.Close();
            _ = about.ShowDialog(this);
        }

        private void OnInputKeyDown(object? sender, KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.Return:
                    Analyze(inputBox.Text ?? string.Empty);
                    e.Handled = true;
                    break;

                case Key.Up:
                    RecallHistory(-1);
                    e.Handled = true;
                    break;

                case Key.Down:
                    RecallHistory(1);
                    e.Handled = true;
                    break;
            }
        }

        private void OnLanguageChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (languageBox.SelectedItem is ComboBoxItem { Tag: string code })
            {
                ApplyLanguage(code);
            }
        }

        private void OnPresetSelected(object? sender, SelectionChangedEventArgs e)
        {
            if (presetBox.SelectedItem is ComboBoxItem { Tag: string example } && example.Length > 0)
            {
                inputBox.Text = example;
                Analyze(example);
            }
        }

        private static DockPanel AboutContent(Button close)
        {
            DockPanel.SetDock(close, Dock.Bottom);

            return new DockPanel
            {
                Margin = new Thickness(16),
                Children =
                {
                    close,
                    new ScrollViewer
                    {
                        Content = new TextBlock
                        {
                            Text = Text("AboutText"),
                            TextWrapping = TextWrapping.Wrap,
                        },
                    },
                },
            };
        }
    }
}
