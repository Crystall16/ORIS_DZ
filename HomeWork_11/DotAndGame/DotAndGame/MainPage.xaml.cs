using System.Collections.ObjectModel;
using DotAndGame.Services;

namespace DotAndGame;

public partial class MainPage : ContentPage
{
    // Для Android-эмулятора вместо 127.0.0.1 используйте 10.0.2.2.
    private const string ServerHost = "127.0.0.1";
    private const int ServerPort = 8888;

    private TcpChatClient? _client;
    private string _userName = string.Empty;

    public ObservableCollection<string> Messages { get; }
        = new();

    public MainPage()
    {
        InitializeComponent();
        MessagesCollectionView.ItemsSource = Messages;
    }

    private async void ConnectButton_Clicked(
        object? sender,
        EventArgs e)
    {
        string userName =
            UserNameEntry.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(userName))
        {
            await DisplayAlertAsync(
                "Ошибка",
                "Введите имя пользователя",
                "ОК");
            return;
        }

        ConnectButton.IsEnabled = false;

        var client = new TcpChatClient();
        client.MessageReceived += OnMessageReceived;
        client.ConnectionLost += OnConnectionLost;

        try
        {
            await client.ConnectAsync(
                ServerHost,
                ServerPort,
                userName);

            _client = client;
            _userName = userName;
            Messages.Clear();
            UserNameLabel.Text =
                $"Пользователь: {userName}";
            LoginLayout.IsVisible = false;
            ChatLayout.IsVisible = true;
        }
        catch (Exception ex)
        {
            client.Dispose();
            await DisplayAlertAsync(
                "Ошибка подключения",
                ex.Message,
                "ОК");
        }
        finally
        {
            ConnectButton.IsEnabled = true;
        }
    }

    private async void SendButton_Clicked(
        object? sender,
        EventArgs e)
    {
        string message =
            MessageEntry.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(message) || _client is null)
        {
            return;
        }

        try
        {
            await _client.SendMessageAsync(message);
            MessageEntry.Text = string.Empty;

            // Сервер не отправляет сообщение обратно автору,
            // поэтому показываем его локально.
            AddMessage($"{_userName}: {message}");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Ошибка отправки",
                ex.Message,
                "ОК");
        }
    }

    private void OnMessageReceived(string message)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            AddMessage(message);
        });
    }

    private void OnConnectionLost(string reason)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            Disconnect();
            ChatLayout.IsVisible = false;
            LoginLayout.IsVisible = true;

            await DisplayAlertAsync(
                "Соединение потеряно",
                $"{reason} Подключитесь заново.",
                "ОК");
        });
    }

    /// <summary>
    /// Закрывает соединение с сервером.
    /// </summary>
    public void Disconnect()
    {
        _client?.Dispose();
        _client = null;
    }

    private void AddMessage(string message)
    {
        Messages.Add(message);
        MessagesCollectionView.ScrollTo(
            Messages.Count - 1,
            position: ScrollToPosition.End,
            animate: false);
    }
}
