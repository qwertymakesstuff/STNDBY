using System.Windows;
using System.Windows.Threading;

namespace StandbyDesk;

public partial class LoadingWindow : Window
{
    private readonly DispatcherTimer _timer;
    private readonly UpdateService _updateService = new();
    private double _angle;

    public UpdateCheckResult? UpdateResult { get; private set; }

    public LoadingWindow()
    {
        InitializeComponent();

        Icon = AppIcon.Load();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _timer.Tick += (_, _) => TickClock();
        _timer.Start();
    }

    public async Task CheckForUpdatesAsync()
    {
        UpdateStatusText.Text = "Checking GitHub for updates...";

        var result = await _updateService.CheckAsync();
        UpdateResult = result;

        UpdateStatusText.Text = result.Message;
        UpdateStatusText.Foreground = result.IsUpdateAvailable
            ? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(250, 204, 21))
            : new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(169, 183, 200));
    }

    private void TickClock()
    {
        _angle = (_angle + 12) % 360;
        const double center = 32;
        var radians = _angle * Math.PI / 180;
        var sin = Math.Sin(radians);
        var cos = Math.Cos(radians);

        LoadingSecondHand.X1 = center - sin * 3;
        LoadingSecondHand.Y1 = center + cos * 3;
        LoadingSecondHand.X2 = center + sin * 22;
        LoadingSecondHand.Y2 = center - cos * 22;
    }
}
