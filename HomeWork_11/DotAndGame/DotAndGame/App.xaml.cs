namespace DotAndGame;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var page = new MainPage();
		var window = new Window(page);

		// Закрываем TCP-соединение при закрытии окна.
		window.Destroying += (_, _) => page.Disconnect();

		return window;
	}
}
