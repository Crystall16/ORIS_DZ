using System.Collections.ObjectModel;
using DotAndGame.Graphics;
using DotAndGame.Services;
using DotAndGame.Shared;

namespace DotAndGame;

public partial class MainPage : ContentPage
{
    // Для Android-эмулятора вместо 127.0.0.1 используйте 10.0.2.2.
    private const string ServerHost = "127.0.0.1";
    private const int ServerPort = 8888;

    private readonly GameFieldDrawable _gameField = new();
    private TcpGameClient? _client;

    public ObservableCollection<Player> Players { get; }
        = new();

    public MainPage()
    {
        InitializeComponent();
        PlayersCollectionView.ItemsSource = Players;
        GameGraphicsView.Drawable = _gameField;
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

        var client = new TcpGameClient();
        client.MessageReceived += OnMessageReceived;
        client.ConnectionLost += OnConnectionLost;

        _client = client;

        try
        {
            await client.ConnectAsync(
                ServerHost,
                ServerPort,
                userName);

            if (_client != client)
            {
                // Сервер уже отклонил подключение или соединение потеряно.
                return;
            }

            ResetField();
            TitleLabel.Text = $"DotAndGame — {userName}";
            LoginLayout.IsVisible = false;
            GameLayout.IsVisible = true;
        }
        catch (Exception ex)
        {
            client.Dispose();
            _client = null;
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

    private async void GameGraphicsView_StartInteraction(
        object? sender,
        TouchEventArgs e)
    {
        if (e.Touches.Length == 0 || _client is null)
        {
            return;
        }

        PointF touch = e.Touches[0];

        if (GameGraphicsView.Width <= 0 ||
            GameGraphicsView.Height <= 0)
        {
            return;
        }

        // Относительные координаты не зависят от размера поля.
        float x = (float)(
            touch.X / GameGraphicsView.Width);
        float y = (float)(
            touch.Y / GameGraphicsView.Height);

        if (x < 0 || x > 1 || y < 0 || y > 1)
        {
            return;
        }

        try
        {
            // Точка появится на поле только после подтверждения сервера.
            await _client.SendPointAsync(x, y);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Ошибка отправки",
                ex.Message,
                "ОК");
        }
    }

    private void OnMessageReceived(GameMessage message)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            switch (message.Type)
            {
                case MessageTypes.GameState:
                    ReplacePlayers(message.Players);
                    _gameField.Points.Clear();
                    _gameField.Points.AddRange(message.Points ?? []);
                    GameGraphicsView.Invalidate();
                    break;

                case MessageTypes.Players:
                    ReplacePlayers(message.Players);
                    break;

                case MessageTypes.PointAdded:
                    _gameField.Points.Add(new GamePoint
                    {
                        X = message.X,
                        Y = message.Y,
                        PlayerId = message.PlayerId!,
                        Color = message.Color ?? string.Empty
                    });
                    GameGraphicsView.Invalidate();
                    break;

                case MessageTypes.Error:
                    ShowErrorAndLeave(message.Text ?? "Сервер отклонил подключение.");
                    break;
            }
        });
    }

    private void OnConnectionLost(string reason)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            ShowErrorAndLeave($"{reason} Подключитесь заново.");
        });
    }

    private async void ShowErrorAndLeave(string text)
    {
        if (_client is null)
        {
            return;
        }

        Disconnect();
        GameLayout.IsVisible = false;
        LoginLayout.IsVisible = true;

        await DisplayAlertAsync("Соединение потеряно", text, "ОК");
    }

    private void ReplacePlayers(List<Player>? players)
    {
        Players.Clear();

        foreach (Player player in players ?? [])
        {
            Players.Add(player);
        }
    }

    private void ResetField()
    {
        Players.Clear();
        _gameField.Points.Clear();
        GameGraphicsView.Invalidate();
    }

    /// <summary>
    /// Закрывает соединение с сервером.
    /// </summary>
    public void Disconnect()
    {
        _client?.Dispose();
        _client = null;
    }
}
