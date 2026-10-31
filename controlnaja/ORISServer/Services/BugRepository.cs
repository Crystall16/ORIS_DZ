using MyServer.Models;

namespace MyServer.Services;

public class BugRepository
{
    private readonly List<Bug> _bugs = new();
    private int _nextId = 1;
    private readonly object _lock = new();

    public BugRepository(bool seedTestData = false)
    {
        if (seedTestData)
        {
            Create("[Тестовая] Ошибка при открытии главной страницы", "medium");
            Create("[Тестовая] Критический сбой при сохранении данных", "critical");
            Create("[Тестовая] Незначительная опечатка в подписи кнопки", "low");
        }
    }

    public List<Bug> GetAll(string? severity = null)
    {
        lock (_lock)
        {
            if (string.IsNullOrWhiteSpace(severity))
                return _bugs.ToList();

            return _bugs
                .Where(b => b.Severity.Equals(severity, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
    }

    public Bug? GetById(int id)
    {
        lock (_lock)
            return _bugs.FirstOrDefault(b => b.Id == id);
    }

    public Bug Create(string description, string severity)
    {
        lock (_lock)
        {
            var bug = new Bug
            {
                Id = _nextId++,
                Description = description,
                Severity = severity.ToLowerInvariant(),
                Status = "open"
            };
            _bugs.Add(bug);
            return bug;
        }
    }

    public bool Update(int id, string description, string severity, string status)
    {
        lock (_lock)
        {
            var bug = _bugs.FirstOrDefault(b => b.Id == id);
            if (bug == null)
                return false;

            bug.Description = description;
            bug.Severity = severity.ToLowerInvariant();
            bug.Status = status.ToLowerInvariant();
            return true;
        }
    }

    public int CountOpenCritical()
    {
        lock (_lock)
            return _bugs.Count(b =>
                b.Status.Equals("open", StringComparison.OrdinalIgnoreCase) &&
                b.Severity.Equals("critical", StringComparison.OrdinalIgnoreCase));
    }

    // Для тестов: сброс состояния
    public void Clear()
    {
        lock (_lock)
        {
            _bugs.Clear();
            _nextId = 1;
        }
    }
}
