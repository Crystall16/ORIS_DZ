using System.Text.Json;

namespace MiniHttpServer.Framework.Configuration;

/// <summary>
/// Настройки сервера из settings.json.
/// </summary>
public sealed class AppSettings
{
    public string Host { get; set; } = "127.0.0.1";

    public int Port { get; set; } = 5000;

    public string StaticDirectory { get; set; } = "static";

    public string Prefix => $"http://{Host}:{Port}/";

    public static AppSettings Load()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "settings.json");

        if (!File.Exists(path))
        {
            return new AppSettings();
        }

        return JsonSerializer.Deserialize<AppSettings>(
            File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? new AppSettings();
    }
}
