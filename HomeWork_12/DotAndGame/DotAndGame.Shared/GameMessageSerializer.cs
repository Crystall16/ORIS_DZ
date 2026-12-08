using System.Text.Json;
using System.Text.Json.Serialization;

namespace DotAndGame.Shared;

/// <summary>
/// Преобразует сообщения в строку JSON и обратно.
/// </summary>
public static class GameMessageSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static string Serialize(GameMessage message)
        => JsonSerializer.Serialize(message, Options);

    /// <summary>
    /// Разбирает строку JSON; для некорректных данных возвращает null.
    /// </summary>
    public static GameMessage? TryDeserialize(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<GameMessage>(json, Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
