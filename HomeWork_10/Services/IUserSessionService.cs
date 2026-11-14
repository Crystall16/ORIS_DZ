public interface IUserSessionService
{
    string CreateSession(string username);
    bool IsValid(string sessionId);
    void RemoveSession(string sessionId);
    string? GetUsername(string sessionId);
}
