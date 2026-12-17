using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace VisualMountParking
{
    /// <summary>
    /// Log persistente su file: %AppData%\VisualMountParking\Logs\VisualMountParking_AAAAMMGG.log
    /// (un file al giorno, i file più vecchi di 30 giorni vengono cancellati all'avvio).
    /// </summary>
    internal static class AppLog
    {
        private static readonly object _lock = new object();
        private const int KeepDays = 30;

        public static string LogFolder { get; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VisualMountParking", "Logs");

        public static string CurrentLogFile => Path.Combine(LogFolder, $"VisualMountParking_{DateTime.Now:yyyyMMdd}.log");

        public static void Info(string message) => Write("INFO ", message);

        public static void Warning(string message) => Write("WARN ", message);

        public static void Error(string message, Exception ex = null)
            => Write("ERROR", ex == null ? message : $"{message}{Environment.NewLine}{ex}");

        private static void Write(string level, string message)
        {
            var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {level} {message}";
            Debug.WriteLine(line);
            try
            {
                lock (_lock)
                {
                    Directory.CreateDirectory(LogFolder);
                    File.AppendAllText(CurrentLogFile, line + Environment.NewLine);
                }
            }
            catch (Exception ex)
            {
                // Il log non deve mai far cadere l'applicazione
                Debug.WriteLine($"AppLog write failed: {ex.Message}");
            }
        }

        public static void DeleteOldFiles()
        {
            try
            {
                if (!Directory.Exists(LogFolder))
                    return;
                var limit = DateTime.Now.AddDays(-KeepDays);
                foreach (var file in Directory.GetFiles(LogFolder, "VisualMountParking_*.log"))
                {
                    if (File.GetLastWriteTime(file) < limit)
                        File.Delete(file);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"AppLog cleanup failed: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Per gli errori di operazioni ripetute in polling (immagine ogni 250 ms, stato della
    /// montatura ogni 500 ms): scrive nel log solo quando l'errore compare o cambia, e quando
    /// l'operazione torna a funzionare, così il log resta leggibile durante una notte intera.
    /// La chiave distingue più operazioni della stessa sorgente (es. le singole proprietà).
    /// </summary>
    internal sealed class LogOnChange
    {
        private readonly string _source;
        private readonly object _lock = new object();
        private readonly Dictionary<string, string> _lastError = new Dictionary<string, string>();

        public LogOnChange(string source)
        {
            _source = source;
        }

        public void Failure(string message, string key = "")
        {
            lock (_lock)
            {
                if (_lastError.TryGetValue(key, out var last) && last == message)
                    return;
                _lastError[key] = message;
            }
            AppLog.Warning($"{Prefix(key)}{message}");
        }

        public void Success(string key = "")
        {
            lock (_lock)
            {
                if (!_lastError.Remove(key))
                    return;
            }
            AppLog.Info($"{Prefix(key)}di nuovo OK");
        }

        private string Prefix(string key) => string.IsNullOrEmpty(key) ? $"{_source}: " : $"{_source} {key}: ";
    }
}
