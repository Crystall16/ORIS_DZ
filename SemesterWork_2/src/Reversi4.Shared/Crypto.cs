using System.Security.Cryptography;
using System.Text;

namespace Reversi4.Shared;

/// <summary>
/// Шифрование сообщений: AES-256 с общим ключом, который зашит в код сервера и клиента.
/// Для каждого сообщения создаётся новый случайный IV (вектор инициализации), он передаётся
/// в начале сообщения. Результат — одна строка Base64, её удобно отправлять строкой по TCP.
/// </summary>
public static class Crypto
{
    // Общий ключ (32 байта) получаем из секретной фразы
    private static readonly byte[] Key = SHA256.HashData(Encoding.UTF8.GetBytes("Reversi4-KFU-ITIS-2026"));

    /// <summary>Текст → зашифрованная строка Base64 (первые 16 байт — IV).</summary>
    public static string Encrypt(string text)
    {
        using Aes aes = Aes.Create();
        aes.Key = Key;
        aes.GenerateIV();
        byte[] encrypted = aes.EncryptCbc(Encoding.UTF8.GetBytes(text), aes.IV);
        return Convert.ToBase64String(aes.IV.Concat(encrypted).ToArray());
    }

    /// <summary>Зашифрованная строка Base64 → исходный текст. При ошибке бросает исключение.</summary>
    public static string Decrypt(string base64)
    {
        byte[] all = Convert.FromBase64String(base64);
        byte[] iv = all.Take(16).ToArray();
        byte[] encrypted = all.Skip(16).ToArray();

        using Aes aes = Aes.Create();
        aes.Key = Key;
        return Encoding.UTF8.GetString(aes.DecryptCbc(encrypted, iv));
    }
}
