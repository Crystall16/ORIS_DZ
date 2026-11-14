using System.Collections.Concurrent;

public class UserSessionService : IUserSessionService
{
    private readonly ConcurrentDictionary<string, string> sessions = new();

    public string CreateSession(string username)
    {
        var id = Guid.NewGuid().ToString();
        sessions[id] = username;
        return id;
    }

    public bool IsValid(string sessionId)
    {
        return !string.IsNullOrEmpty(sessionId) && sessions.ContainsKey(sessionId);
    }

    public void RemoveSession(string sessionId)
    {
        sessions.TryRemove(sessionId, out _);
    }

    public string? GetUsername(string sessionId)
    {
        sessions.TryGetValue(sessionId, out var name);
        return name;
    }
}
