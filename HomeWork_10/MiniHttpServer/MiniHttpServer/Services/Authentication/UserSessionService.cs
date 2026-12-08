using System.Collections.Concurrent;
using MiniHttpServer.Framework.Authentication;

namespace MiniHttpServer.Services.Authentication;

/// <summary>
/// Реализует управление пользовательскими сеансами
/// с хранением данных в оперативной памяти.
/// </summary>
public sealed class UserSessionService : IUserSessionService
{
    private static readonly TimeSpan DefaultLifetime =
        TimeSpan.FromMinutes(30);

    private readonly ConcurrentDictionary<string, SessionInfo>
        _sessions = new();

    private readonly TimeSpan _sessionLifetime;
    private readonly TimeProvider _timeProvider;

    /// <param name="sessionLifetime">
    /// Время жизни сеанса (по умолчанию 30 минут).
    /// </param>
    /// <param name="timeProvider">
    /// Источник времени (по умолчанию системные часы);
    /// подменяется в модульных тестах.
    /// </param>
    public UserSessionService(
        TimeSpan? sessionLifetime = null,
        TimeProvider? timeProvider = null)
    {
        _sessionLifetime = sessionLifetime ?? DefaultLifetime;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc />
    public string CreateSession(int userId)
    {
        string sessionId = Guid.NewGuid().ToString("N");
        var session = new SessionInfo(
            userId,
            _timeProvider.GetUtcNow().Add(_sessionLifetime));

        if (!_sessions.TryAdd(sessionId, session))
        {
            throw new InvalidOperationException(
                "Не удалось создать уникальный сеанс.");
        }

        return sessionId;
    }

    /// <inheritdoc />
    public int? GetUserId(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return null;
        }

        if (!_sessions.TryGetValue(
                sessionId,
                out SessionInfo? session))
        {
            return null;
        }

        if (session.ExpiresAt <= _timeProvider.GetUtcNow())
        {
            _sessions.TryRemove(sessionId, out _);
            return null;
        }

        return session.UserId;
    }

    /// <inheritdoc />
    public void RemoveSession(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return;
        }

        _sessions.TryRemove(sessionId, out _);
    }

    /// <summary>
    /// Содержит информацию о пользовательском сеансе.
    /// </summary>
    /// <param name="UserId">
    /// Идентификатор пользователя.
    /// </param>
    /// <param name="ExpiresAt">
    /// Момент окончания действия сеанса.
    /// </param>
    private sealed record SessionInfo(
        int UserId,
        DateTimeOffset ExpiresAt);
}
