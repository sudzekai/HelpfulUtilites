using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace HelpfulUtilites
{
    class TextSplitterModel
    {
        public ObservableCollection<Button> SplitText(string text)
        {
            ObservableCollection<Button> buttons = new ObservableCollection<Button>();
            foreach (string s in Regex.Split(text, @"(?<=[!*.?]\s)"))
            {
                var button = new Button
                {
                    Content = s.Trim().Replace(".", ""),
                };
                button.Click += Copy_Click;
                buttons.Add(button);
            }
            return buttons;
        }

        private async void Copy_Click(object? sender, RoutedEventArgs e)
        {
            if (!((Button)sender).Content.Equals("Скопировано!") && sender is not null)
            {
                string text = (string)((Button)sender).Content;
                Clipboard.SetText((string)((Button)sender).Content);
                ((Button)sender).Content = "Скопировано!";
                await Task.Delay(3000);
                ((Button)sender).Content = text;
            }
        }
    }
}
