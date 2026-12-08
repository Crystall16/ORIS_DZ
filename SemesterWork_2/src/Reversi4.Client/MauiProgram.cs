namespace Reversi4.Client;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        return MauiApp.CreateBuilder().UseMauiApp<App>().Build();
    }
}
