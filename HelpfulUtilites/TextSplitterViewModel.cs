using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Controls;

namespace HelpfulUtilites
{
    class TextSplitterViewModel : INotifyPropertyChanged
    {
        private TextSplitterModel _model = new TextSplitterModel();

        private ObservableCollection<Button> _buttons = new ObservableCollection<Button>();
        public ObservableCollection<Button> Buttons
        {
            get => _buttons;
            set
            {
                _buttons = value;
                OnPropertyChanged();
            }
        }
        private string _text;

        public string Text
        {
            get => _text;
            set
            {
                _text = value;
                File.WriteAllText("TextSplitterText.json", value);
                Buttons = _model.SplitText(value);
                OnPropertyChanged();
            }
        }

        public TextSplitterViewModel()
        {
            try
            {
                Text = File.ReadAllText("TextSplitterText.json");
            }
            catch { }
        }

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
