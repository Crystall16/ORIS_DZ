using System.Net.Sockets;
using Microsoft.Maui.Controls.Shapes;
using Reversi4.Shared;

namespace Reversi4.Client;

/// <summary>
/// Единственная страница приложения: подключение к серверу, доска и список игроков.
/// Сеть работает асинхронно (await), а полученные сообщения обрабатываются в главном потоке —
/// поэтому окно не «зависает» и мы можем безопасно менять элементы интерфейса.
/// </summary>
public partial class MainPage : ContentPage
{
    // Цвета фишек по номеру игрока: 1 — чёрные, 2 — белые, 3 — красные, 4 — синие
    private static readonly string[] ColorNames = { "", "чёрные", "белые", "красные", "синие" };
    private static readonly Color[] DiscColors =
    {
        Colors.Transparent, Color.FromArgb("#1E1E24"), Color.FromArgb("#F4F4F0"), Color.FromArgb("#E74C3C"), Color.FromArgb("#3498DB")
    };
    private static readonly Color CellColor = Color.FromArgb("#2E7D4F");      // обычная клетка
    private static readonly Color HintColor = Color.FromArgb("#4FB57A");      // клетка, куда можно сходить

    // Сеть
    private TcpClient? _tcp;
    private StreamWriter? _writer;

    // Состояние игры, полученное от сервера
    private string _myNickname = "";
    private int _myNumber;                                          // мой номер 1..4
    private List<PlayerInfo> _players = new();
    private int[][] _board = NewEmptyBoard();                       // доска, которая сейчас нарисована
    private int _currentPlayer;                                     // 0 — игра ещё не началась
    private bool _gameOver;

    // Элементы доски: клетка и фишка в ней
    private readonly Grid[,] _cells = new Grid[8, 8];
    private readonly Ellipse[,] _discs = new Ellipse[8, 8];

    public MainPage()
    {
        InitializeComponent();
        BuildBoard();
    }

    // ---------- Доска ----------

    /// <summary>Создаём 64 клетки. В каждой клетке лежит скрытая фишка (круг), её покажем, когда она понадобится.</summary>
    private void BuildBoard()
    {
        for (int i = 0; i < 8; i++)
        {
            BoardGrid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            BoardGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        }

        for (int r = 0; r < 8; r++)
        {
            for (int c = 0; c < 8; c++)
            {
                int row = r;   // копии нужны, чтобы обработчик нажатия запомнил именно свою клетку
                int col = c;

                var disc = new Ellipse { Margin = 5, IsVisible = false, InputTransparent = true, Stroke = Colors.Gray, StrokeThickness = 1 };
                var cell = new Grid { BackgroundColor = CellColor };
                cell.Children.Add(disc);

                var tap = new TapGestureRecognizer();
                tap.Tapped += async (s, e) => await OnCellTappedAsync(row, col);
                cell.GestureRecognizers.Add(tap);

                BoardGrid.Add(cell, col, row);
                _cells[row, col] = cell;
                _discs[row, col] = disc;
            }
        }
    }

    private static int[][] NewEmptyBoard()
    {
        var board = new int[8][];
        for (int r = 0; r < 8; r++) board[r] = new int[8];
        return board;
    }

    /// <summary>Подгоняем доску под размер окна (доска всегда квадратная).</summary>
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        double size = Math.Min(width - 330, height - 40);
        if (size > 200)
        {
            BoardGrid.WidthRequest = size;
            BoardGrid.HeightRequest = size;
        }
    }

    /// <summary>
    /// Перерисовываем доску по новой, пришедшей от сервера. Сравниваем со старой:
    /// клетка была пустой, а стала занятой — это новая фишка (анимация 1: «выпрыгивает»);
    /// клетка была чужой, а стала другого цвета — фишку перевернули (анимация 2: переворот).
    /// </summary>
    private void ApplyBoard(int[][] newBoard)
    {
        for (int r = 0; r < 8; r++)
        {
            for (int c = 0; c < 8; c++)
            {
                int before = _board[r][c];
                int after = newBoard[r][c];
                if (before == after) continue;

                if (before == 0)
                    _ = PlaceDiscAsync(_discs[r, c], after);
                else
                    _ = FlipDiscAsync(_discs[r, c], after);
            }
        }
        _board = newBoard;
    }

    /// <summary>Анимация 1: новая фишка появляется и слегка «пружинит».</summary>
    private static async Task PlaceDiscAsync(Ellipse disc, int player)
    {
        disc.Fill = new SolidColorBrush(DiscColors[player]);
        disc.Scale = 0;
        disc.IsVisible = true;
        await disc.ScaleToAsync(1, 350, Easing.SpringOut);
    }

    /// <summary>Анимация 2: фишку переворачивают — сжимаем по ширине до нуля, меняем цвет и разворачиваем обратно.</summary>
    private static async Task FlipDiscAsync(Ellipse disc, int player)
    {
        await disc.ScaleXToAsync(0, 150);
        disc.Fill = new SolidColorBrush(DiscColors[player]);
        await disc.ScaleXToAsync(1, 150);
    }

    /// <summary>Подсвечиваем клетки, в которые можно сходить (только в мой ход).</summary>
    private void UpdateHints()
    {
        bool myTurn = _currentPlayer == _myNumber && !_gameOver;
        var game = new Reversi4Game { Board = _board, CurrentPlayer = _currentPlayer };
        for (int r = 0; r < 8; r++)
            for (int c = 0; c < 8; c++)
                _cells[r, c].BackgroundColor = myTurn && game.IsLegalMove(r, c, _myNumber) ? HintColor : CellColor;
    }

    /// <summary>Нажатие на клетку: просто отправляем ход серверу. Правильность хода проверит сервер.</summary>
    private async Task OnCellTappedAsync(int row, int col)
    {
        if (_gameOver || _currentPlayer == 0) return;
        if (_currentPlayer != _myNumber)
        {
            StatusLabel.Text = "Сейчас не ваш ход.";
            return;
        }
        await SendAsync(new Message { Type = MessageType.Move, Row = row, Col = col });
    }

    // ---------- Список игроков и статус ----------

    private void ShowPlayers()
    {
        PlayersLayout.Children.Clear();
        foreach (PlayerInfo p in _players)
        {
            var circle = new Ellipse
            {
                WidthRequest = 24, HeightRequest = 24, VerticalOptions = LayoutOptions.Center,
                Fill = new SolidColorBrush(DiscColors[p.Number]), Stroke = Colors.Gray, StrokeThickness = 1
            };

            string name = p.Nickname + (p.Number == _myNumber ? " (вы)" : "");
            string discs = _currentPlayer == 0 ? "" : $" — {CountDiscs(p.Number)}";
            string turn = p.Number == _currentPlayer && !_gameOver ? "  ◀ ходит" : "";

            var texts = new VerticalStackLayout();
            texts.Children.Add(new Label { Text = name + discs + turn, FontSize = 15 });
            texts.Children.Add(new Label { Text = p.Email, FontSize = 11, TextColor = Colors.Gray });

            var line = new HorizontalStackLayout { Spacing = 10 };
            line.Children.Add(circle);
            line.Children.Add(texts);
            PlayersLayout.Children.Add(line);
        }
    }

    private int CountDiscs(int player)
    {
        int count = 0;
        foreach (int[] row in _board)
            foreach (int cell in row)
                if (cell == player) count++;
        return count;
    }

    private void UpdateStatus()
    {
        if (_gameOver) return;
        if (_currentPlayer == 0)
            StatusLabel.Text = $"Ожидание игроков: {_players.Count} из 4";
        else if (_currentPlayer == _myNumber)
            StatusLabel.Text = $"Ваш ход! Вы играете за {ColorNames[_myNumber]}.";
        else
            StatusLabel.Text = "Ходит " + _players.First(p => p.Number == _currentPlayer).Nickname;
    }

    // ---------- Сеть ----------

    /// <summary>Кнопка «Войти в игру»: подключаемся к серверу и отправляем Join.</summary>
    private async void OnConnectClicked(object? sender, EventArgs e)
    {
        ErrorLabel.Text = "";
        if (!int.TryParse(PortEntry.Text, out int port))
        {
            ErrorLabel.Text = "Порт должен быть числом.";
            return;
        }

        ConnectButton.IsEnabled = false;
        _myNickname = (NicknameEntry.Text ?? "").Trim();
        try
        {
            _tcp = new TcpClient();
            // await не блокирует окно: пока идёт подключение, интерфейс продолжает работать
            await _tcp.ConnectAsync((HostEntry.Text ?? "").Trim(), port).WaitAsync(TimeSpan.FromSeconds(5));

            StreamReader reader = new StreamReader(_tcp.GetStream());
            _writer = new StreamWriter(_tcp.GetStream()) { AutoFlush = true };

            await SendAsync(new Message { Type = MessageType.Join, Nickname = _myNickname, Email = (EmailEntry.Text ?? "").Trim() });

            // Приём сообщений идёт в фоновой задаче, чтобы не занимать главный поток
            TcpClient tcp = _tcp;
            _ = Task.Run(() => ReceiveLoopAsync(reader, tcp));
        }
        catch (Exception)
        {
            ErrorLabel.Text = "Не удалось подключиться к серверу.";
            ConnectButton.IsEnabled = true;
        }
    }

    /// <summary>Читает строки от сервера, пока соединение не закроется.</summary>
    private async Task ReceiveLoopAsync(StreamReader reader, TcpClient tcp)
    {
        try
        {
            while (true)
            {
                string? line = await reader.ReadLineAsync();
                if (line == null) break;                                  // сервер закрыл соединение
                Message message = Message.FromLine(line);
                // менять интерфейс можно только из главного потока
                MainThread.BeginInvokeOnMainThread(() => HandleMessage(message));
            }
        }
        catch (Exception)
        {
            // соединение оборвалось
        }
        MainThread.BeginInvokeOnMainThread(() => OnDisconnected(tcp));
    }

    private async Task SendAsync(Message message)
    {
        try
        {
            await _writer!.WriteLineAsync(message.ToLine());
        }
        catch (Exception)
        {
            StatusLabel.Text = "Не удалось отправить сообщение.";
        }
    }

    /// <summary>Что делать с сообщением от сервера (выполняется в главном потоке).</summary>
    private void HandleMessage(Message message)
    {
        switch (message.Type)
        {
            case MessageType.PlayerList:
                _players = message.Players!;
                _myNumber = _players.First(p => p.Nickname == _myNickname).Number;
                ConnectPanel.IsVisible = false;          // вход принят — показываем игру
                GamePanel.IsVisible = true;
                ShowPlayers();
                UpdateStatus();
                break;

            case MessageType.GameState:
                _currentPlayer = message.CurrentPlayer;
                ApplyBoard(message.Board!);
                ShowPlayers();
                UpdateStatus();
                UpdateHints();
                break;

            case MessageType.GameOver:
                _gameOver = true;
                UpdateHints();
                ShowPlayers();
                _ = ShowGameOverAsync(message);
                break;

            case MessageType.Error:
                if (GamePanel.IsVisible)
                {
                    StatusLabel.Text = message.Text ?? "Ошибка.";
                }
                else
                {
                    ErrorLabel.Text = message.Text ?? "Ошибка.";
                    ConnectButton.IsEnabled = true;
                }
                break;
        }
    }

    /// <summary>Сообщение о победе. Победителю — «Вы победили!», остальным — кто победил.</summary>
    private async Task ShowGameOverAsync(Message message)
    {
        StatusLabel.Text = message.Text ?? "";
        string title = message.Winner == _myNickname && _myNickname != "" ? "Вы победили! 🏆" : "Игра окончена";
        await DisplayAlertAsync(title, message.Text, "OK");
        BackToConnect();
    }

    /// <summary>Соединение закрылось. Если игра уже закончилась — это нормально (сервер сам закрывает).</summary>
    private async void OnDisconnected(TcpClient tcp)
    {
        if (tcp != _tcp || _gameOver) return;   // это закрылось старое соединение или игра уже окончена

        if (GamePanel.IsVisible)
        {
            await DisplayAlertAsync("Соединение потеряно", "Связь с сервером прервалась.", "OK");
            BackToConnect();
        }
        else if (ErrorLabel.Text == "")
        {
            ErrorLabel.Text = "Соединение с сервером закрыто.";
            ConnectButton.IsEnabled = true;
        }
    }

    /// <summary>Вернуться на экран входа и очистить состояние.</summary>
    private void BackToConnect()
    {
        _tcp?.Close();
        _tcp = null;
        _gameOver = false;
        _currentPlayer = 0;
        _myNumber = 0;
        _board = NewEmptyBoard();
        foreach (Ellipse disc in _discs) disc.IsVisible = false;
        GamePanel.IsVisible = false;
        ConnectPanel.IsVisible = true;
        ConnectButton.IsEnabled = true;
    }
}
