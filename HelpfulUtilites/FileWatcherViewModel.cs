using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;

namespace HelpfulUtilites
{
    public class FileWatcherSettings
    {
        public string DirectoryPath { get; set; } = "";
        public string Filters { get; set; } = "";
        public string Logs { get; set; } = "";
    }

    class FileWatcherViewModel : INotifyPropertyChanged
    {
        private FileRenamerService _renamer;
        private FileWatcherModelProperties _properties = new();

        private string _directoryPath;
        private string _logs;
        private string _filters;

        public string DirectoryPath
        {
            get => _directoryPath;
            set
            {
                _properties.DirectoryPath = value;
                _directoryPath = value;
                OnPropertyChanged();
            }
        }

        public string Logs
        {
            get => _logs;
            set
            {
                _properties.Logs = value;
                _logs = value;
                OnPropertyChanged();
            }
        }

        public string Filters
        {
            get => _filters;
            set
            {
                _properties.Filters = value;
                _filters = value;
                OnPropertyChanged();
            }
        }

        private RelayCommand _startCommand;
        public RelayCommand StartCommand
        {
            get
            {
                return _startCommand ??= new RelayCommand(obj =>
                {
                    var settings = new FileWatcherSettings
                    {
                        DirectoryPath = DirectoryPath,
                        Filters = Filters
                    };

                    string json = JsonSerializer.Serialize(settings, new JsonSerializerOptions
                    {
                        WriteIndented = true
                    });
                    File.WriteAllText("FileWatcher.json", json);

                    _renamer = FileRenamerService.Instance;

                    try
                    {
                        _renamer.EventHandler -= _renamer_EventHandler;
                    }
                    catch { }

                    _renamer.EventHandler += _renamer_EventHandler;

                    ClearAllFilters();

                    foreach (var line in Filters.Split("\n", StringSplitOptions.RemoveEmptyEntries))
                    {
                        try
                        {
                            var parts = line.Trim().Split(' ');
                            if (parts.Length >= 2)
                            {
                                _renamer.AddFilter(parts[0], parts[1]);
                            }
                            else
                            {
                                MessageBox.Show($"Некорректный формат фильтра: {line}");
                            }
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Ошибка добавления фильтра '{line}': {ex.Message}");
                        }
                    }

                    string directory = DirectoryPath;
                    if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory))
                    {
                        _renamer.StartRenaming(directory, 1000);
                        Logs += $"[{DateTime.Now:HH:mm:ss}] [Info] Мониторинг запущен для: {directory}\n";
                    }
                    else
                    {
                        MessageBox.Show("Укажите корректную директорию");
                    }
                });
            }
        }

        private void ClearAllFilters()
        {
            var filterKeys = _renamer.Filters.Keys.ToList();
            foreach (var key in filterKeys)
            {
                _renamer.RemoveFilter(key);
            }
        }

        private void _renamer_EventHandler(object? sender, RenamerEventArgs e)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                Logs += $"[{e.Timestamp:HH:mm:ss}] [{e.EventType}] {e.Message}\n";

                OnPropertyChanged(nameof(Logs));
            });
        }

        private RelayCommand _stopCommand;
        public RelayCommand StopCommand
        {
            get
            {
                return _stopCommand ??= new RelayCommand(obj =>
                {
                    _renamer?.StopRenaming();
                    Logs += $"[{DateTime.Now:HH:mm:ss}] [Info] Мониторинг остановлен\n";
                });
            }
        }

        public FileWatcherViewModel()
        {
            LoadSettings();
        }

        private void LoadSettings()
        {
            try
            {
                if (File.Exists("FileWatcher.json"))
                {
                    string json = File.ReadAllText("FileWatcher.json");
                    var settings = JsonSerializer.Deserialize<FileWatcherSettings>(json);

                    Filters = settings?.Filters ?? "JJ j{counter}";
                    DirectoryPath = settings?.DirectoryPath ?? "";
                    Logs = settings?.Logs ?? "";
                }
                else
                {
                    Filters = "JJ j{counter}\nNN n{counter}\nKK k{counter}";
                    DirectoryPath = "";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки настроек: {ex.Message}");
                Filters = "JJ j{counter}\nNN n{counter}\nKK k{counter}";
                DirectoryPath = "";
            }
        }

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }
}