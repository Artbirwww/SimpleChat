namespace SimpleChat.Services;

public class UserStatsService : IUserStatsService
{
    private readonly IUserService _userService;

    public UserStatsService(IUserService userService)
    {
        _userService = userService;
    }

    public int GetTotalCount()
    {
        var users = _userService.GetAll();
        return users.Count;
    }

    public string GetLastUserName()
    {
        var users = _userService.GetAll();
        if (users.Count == 0)
        {
            return "Нет пользователей";
        }

        var lastUser = users
            .OrderByDescending(u => u.CreatedAt)
            .ThenByDescending(u => u.Id)
            .First();

        return lastUser.UserName;
    }
}