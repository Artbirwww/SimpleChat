namespace SimpleChat.Services;

public class FileOperationLogger : IOperationLogger
{
    private static readonly object _lock = new();
    private readonly string _filePath = "operations.log";

    public void Log(string message)
    {
        string logMessage = $"[FILE] {DateTime.Now}: {message}{Environment.NewLine}";
        lock (_lock)
        {
            File.AppendAllText(_filePath, logMessage);
        }
    }
}