using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace SplitWireTurkey
{
    /// <summary>TUN sekmesinin Yardım (?) penceresi; diğer sekmelerin yardım pencereleriyle aynı görünüm.</summary>
    public partial class MainWindow
    {
        private static readonly string[] TunHelpSections = { "what", "install", "roblox", "status", "remove" };

        private void BtnHelpTun_Click(object sender, RoutedEventArgs e)
        {
            bool isDarkMode = btnThemeToggle.IsChecked == true;
            var dark = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#1c1c1d");

            var infoWindow = new Window
            {
                Title = LanguageManager.GetText("tun_help", "title"),
                Width = 500,
                Height = 400,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                ResizeMode = ResizeMode.NoResize,
                Background = isDarkMode ? new System.Windows.Media.SolidColorBrush(dark) : System.Windows.Media.Brushes.White
            };

            if (isDarkMode && _isTaskbarDarkModeSupported)
            {
                infoWindow.Loaded += (s, args) =>
                {
                    try
                    {
                        var hwnd = new System.Windows.Interop.WindowInteropHelper(infoWindow).Handle;
                        if (hwnd == IntPtr.Zero) return;
                        int value = 1;
                        if (DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref value, sizeof(int)) != 0)
                            DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref value, sizeof(int));
                    }
                    catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
                };
            }

            var foreground = isDarkMode ? System.Windows.Media.Brushes.White : System.Windows.Media.Brushes.Black;
            var mainGrid = new Grid();
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var scrollViewer = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(20) };
            var contentStack = new StackPanel();
            contentStack.Children.Add(new TextBlock
            {
                Text = LanguageManager.GetText("tun_help", "page_title"),
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                FontFamily = new System.Windows.Media.FontFamily("pack://application:,,,/Resources/#Poppins Bold"),
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 20),
                Foreground = foreground
            });

            var paragraph = new Paragraph();
            void AddSection(string titleKey, string textKey, bool last = false)
            {
                paragraph.Inlines.Add(new Run(LanguageManager.GetText("tun_help", titleKey)) { FontWeight = FontWeights.Bold });
                paragraph.Inlines.Add(new Run(LanguageManager.GetText("tun_help", textKey)));
                if (last) return;
                paragraph.Inlines.Add(new LineBreak());
                paragraph.Inlines.Add(new LineBreak());
            }

            AddSection("note", "note_text");
            foreach (var section in TunHelpSections)
                AddSection(section + "_title", section + "_text");
            AddSection("note2", "note2_text", last: true);

            contentStack.Children.Add(new RichTextBox
            {
                FontSize = 12,
                FontFamily = new System.Windows.Media.FontFamily("pack://application:,,,/Resources/#Poppins Regular"),
                VerticalAlignment = VerticalAlignment.Top,
                Background = System.Windows.Media.Brushes.Transparent,
                BorderThickness = new Thickness(0),
                IsReadOnly = true,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Document = new FlowDocument(paragraph),
                Foreground = foreground
            });

            scrollViewer.Content = contentStack;
            Grid.SetRow(scrollViewer, 1);
            mainGrid.Children.Add(scrollViewer);

            var closeButton = new Button
            {
                Content = LanguageManager.GetText("main_help", "close_button"),
                Width = 100,
                Height = 35,
                Margin = new Thickness(0, 20, 0, 20),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                Background = isDarkMode
                    ? new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#373738"))
                    : System.Windows.Media.Brushes.LightGray,
                Foreground = foreground
            };
            closeButton.Click += (s, args) => infoWindow.Close();
            Grid.SetRow(closeButton, 2);
            mainGrid.Children.Add(closeButton);

            infoWindow.Content = mainGrid;
            infoWindow.ShowDialog();
        }
    }
}
