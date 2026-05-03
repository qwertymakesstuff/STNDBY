using System.Windows;

namespace StandbyDesk;

public partial class App : Application
{
    private async void Application_Startup(object sender, StartupEventArgs e)
    {
        var loadingWindow = new LoadingWindow();
        loadingWindow.Show();

        await Task.Delay(1400);

        var mainWindow = new MainWindow();
        MainWindow = mainWindow;
        mainWindow.Show();
        loadingWindow.Close();
    }
}
