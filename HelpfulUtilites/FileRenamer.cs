namespace HelpfulUtilites
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;

    public enum EventType
    {
        Info,
        Warning,
        Error,
        Debug
    }
    public class RenamerEventArgs : EventArgs
    {
        public EventType EventType { get; }
        public string Message { get; }
        public DateTime Timestamp { get; }
        public Exception Exception { get; }

        public RenamerEventArgs(EventType eventType, string message, Exception exception = null)
        {
            EventType = eventType;
            Message = message;
            Timestamp = DateTime.Now;
            Exception = exception;
        }
    }

    public class RenameFilter
    {
        public string SearchPattern { get; }
        public string ReplacementTemplate { get; }
        public int CurrentCounter { get; set; }

        public RenameFilter(string searchPattern, string replacementTemplate, int initialCounter = 1)
        {
            SearchPattern = searchPattern;
            ReplacementTemplate = replacementTemplate;
            CurrentCounter = initialCounter;
        }

        public string GetReplacement()
        {
            return ReplacementTemplate.Replace("{counter}", CurrentCounter.ToString());
        }
    }

    public sealed class FileRenamerService
    {
        private static readonly Lazy<FileRenamerService> _instance =
            new Lazy<FileRenamerService>(() => new FileRenamerService());

        public static FileRenamerService Instance => _instance.Value;

        private readonly Dictionary<string, RenameFilter> _filters;
        private readonly object _lockObject = new object();
        private bool _isRunning = false;
        private CancellationTokenSource _cancellationTokenSource;

        public event EventHandler<RenamerEventArgs> EventHandler;

        public IReadOnlyDictionary<string, RenameFilter> Filters => _filters;

        private FileRenamerService()
        {
            _filters = new Dictionary<string, RenameFilter>(StringComparer.OrdinalIgnoreCase);
        }

        public void AddFilter(string searchPattern, string replacementTemplate, int initialCounter = 1)
        {
            lock (_lockObject)
            {
                if (_filters.ContainsKey(searchPattern))
                {
                    _filters[searchPattern] = new RenameFilter(searchPattern, replacementTemplate, initialCounter);
                    OnEvent(EventType.Warning, $"Фильтр '{searchPattern}' был перезаписан");
                }
                else
                {
                    _filters.Add(searchPattern, new RenameFilter(searchPattern, replacementTemplate, initialCounter));
                    OnEvent(EventType.Info, $"Добавлен фильтр: '{searchPattern}' -> '{replacementTemplate}'");
                }
            }
        }

        public void RemoveFilter(string searchPattern)
        {
            lock (_lockObject)
            {
                if (_filters.Remove(searchPattern))
                {
                    OnEvent(EventType.Info, $"Удален фильтр: '{searchPattern}'");
                }
            }
        }

        public void UpdateFilterCounter(string searchPattern, int newCounter)
        {
            lock (_lockObject)
            {
                if (_filters.TryGetValue(searchPattern, out var filter))
                {
                    filter.CurrentCounter = newCounter;
                    OnEvent(EventType.Info, $"Счетчик фильтра '{searchPattern}' обновлен на {newCounter}");
                }
            }
        }

        public void StartRenaming(string directoryPath, int scanIntervalMs = 5000)
        {
            if (_isRunning)
            {
                OnEvent(EventType.Warning, "Сервис уже запущен");
                return;
            }

            if (!Directory.Exists(directoryPath))
            {
                OnEvent(EventType.Error, $"Директория не существует: {directoryPath}");
                return;
            }

            _cancellationTokenSource = new CancellationTokenSource();
            _isRunning = true;

            Task.Run(async () => await RenameLoopAsync(directoryPath, scanIntervalMs, _cancellationTokenSource.Token));

            OnEvent(EventType.Info, $"Запущен мониторинг директории: {directoryPath}");
        }

        public void StopRenaming()
        {
            if (!_isRunning) return;

            _cancellationTokenSource?.Cancel();
            _isRunning = false;

            OnEvent(EventType.Info, "Мониторинг директории остановлен");
        }

        private async Task RenameLoopAsync(string directoryPath, int scanIntervalMs, CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(scanIntervalMs, cancellationToken);
                    ProcessDirectory(directoryPath);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    OnEvent(EventType.Error, $"Ошибка в цикле переименования: {ex.Message}", ex);
                    await Task.Delay(scanIntervalMs, cancellationToken);
                }
            }
        }

        private void ProcessDirectory(string directoryPath)
        {
            try
            {
                var files = Directory.GetFiles(directoryPath);

                foreach (var filePath in files)
                {
                    if (!File.Exists(filePath)) continue;

                    var fileName = Path.GetFileName(filePath);
                    var newFileName = ApplyFilters(fileName);

                    if (newFileName != fileName)
                    {
                        RenameFile(filePath, newFileName);
                    }
                }
            }
            catch (Exception ex)
            {
                OnEvent(EventType.Error, $"Ошибка обработки директории: {ex.Message}", ex);
            }
        }

        private string ApplyFilters(string fileName)
        {
            lock (_lockObject)
            {
                var newFileName = fileName;

                FileInfo fileInfo;
                fileInfo = new FileInfo(fileName);

                foreach (var filter in _filters.Values)
                {
                    if (newFileName.Contains(filter.SearchPattern))
                    {
                        var replacement = filter.GetReplacement();
                        newFileName = $"{replacement}{fileInfo.Extension}";
                        filter.CurrentCounter++;

                        OnEvent(EventType.Debug, $"Применен фильтр: '{filter.SearchPattern}' -> '{replacement}'");
                    }
                }

                return newFileName;
            }
        }

        private void RenameFile(string originalPath, string newFileName)
        {
            try
            {
                var directory = Path.GetDirectoryName(originalPath);
                var newPath = Path.Combine(directory, newFileName);

                if (File.Exists(newPath))
                {
                    var nameWithoutExtension = Path.GetFileNameWithoutExtension(newFileName);
                    var extension = Path.GetExtension(newFileName);
                    var counter = 1;

                    do
                    {
                        newFileName = $"{nameWithoutExtension}_{counter++}{extension}";
                        newPath = Path.Combine(directory, newFileName);
                    } while (File.Exists(newPath));
                }

                File.Move(originalPath, newPath);
                OnEvent(EventType.Info, $"Переименован: '{Path.GetFileName(originalPath)}' -> '{newFileName}'");
            }
            catch (Exception ex)
            {
                OnEvent(EventType.Error, $"Ошибка переименования файла '{Path.GetFileName(originalPath)}': {ex.Message}", ex);
            }
        }

        private void OnEvent(EventType eventType, string message, Exception exception = null)
        {
            EventHandler?.Invoke(this, new RenamerEventArgs(eventType, message, exception));
        }

        public void Dispose()
        {
            StopRenaming();
            _cancellationTokenSource?.Dispose();
        }
    }
}
