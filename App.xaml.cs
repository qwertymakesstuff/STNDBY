using System.Windows;

namespace StandbyDesk;

public partial class App : Application
{
    private async void Application_Startup(object sender, StartupEventArgs e)
    {
        var loadingWindow = new LoadingWindow();
        loadingWindow.Show();

        var minimumLoadTime = Task.Delay(1400);
        var updateCheck = loadingWindow.CheckForUpdatesAsync();
        await Task.WhenAll(minimumLoadTime, updateCheck);

        if (loadingWindow.UpdateResult?.IsUpdateAvailable == true)
        {
            await Task.Delay(700);
        }

        var mainWindow = new MainWindow();
        MainWindow = mainWindow;
        mainWindow.Show();
        loadingWindow.Close();
    }
}
