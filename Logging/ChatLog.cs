namespace SimpleChat.Logging;

public static partial class ChatLog
{
    [LoggerMessage(EventId = 1001, Level = LogLevel.Information, Message = "Пользователь {UserId} просмотрен")]
    public static partial void UserViewed(ILogger logger, int userId);
}