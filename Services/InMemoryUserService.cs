using SimpleChat.Models;

namespace SimpleChat.Services;

public class InMemoryUserService : IUserService
{
    private readonly List<User> _users = new List<User>();
    private readonly object _lock = new();
    private readonly ILogger<InMemoryUserService> _logger;
    private int _nextId = 1;

    public InMemoryUserService(ILogger<InMemoryUserService> logger)
    {
        _logger = logger;

        SeedUser("Ivan", "ivan@mail.ru");
        SeedUser("Anna", "anna@yandex.ru");
        SeedUser("Petr", "petr@mail.ru");
        SeedUser("Elena", "elena@gmail.com");
        SeedUser("John", "john@example.com");
        SeedUser("Alice", "alice@example.com");
        SeedUser("Maria", "maria@mail.ru");
        SeedUser("Sergey", "sergey@yandex.ru");
        SeedUser("Olga", "olga@gmail.com");
        SeedUser("Dmitry", "dmitry@mail.ru");
        SeedUser("Ekaterina", "ekaterina@test.com");
        SeedUser("Michael", "michael@example.com");
        SeedUser("Julia", "julia@mail.ru");
        SeedUser("Alexey", "alexey@yandex.ru");
        SeedUser("Tatiana", "tatiana@gmail.com");
        SeedUser("Andrey", "andrey@mail.ru");
        SeedUser("Svetlana", "svetlana@test.com");
        SeedUser("Maxim", "maxim@example.com");
        SeedUser("Irina", "irina@mail.ru");
        SeedUser("Oleg", "oleg@yandex.ru");
        SeedUser("Natalia", "natalia@gmail.com");
        SeedUser("Pavel", "pavel@mail.ru");
        SeedUser("Anastasia", "anastasia@test.com");
        SeedUser("Roman", "roman@example.com");
        SeedUser("Victoria", "victoria@mail.ru");
        SeedUser("Denis", "denis@yandex.ru");
        SeedUser("Ksenia", "ksenia@gmail.com");
        SeedUser("Artem", "artem@mail.ru");
        SeedUser("Alina", "alina@test.com");
        SeedUser("Nikita", "nikita@example.com");
        SeedUser("Yulia", "yulia@mail.ru");
        SeedUser("Kirill", "kirill@yandex.ru");
        SeedUser("Sofia", "sofia@gmail.com");
        SeedUser("Egor", "egor@mail.ru");
        SeedUser("Valeria", "valeria@test.com");
        SeedUser("Vladislav", "vladislav@example.com");
        SeedUser("Daria", "daria@mail.ru");
        SeedUser("Anton", "anton@yandex.ru");
        SeedUser("Polina", "polina@gmail.com");
        SeedUser("Gleb", "gleb@mail.ru");
    }

    private void SeedUser(string name, string email)
    {
        User newUser = new User
        {
            UserName = name,
            Email = email
        };
        Create(newUser);
    }

    public List<User> GetAll()
    {
        lock (_lock)
        {
            return _users.ToList();
        }
    }

    public User? GetById(int id)
    {
        User? user;
        lock (_lock)
        {
            user = _users.FirstOrDefault(u => u.Id == id);
        }

        if (user is null)
        {
            _logger.LogWarning("Пользователь с Id={UserId} не найден", id);
        }
        else
        {
            _logger.LogInformation("Пользователь {UserId} получен", id);
        }

        return user;
    }

    public User Create(User user)
    {
        lock (_lock)
        {
            user.Id = _nextId++;
            user.CreatedAt = DateTime.UtcNow;
            user.LastActivityAt = DateTime.UtcNow;
            _users.Add(user);
        }

        _logger.LogInformation("Создан пользователь {UserId} «{UserName}»", user.Id, user.UserName);
        return user;
    }

    public List<User> GetPaged(int page, int pageSize)
    {
        lock (_lock)
        {
            int skipCount = (page - 1) * pageSize;
            return _users.Skip(skipCount).Take(pageSize).ToList();
        }
    }

    public bool Delete(int id)
    {
        lock (_lock)
        {
            var user = _users.FirstOrDefault(u => u.Id == id);
            if (user == null)
            {
                return false;
            }
            return _users.Remove(user);
        }
    }
}