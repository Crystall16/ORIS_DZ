using System.Net.Sockets;

string host = args.Length > 0 ? args[0] : "127.0.0.1";
int port = args.Length > 1 ? int.Parse(args[1]) : 8888;

using TcpClient client = new TcpClient();
Console.Write("Введите свое имя: ");
string? userName = Console.ReadLine();

if (string.IsNullOrWhiteSpace(userName))
{
    Console.WriteLine("Имя не может быть пустым.");
    return;
}

Console.WriteLine($"Добро пожаловать, {userName}");

StreamReader? reader = null;
StreamWriter? writer = null;

try
{
    await client.ConnectAsync(host, port); // подключение клиента
    reader = new StreamReader(client.GetStream());
    writer = new StreamWriter(client.GetStream()) { AutoFlush = true };

    // запускаем получение данных
    Task receiveTask = ReceiveMessageAsync(reader);
    // запускаем ввод сообщений
    Task sendTask = SendMessageAsync(writer);

    // завершаем работу, когда закончился ввод или сервер закрыл соединение
    await Task.WhenAny(receiveTask, sendTask);
}
catch (Exception ex)
{
    Console.WriteLine($"Ошибка: {ex.Message}");
}

writer?.Close();
reader?.Close();

// отправка сообщений
async Task SendMessageAsync(StreamWriter writer)
{
    // сначала отправляем имя
    await writer.WriteLineAsync(userName);
    Console.WriteLine("Для отправки сообщений введите сообщение и нажмите Enter (пустая строка или Ctrl+Z/Ctrl+D - выход)");

    while (true)
    {
        string? message = Console.ReadLine();

        if (string.IsNullOrEmpty(message))
        {
            break;
        }

        await writer.WriteLineAsync(message);
    }
}

// получение сообщений
async Task ReceiveMessageAsync(StreamReader reader)
{
    try
    {
        while (true)
        {
            // считываем ответ в виде строки
            string? message = await reader.ReadLineAsync();

            // null означает, что сервер закрыл соединение
            if (message is null)
            {
                Console.WriteLine("Соединение с сервером потеряно.");
                break;
            }

            // если пустой ответ, ничего не выводим на консоль
            if (message.Length == 0)
            {
                continue;
            }

            Print(message); // вывод сообщения
        }
    }
    catch (IOException)
    {
        Console.WriteLine("Соединение с сервером прервано.");
    }
}

// чтобы полученное сообщение не накладывалось на ввод нового сообщения
void Print(string message)
{
    if (OperatingSystem.IsWindows() && !Console.IsInputRedirected)
    {
        var position = Console.GetCursorPosition(); // получаем текущую позицию курсора
        int left = position.Left; // смещение в символах относительно левого края
        int top = position.Top; // смещение в строках относительно верха

        // копируем ранее введенные символы в строке на следующую строку
        Console.MoveBufferArea(0, top, left, 1, 0, top + 1);
        // устанавливаем курсор в начало текущей строки
        Console.SetCursorPosition(0, top);
        // в текущей строке выводит полученное сообщение
        Console.WriteLine(message);
        // переносим курсор на следующую строку
        // и пользователь продолжает ввод уже на следующей строке
        Console.SetCursorPosition(left, top + 1);
    }
    else
    {
        Console.WriteLine(message);
    }
}
