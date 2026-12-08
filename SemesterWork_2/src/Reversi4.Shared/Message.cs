using System.Text.Json;
using System.Text.Json.Serialization;

namespace Reversi4.Shared;

/// <summary>
/// Типы сообщений протокола. Нумерация с 1, чтобы значение по умолчанию (0) не совпадало ни с одним типом.
/// В JSON тип записывается словом, например "Move".
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum MessageType
{
    Join = 1,       // клиент → сервер: вход в игру (Nickname, Email)
    PlayerList,     // сервер → клиенты: кто сейчас подключён (Players)
    GameState,      // сервер → клиенты: доска и чей ход (Board, CurrentPlayer)
    Move,           // клиент → сервер: ход (Row, Col)
    GameOver,       // сервер → клиенты: игра окончена (Winner, Text)
    Error           // сервер → клиент: что-то не так (Text)
}

/// <summary>Один игрок в списке PlayerList.</summary>
public class PlayerInfo
{
    public int Number { get; set; }          // номер 1..4 (он же цвет фишек)
    public string Nickname { get; set; } = "";
    public string Email { get; set; } = "";
}

/// <summary>
/// Сообщение протокола. Как на практике 12, один класс на все типы: в зависимости от Type
/// заполнены только нужные поля (остальные пустые).
///
/// По сети сообщение идёт одной строкой: JSON → шифрование (Crypto) → Base64 → символ конца строки.
/// Пустые поля (null и 0) в JSON не записываются — так сообщения короче; при чтении они снова становятся null и 0.
/// </summary>
public class Message
{
    public MessageType Type { get; set; }

    // Join
    public string? Nickname { get; set; }
    public string? Email { get; set; }

    // PlayerList
    public List<PlayerInfo>? Players { get; set; }

    // GameState
    public int[][]? Board { get; set; }
    public int CurrentPlayer { get; set; }

    // Move
    public int Row { get; set; }
    public int Col { get; set; }

    // GameOver (Winner — ник победителя, пусто при ничьей или прерванной игре) и Error
    public string? Winner { get; set; }
    public string? Text { get; set; }

    private static readonly JsonSerializerOptions Options = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault
    };

    /// <summary>Превратить сообщение в строку для отправки (JSON, зашифрованный и записанный в Base64).</summary>
    public string ToLine()
    {
        string json = JsonSerializer.Serialize(this, Options);
        return Crypto.Encrypt(json);
    }

    /// <summary>Разобрать строку, полученную по сети. Если строка испорчена — бросает исключение.</summary>
    public static Message FromLine(string line)
    {
        string json = Crypto.Decrypt(line);
        Message? message = JsonSerializer.Deserialize<Message>(json, Options);
        if (message == null || message.Type == 0)
            throw new FormatException("Неизвестное сообщение.");
        return message;
    }

    /// <summary>Расшифрованный JSON (для README и отладки).</summary>
    public string ToJson() => JsonSerializer.Serialize(this, Options);
}
