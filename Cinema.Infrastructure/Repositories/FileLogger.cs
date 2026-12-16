using System;
using System.Collections.Generic;
using System.Text;

namespace Cinema.Infrastructure.Repositories
{
  

public class FileLogger
{
    private readonly string _logFilePath;
    private readonly object _lock = new();

    public FileLogger(string logFilePath = "Data/cinema.log")
    {
        _logFilePath = logFilePath;
        string? directory = Path.GetDirectoryName(_logFilePath);
        if (!string.IsNullOrWhiteSpace(directory))
            Directory.CreateDirectory(directory);
    }

    public void LogInfo(string category, string message)
    {
        WriteLog("INFO", category, message);
    }

    public void LogError(string category, string message, Exception? ex = null)
    {
        string fullMessage = ex is null
            ? message
            : $"{message} | {ex.GetType().Name}: {ex.Message}";

        WriteLog("ERROR", category, fullMessage);
    }

    private void WriteLog(string level, string category, string message)
    {
        string line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level}] [{category}] {message}";
        lock (_lock)
        {
            File.AppendAllText(_logFilePath, line + Environment.NewLine, Encoding.UTF8);
        }
    }
}
}
