namespace Reversi4.Client;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
        UserAppTheme = AppTheme.Light;   // всегда светлая тема
    }

    // Создаём окно с нашей единственной страницей
    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new MainPage()) { Title = "Reversi4", Width = 900, Height = 650 };
    }
}
