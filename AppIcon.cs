using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace StandbyDesk;

public static class AppIcon
{
    public static ImageSource Load()
    {
        var uri = new Uri("pack://application:,,,/assets/brand/stndby.png", UriKind.Absolute);
        return BitmapFrame.Create(uri);
    }
}
