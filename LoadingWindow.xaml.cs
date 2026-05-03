using System.Windows;
using System.Windows.Threading;

namespace StandbyDesk;

public partial class LoadingWindow : Window
{
    private readonly DispatcherTimer _timer;
    private double _angle;

    public LoadingWindow()
    {
        InitializeComponent();

        Icon = AppIcon.Load();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _timer.Tick += (_, _) => TickClock();
        _timer.Start();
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
