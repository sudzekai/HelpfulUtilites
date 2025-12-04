using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Controls;

namespace HelpfulUtilites
{
    class MainViewModel : INotifyPropertyChanged
    {
        private Control? _body;
        public Control? Body
        {
            get => _body;
            set
            {
                _body = value;
                OnPropertyChanged();
            }
        }

        private string _title;
        public string Title
        {
            get => _title;
            set
            {
                _title = value;
                OnPropertyChanged();
            }
        }

        private string _subTitle;
        public string SubTitle
        {
            get => _subTitle;
            set
            {
                _subTitle = value;
                OnPropertyChanged();
            }
        }

        private RelayCommand _showFileWatcherCommand;
        public RelayCommand ShowFileWatcherCommand
        {
            get
            {
                return _showFileWatcherCommand ??
                  (_showFileWatcherCommand = new RelayCommand(obj =>
                  {
                      Body = new FileWatcher();
                      Title = "File Watcher";
                      SubTitle = "";

                  }));
            }
        }

        private RelayCommand _exitCommand;
        public RelayCommand ExitCommand
        {
            get
            {
                return _exitCommand ??
                  (_exitCommand = new RelayCommand(obj =>
                  {
                      App.Current.Shutdown();
                  }));
            }
        }

        private RelayCommand _showTextSplitterCommand;
        public RelayCommand ShowTextSplitterCommand
        {
            get
            {
                return _showTextSplitterCommand ??
                  (_showTextSplitterCommand = new RelayCommand(obj =>
                  {
                      Body = new TextSplitter();
                      Title = "Text Splitter";
                      SubTitle = "";

                  }));
            }
        }
        private RelayCommand _showMainPanelCommand;
        public RelayCommand ShowMainPanelCommand
        {
            get
            {
                return _showMainPanelCommand ??
                  (_showMainPanelCommand = new RelayCommand(obj =>
                  {
                      Body = null;
                      Title = "";
                      
                  }));
            }
        }

        public MainViewModel()
        {
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
