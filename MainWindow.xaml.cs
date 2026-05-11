using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Windows.Media.Animation;
using System.IO;

namespace StandbyDesk;

public partial class MainWindow : Window
{
    private readonly AppSettings _settings;
    private readonly DispatcherTimer _clockTimer;
    private readonly DispatcherTimer _mediaTimer;
    private readonly MediaSessionService _mediaService = new();
    private readonly AudioVolumeService _volumeService = new();
    private Theme _theme = Theme.Default;
    private int _activeModuleIndex;
    private bool _isFullscreen;
    private WindowState _previousState;
    private WindowStyle _previousStyle;
    private ResizeMode _previousResizeMode;
    private bool _showHotkeys;
    private string _outsideTemperature = "Loading";
    private string _outsideLocation = "Detecting location";
    private string _outsideSource = "Open-Meteo";
    private MusicSnapshot _music = new(false, false, "Not connected", "Play something in YouTube Music", "Waiting for media-session metadata", null, "No active media session");
    private string _lastModuleType = "";
    private double _volumeLevel = 50;
    private bool _isChangingVolume;
    private bool _isApplyingSettingsControls;

    public MainWindow()
    {
        InitializeComponent();

        Icon = AppIcon.Load();

        _settings = AppSettings.Load();
        _activeModuleIndex = Math.Clamp(_settings.StartModuleIndex, 0, Math.Max(0, _settings.Modules.Count - 1));
        _showHotkeys = _settings.ShowHotkeys;
        ApplyStartupPreference();

        _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _clockTimer.Tick += (_, _) => RefreshTime();
        _clockTimer.Start();

        _mediaTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _mediaTimer.Tick += async (_, _) => await RefreshMediaAsync();
        _mediaTimer.Start();

        ApplyTheme();
        PopulateThemeSelector();
        ApplySettingsControls();
        RefreshTime();
        RenderModule();
        _ = RefreshWeatherAsync();
        _ = RefreshMediaAsync();
        RefreshVolume();
        _ = FadeStartupHintAsync();

        Loaded += MainWindow_Loaded;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        if (!_settings.StartFullscreen || _isFullscreen)
        {
            return;
        }

        Dispatcher.BeginInvoke(new Action(ToggleFullscreen), DispatcherPriority.ApplicationIdle);
    }

    private void RefreshTime()
    {
        var now = DateTime.Now;
        ClockDateText.Text = now.ToString(_settings.DateFormat);
        UpdateClockHands(now);

        if (CurrentModule().Type.Equals("timeText", StringComparison.OrdinalIgnoreCase))
        {
            RenderModule();
        }
    }

    private void RenderModule()
    {
        ModuleBody.Children.Clear();

        var module = CurrentModule();
        var moduleType = module.Type.ToLowerInvariant();
        ModuleTitleText.Text = module.Title;
        AnimateModuleTitle(moduleType);
        _lastModuleType = moduleType;

        switch (moduleType)
        {
            case "temperature":
                AddText(_outsideTemperature, _theme.ModuleValueFontSize, FontWeights.SemiBold);
                AddText(_outsideLocation, _theme.ModuleSubtitleFontSize, FontWeights.Medium);
                AddText(_outsideSource, Math.Max(14, _theme.ModuleSubtitleFontSize * 0.7), FontWeights.Medium);
                break;
            case "timetext":
                AddText(DateTime.Now.ToString(module.Format ?? _settings.TextTimeFormat), _theme.ModuleValueFontSize, FontWeights.SemiBold);
                AddText(module.Subtitle ?? "Current time", _theme.ModuleSubtitleFontSize, FontWeights.Medium);
                break;
            case "message":
                AddText(module.Value ?? "Add a message in appsettings.json", _theme.ModuleMessageFontSize, FontWeights.SemiBold);
                if (!string.IsNullOrWhiteSpace(module.Subtitle))
                {
                    AddText(module.Subtitle, _theme.ModuleSubtitleFontSize, FontWeights.Medium);
                }
                break;
            case "youtubemusic":
                AddMusicModule();
                break;
            default:
                AddText("Unknown module", _theme.ModuleMessageFontSize, FontWeights.SemiBold);
                AddText($"Type '{module.Type}' is not built in yet.", _theme.ModuleSubtitleFontSize, FontWeights.Medium);
                break;
        }
    }

    private StandbyModule CurrentModule()
    {
        if (_settings.Modules.Count == 0)
        {
            _settings.Modules.Add(StandbyModule.TimeText());
        }

        return _settings.Modules[_activeModuleIndex];
    }

    private void AddText(string text, double fontSize, FontWeight weight)
    {
        ModuleBody.Children.Add(new TextBlock
        {
            Text = text,
            FontSize = fontSize,
            FontWeight = weight,
            Foreground = Brush(_theme.Text),
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxWidth = 430,
            Margin = new Thickness(0, 8, 0, 8)
        });
    }

    private void AddMusicModule()
    {
        RefreshVolume();

        var card = new Border
        {
            Background = Brush(_theme.MusicCardBackground),
            CornerRadius = new CornerRadius(18),
            Padding = new Thickness(24, 18, 24, 18),
            MaxWidth = 430,
            MaxHeight = 500,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        var stack = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center
        };
        var coverHost = new Grid
        {
            Width = 250,
            Height = 204,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 14)
        };

        var cover = new Border
        {
            Width = 190,
            Height = 190,
            CornerRadius = new CornerRadius(16),
            Background = Brush(_theme.PanelBorder),
            HorizontalAlignment = HorizontalAlignment.Left,
            ClipToBounds = true,
            VerticalAlignment = VerticalAlignment.Top
        };

        if (_music.AlbumArt is not null)
        {
            try
            {
                cover.Background = new ImageBrush(BitmapFromBytes(_music.AlbumArt))
                {
                    Stretch = Stretch.UniformToFill
                };
            }
            catch
            {
                cover.Child = MusicGlyph();
            }
        }
        else
        {
            cover.Child = MusicGlyph();
        }

        coverHost.Children.Add(cover);
        coverHost.Children.Add(VolumeControl());
        stack.Children.Add(coverHost);
        stack.Children.Add(MusicText(_music.Title, 25, FontWeights.SemiBold, _theme.Text, 3));
        stack.Children.Add(MusicText(_music.Artist, 19, FontWeights.Medium, _theme.MutedText));
        stack.Children.Add(MusicText(CleanMusicDetail(_music.Album), 15, FontWeights.Medium, _theme.MutedText));
        stack.Children.Add(MusicControls());

        card.Child = stack;
        ModuleBody.Children.Add(card);
    }

    private static BitmapImage BitmapFromBytes(byte[] bytes)
    {
        using var source = new MemoryStream(bytes);
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = source;
        image.EndInit();
        image.Freeze();
        return image;
    }

    private TextBlock MusicGlyph() => new()
    {
        Text = "♪",
        FontSize = 88,
        Foreground = Brush(_theme.Accent),
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        TextAlignment = TextAlignment.Center
    };

    private TextBlock MusicText(string text, double fontSize, FontWeight weight, string color, int maxLines = 2) => new()
    {
        Text = text,
        FontSize = fontSize,
        FontWeight = weight,
        Foreground = Brush(color),
        TextAlignment = TextAlignment.Center,
        TextWrapping = TextWrapping.Wrap,
        TextTrimming = TextTrimming.CharacterEllipsis,
        MaxHeight = (fontSize * 1.35) * maxLines,
        Margin = new Thickness(0, 4, 0, 4)
    };

    private StackPanel MusicControls()
    {
        var controls = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 14, 0, 0)
        };

        controls.Children.Add(MusicControlButton("M 9 10 H 13 V 34 H 9 Z M 15 22 L 35 10 V 34 Z", "Previous", 44, async () =>
        {
            await _mediaService.PreviousAsync();
            await DelayedRefreshMediaAsync();
        }));
        controls.Children.Add(MusicControlButton(
            _music.IsPlaying ? "M 13 9 H 21 V 35 H 13 Z M 27 9 H 35 V 35 H 27 Z" : "M 14 8 L 38 22 L 14 36 Z",
            "Play or pause",
            58,
            async () =>
            {
                await _mediaService.TogglePlayPauseAsync();
                _music = _music with { IsPlaying = !_music.IsPlaying };
                RenderModule();
                await DelayedRefreshMediaAsync();
            }));
        controls.Children.Add(MusicControlButton("M 9 10 L 29 22 L 9 34 Z M 31 10 H 35 V 34 H 31 Z", "Next", 44, async () =>
        {
            await _mediaService.NextAsync();
            await DelayedRefreshMediaAsync();
        }));
        return controls;
    }

    private Grid VolumeControl()
    {
        var root = new Grid
        {
            Width = 46,
            Height = 154,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0)
        };

        var popupTransform = new TranslateTransform(0, 14);
        var popup = new Border
        {
            Width = 34,
            Height = 112,
            CornerRadius = new CornerRadius(17),
            Background = Brush(_theme.MusicControlBackground),
            BorderBrush = Brush(_theme.PanelBorder),
            BorderThickness = new Thickness(1),
            Opacity = 0,
            RenderTransform = popupTransform,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Padding = new Thickness(0, 10, 0, 10)
        };

        var slider = new Slider
        {
            Orientation = Orientation.Vertical,
            Minimum = 0,
            Maximum = 100,
            Value = _volumeLevel,
            IsMoveToPointEnabled = true,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Stretch,
            Height = 90,
            ToolTip = "Volume"
        };
        slider.ValueChanged += (_, args) =>
        {
            if (_isChangingVolume)
            {
                return;
            }

            _volumeLevel = args.NewValue;
            TrySetVolume(_volumeLevel);
        };
        popup.Child = slider;

        var button = new Button
        {
            Width = 42,
            Height = 42,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Background = Brushes.Transparent,
            BorderBrush = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Cursor = Cursors.Hand,
            ToolTip = "Volume",
            Content = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 6 18 H 13 L 24 9 V 35 L 13 26 H 6 Z M 29 16 C 33 20 33 24 29 28"),
                Stroke = Brush(_theme.Text),
                Fill = Brush(_theme.Text),
                StrokeThickness = 2,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Stretch = Stretch.Uniform,
                Width = 25,
                Height = 25
            }
        };

        root.Children.Add(popup);
        root.Children.Add(button);
        root.MouseEnter += (_, _) => AnimateVolumePopup(popup, popupTransform, true);
        root.MouseLeave += (_, _) => AnimateVolumePopup(popup, popupTransform, false);
        return root;
    }

    private static void AnimateVolumePopup(UIElement popup, TranslateTransform transform, bool show)
    {
        popup.BeginAnimation(OpacityProperty, new DoubleAnimation
        {
            To = show ? 1 : 0,
            Duration = TimeSpan.FromMilliseconds(show ? 180 : 140),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        });
        transform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation
        {
            To = show ? 0 : 14,
            Duration = TimeSpan.FromMilliseconds(show ? 220 : 140),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        });
    }

    private Button MusicControlButton(string iconData, string tooltip, double size, Func<Task> action)
    {
        var icon = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse(iconData),
            Fill = Brush(_theme.Text),
            Stroke = Brushes.Transparent,
            StrokeThickness = 0,
            Width = size,
            Height = size,
            Stretch = Stretch.Uniform
        };

        var button = new Button
        {
            Content = icon,
            Width = size + 20,
            Height = size + 20,
            Margin = new Thickness(8, 0, 8, 0),
            Padding = new Thickness(0),
            Background = Brushes.Transparent,
            BorderBrush = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Cursor = Cursors.Hand,
            ToolTip = tooltip
        };
        button.Click += async (_, _) =>
        {
            await action();
        };
        return button;
    }

    private string CleanMusicDetail(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || LooksLikeAppId(text))
        {
            return _music.IsConnected ? "YouTube Music" : "Waiting for playback details";
        }

        return text;
    }

    private static bool LooksLikeAppId(string text)
    {
        var lower = text.ToLowerInvariant();
        return lower.Contains("opera") ||
               lower.Contains("chrome") ||
               lower.Contains("edge") ||
               lower.Contains("webbrowser") ||
               lower.Contains("appusermodel") ||
               lower.Count(character => character == '.') >= 2;
    }

    private void AnimateModuleTitle(string moduleType)
    {
        if (moduleType != "youtubemusic")
        {
            ModuleTitleText.Foreground = Brush(_theme.Accent);
            return;
        }

        if (_lastModuleType == moduleType)
        {
            ModuleTitleText.Foreground = Brushes.Red;
            return;
        }

        var brush = new SolidColorBrush(Color(_theme.Accent));
        ModuleTitleText.Foreground = brush;

        var animation = new ColorAnimation
        {
            To = Colors.Red,
            Duration = TimeSpan.FromMilliseconds(700),
            FillBehavior = FillBehavior.HoldEnd,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
        };
        brush.BeginAnimation(SolidColorBrush.ColorProperty, animation);
    }

    private void ApplyTheme()
    {
        _theme = Theme.Load(_settings.ThemeFile);

        Background = Brush(_theme.Background);
        BackgroundBrush.Color = Color(_theme.Background);
        LeftPanel.Background = Brush(_theme.PanelBackground);
        RightPanel.Background = Brush(_theme.PanelBackground);
        LeftPanel.BorderBrush = Brush(_theme.PanelBorder);
        RightPanel.BorderBrush = Brush(_theme.PanelBorder);
        CenterDivider.Background = Brush(_theme.Divider);
        ApplyModuleBackdrop();

        ClockFaceEllipse.Fill = Brush(_theme.ClockFaceBackground);
        ClockFaceEllipse.Stroke = Brush(_theme.ClockFaceBorder);
        HourHand.Stroke = Brush(_theme.ClockHourHandColor);
        MinuteHand.Stroke = Brush(_theme.ClockMinuteHandColor);
        SecondHand.Stroke = Brush(_theme.ClockSecondHandColor);
        CenterPin.Fill = Brush(_theme.ClockCenterPinColor);
        ClockDateText.Foreground = Brush(_theme.MutedText);
        LeftCaptionText.Foreground = Brush(_theme.Accent);
        ModuleTitleText.Foreground = Brush(_theme.Accent);
        HintText.Foreground = Brush(_theme.MutedText);
        FullscreenButtonIcon.Stroke = Brush(_theme.Text);
        CreditsButtonCircle.Stroke = Brush(_theme.Text);
        CreditsButtonText.Foreground = Brush(_theme.Text);
        CreditsPanel.Background = Brush(_theme.MusicCardBackground);
        CreditsPanel.BorderBrush = Brush(_theme.PanelBorder);
        CreditsTitleText.Foreground = Brush(_theme.Text);
        CreditsBodyText.Foreground = Brush(_theme.MutedText);
        CloseButtonIcon.Stroke = Brush(_theme.Text);
        SettingsButtonIcon.Stroke = Brush(_theme.Text);
        SettingsButtonIcon.Fill = Brushes.Transparent;
        StartupHintText.Foreground = Brush(_theme.MutedText);
        SettingsPanel.Background = Brush(_theme.MusicCardBackground);
        SettingsPanel.BorderBrush = Brush(_theme.PanelBorder);
        SettingsTitleText.Foreground = Brush(_theme.Text);
        SettingsHelpText.Foreground = Brush(_theme.MutedText);
        AutoStartCheckBox.Foreground = Brush(_theme.Text);
        StartFullscreenCheckBox.Foreground = Brush(_theme.Text);
        StyleThemeSelector();

        ClockDateText.FontSize = _theme.DateFontSize;
        LeftCaptionText.FontSize = _theme.CaptionFontSize;
        ModuleTitleText.FontSize = _theme.ModuleTitleFontSize;
        HintText.FontSize = _theme.HintFontSize;
        HintText.Visibility = _showHotkeys ? Visibility.Visible : Visibility.Collapsed;

        FontFamily = new FontFamily(_theme.FontFamily);
        RenderClockFace();
        RenderModule();
    }

    private void ApplyModuleBackdrop()
    {
        ModuleBackgroundImage.Source = null;
        ModuleBackgroundImage.Opacity = 0;

        if (!string.IsNullOrWhiteSpace(_theme.ModuleBackgroundImage))
        {
            try
            {
                var imagePath = System.IO.Path.IsPathRooted(_theme.ModuleBackgroundImage)
                    ? _theme.ModuleBackgroundImage
                    : System.IO.Path.GetFullPath(_theme.ModuleBackgroundImage);
                ModuleBackgroundImage.Source = new BitmapImage(new Uri(imagePath, UriKind.Absolute));
                ModuleBackgroundImage.Opacity = Math.Clamp(_theme.ModuleBackgroundImageOpacity, 0, 1);
            }
            catch
            {
                ModuleBackgroundImage.Source = null;
                ModuleBackgroundImage.Opacity = 0;
            }
        }

        ModuleFrostLayer.Background = Brush(_theme.ModuleFrostColor);
        ModuleFrostLayer.Opacity = Math.Clamp(_theme.ModuleFrostOpacity, 0, 1);
    }

    private void PopulateThemeSelector()
    {
        ThemeDropdownItems.Children.Clear();

        var themes = Directory
            .GetFiles("themes", "*.json")
            .Select(path => new ThemeListItem(path, Theme.Load(path)))
            .OrderBy(item => ThemeCategoryRank(item.Category))
            .ThenBy(item => item.Theme.Name)
            .ToList();

        foreach (var group in themes.GroupBy(item => item.Category))
        {
            ThemeDropdownItems.Children.Add(new TextBlock
            {
                Text = group.Key,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(12, 10, 12, 4)
            });

            var index = 0;
            foreach (var themeItem in group)
            {
                var item = new Button
                {
                    Content = themeItem.DisplayName,
                    Tag = themeItem.Path,
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Padding = new Thickness(12, 8, 12, 8),
                    BorderThickness = new Thickness(0),
                    Cursor = Cursors.Hand,
                    MinHeight = 34
                };
                item.Click += ThemeDropdownItem_Click;
                item.Resources["ThemeRowIndex"] = index;
                ThemeDropdownItems.Children.Add(item);

                if (themeItem.Path.Equals(_settings.ThemeFile, StringComparison.OrdinalIgnoreCase))
                {
                    ThemeDropdownText.Text = themeItem.DisplayName;
                }

                index++;
            }
        }

        StyleThemeSelector();
    }

    private void StyleThemeSelector()
    {
        ThemeDropdownButton.Background = Brush(_theme.MusicControlBackground);
        ThemeDropdownButton.BorderBrush = Brush(_theme.PanelBorder);
        ThemeDropdownText.Foreground = Brush(_theme.Text);
        ThemeDropdownList.Background = Brush(_theme.MusicCardBackground);
        ThemeDropdownList.BorderBrush = Brush(_theme.PanelBorder);

        foreach (var header in ThemeDropdownItems.Children.OfType<TextBlock>())
        {
            header.Foreground = Brush(_theme.MutedText);
        }

        var evenBackground = Brush(_theme.MusicCardBackground);
        var oddBackground = SlightlyDarkerBrush(_theme.MusicCardBackground);

        foreach (var item in ThemeDropdownItems.Children.OfType<Button>())
        {
            item.Foreground = Brush(_theme.Text);
            var index = item.Resources["ThemeRowIndex"] is int rowIndex ? rowIndex : 0;
            item.Background = index % 2 == 0 ? evenBackground : oddBackground;
            item.BorderBrush = Brushes.Transparent;
        }
    }

    private sealed record ThemeListItem(string Path, Theme Theme)
    {
        public string Category
        {
            get
            {
                if (!Theme.Name.StartsWith("Core:", StringComparison.OrdinalIgnoreCase))
                {
                    return "Base Themes";
                }

                var name = DisplayName;
                if (name is "Level Zero" or "Afterhours" or "Exit Glow" or "Static Halls")
                {
                    return "Liminal / Backrooms";
                }

                if (name.StartsWith("Frutiger Aero", StringComparison.OrdinalIgnoreCase))
                {
                    return "Frutiger Aero";
                }

                if (name is "Poolrooms" or "Lasting Memory")
                {
                    return "Poolrooms";
                }

                if (name == "Vaporwave")
                {
                    return "Vaporwave";
                }

                if (name is "Dark Academia" or "At-home Library")
                {
                    return "Dark Academia";
                }

                if (name is "Cottagecore" or "Pretty Path" or "Sunrise Tomorrow" or "Quick River" or "In Moss")
                {
                    return "Cottagecore";
                }

                return "Core Themes";
            }
        }

        public string DisplayName => Theme.Name.StartsWith("Core:", StringComparison.OrdinalIgnoreCase)
            ? Theme.Name.Split(':', 2)[1].Trim()
            : Theme.Name;
    }

    private static int ThemeCategoryRank(string category) => category switch
    {
        "Base Themes" => 0,
        "Liminal / Backrooms" => 1,
        "Frutiger Aero" => 2,
        "Poolrooms" => 3,
        "Vaporwave" => 4,
        "Dark Academia" => 5,
        "Cottagecore" => 6,
        _ => 99
    };

    private static SolidColorBrush SlightlyDarkerBrush(string value)
    {
        var color = Color(value);
        return new SolidColorBrush(System.Windows.Media.Color.FromRgb(
            (byte)Math.Max(0, color.R - 12),
            (byte)Math.Max(0, color.G - 12),
            (byte)Math.Max(0, color.B - 12)));
    }

    private async Task FadeStartupHintAsync()
    {
        await Task.Delay(4500);
        StartupHint.BeginAnimation(OpacityProperty, new DoubleAnimation
        {
            To = 0,
            Duration = TimeSpan.FromMilliseconds(900),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        });
    }

    private void RenderClockFace()
    {
        for (var i = ClockFaceCanvas.Children.Count - 1; i >= 0; i--)
        {
            if (ClockFaceCanvas.Children[i] is FrameworkElement { Tag: "ClockMarker" })
            {
                ClockFaceCanvas.Children.RemoveAt(i);
            }
        }

        const double center = 170;

        for (var minute = 0; minute < 60; minute++)
        {
            var isHour = minute % 5 == 0;
            var angle = minute * 6 * Math.PI / 180;
            var outerRadius = 150;
            var innerRadius = isHour ? 136 : 144;
            var tick = new Line
            {
                X1 = center + Math.Sin(angle) * innerRadius,
                Y1 = center - Math.Cos(angle) * innerRadius,
                X2 = center + Math.Sin(angle) * outerRadius,
                Y2 = center - Math.Cos(angle) * outerRadius,
                Stroke = Brush(isHour ? _theme.ClockNumberColor : _theme.ClockTickColor),
                StrokeThickness = isHour ? 3.2 : 1.3,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Tag = "ClockMarker"
            };
            ClockFaceCanvas.Children.Insert(1, tick);
        }

        for (var hour = 1; hour <= 12; hour++)
        {
            var angle = hour * 30 * Math.PI / 180;
            var number = new TextBlock
            {
                Text = hour.ToString(),
                Foreground = Brush(_theme.ClockNumberColor),
                FontFamily = new FontFamily(_theme.ClockNumberFontFamily),
                FontSize = 24,
                FontWeight = FontWeights.SemiBold,
                Width = 38,
                Height = 32,
                TextAlignment = TextAlignment.Center,
                Tag = "ClockMarker"
            };
            Canvas.SetLeft(number, center + Math.Sin(angle) * 112 - 19);
            Canvas.SetTop(number, center - Math.Cos(angle) * 112 - 16);
            ClockFaceCanvas.Children.Insert(1, number);
        }
    }

    private void UpdateClockHands(DateTime now)
    {
        var secondAngle = now.Second * 6;
        var minuteAngle = (now.Minute + now.Second / 60.0) * 6;
        var hourAngle = (now.Hour % 12 + now.Minute / 60.0 + now.Second / 3600.0) * 30;

        SetHand(HourHand, hourAngle, 84);
        SetHand(MinuteHand, minuteAngle, 116);
        SetHand(SecondHand, secondAngle, 128, 8);
    }

    private static void SetHand(Line hand, double angleDegrees, double forwardLength, double backLength = 0)
    {
        const double center = 170;
        var angle = angleDegrees * Math.PI / 180;
        var sin = Math.Sin(angle);
        var cos = Math.Cos(angle);

        hand.X1 = center - sin * backLength;
        hand.Y1 = center + cos * backLength;
        hand.X2 = center + sin * forwardLength;
        hand.Y2 = center - cos * forwardLength;
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.M)
        {
            _activeModuleIndex = (_activeModuleIndex + 1) % _settings.Modules.Count;
            RenderModule();
        }
        else if (e.Key == Key.R)
        {
            ApplyTheme();
        }
        else if (e.Key == Key.H)
        {
            ToggleHotkeys();
        }
        else if (e.Key == Key.F11)
        {
            ToggleFullscreen();
        }
        else if (e.Key == Key.Escape && _isFullscreen)
        {
            ToggleFullscreen();
        }
    }

    private async Task RefreshWeatherAsync()
    {
        try
        {
            var weather = await new WeatherService().GetLocalWeatherAsync(_settings.TemperatureUnit);
            _outsideTemperature = weather.Temperature;
            _outsideLocation = weather.Location;
            _outsideSource = weather.Source;
        }
        catch
        {
            _outsideTemperature = _settings.DefaultTemperature;
            _outsideLocation = "Weather unavailable";
            _outsideSource = "Check your internet connection";
        }

        if (CurrentModule().Type.Equals("temperature", StringComparison.OrdinalIgnoreCase))
        {
            RenderModule();
        }
    }

    private async Task RefreshMediaAsync()
    {
        var previousMusic = _music;

        try
        {
            var latestMusic = await _mediaService.GetCurrentAsync();
            _music = !latestMusic.IsConnected && previousMusic.IsConnected ? previousMusic : latestMusic;
        }
        catch
        {
            _music = previousMusic.IsConnected ? previousMusic : new MusicSnapshot(
                false,
                false,
                "Not connected",
                "Windows media session is unavailable",
                "Try playing YouTube Music in Chrome, Edge, or the YouTube Music PWA",
                null,
                "No active media session");
        }

        if (CurrentModule().Type.Equals("youtubeMusic", StringComparison.OrdinalIgnoreCase))
        {
            RenderModule();
        }
    }

    private async Task DelayedRefreshMediaAsync()
    {
        await Task.Delay(650);
        await RefreshMediaAsync();
    }

    private void RefreshVolume()
    {
        try
        {
            _isChangingVolume = true;
            _volumeLevel = _volumeService.GetVolume() * 100;
        }
        catch
        {
            _volumeLevel = 50;
        }
        finally
        {
            _isChangingVolume = false;
        }
    }

    private void TrySetVolume(double volume)
    {
        try
        {
            _volumeService.SetVolume((float)(volume / 100));
        }
        catch
        {
            // Keep the UI responsive even if Windows denies volume control.
        }
    }

    private void ToggleHotkeys()
    {
        _showHotkeys = !_showHotkeys;
        HintText.Visibility = _showHotkeys ? Visibility.Visible : Visibility.Collapsed;
    }

    private void FullscreenButton_Click(object sender, RoutedEventArgs e)
    {
        ToggleFullscreen();
    }

    private void FullscreenButton_MouseEnter(object sender, MouseEventArgs e)
    {
        FullscreenButton.Opacity = 1;
    }

    private void FullscreenButton_MouseLeave(object sender, MouseEventArgs e)
    {
        FullscreenButton.Opacity = 0;
    }

    private void CreditsButton_Click(object sender, RoutedEventArgs e)
    {
        CreditsPanel.Visibility = CreditsPanel.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        CreditsButton.Opacity = CreditsPanel.Visibility == Visibility.Visible ? 1 : 0;
    }

    private void CreditsButton_MouseEnter(object sender, MouseEventArgs e)
    {
        CreditsButton.Opacity = 1;
    }

    private void CreditsButton_MouseLeave(object sender, MouseEventArgs e)
    {
        if (CreditsPanel.Visibility != Visibility.Visible)
        {
            CreditsButton.Opacity = 0;
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void CloseButton_MouseEnter(object sender, MouseEventArgs e)
    {
        CloseButton.Opacity = 1;
    }

    private void CloseButton_MouseLeave(object sender, MouseEventArgs e)
    {
        CloseButton.Opacity = 0;
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        SettingsPanel.Visibility = SettingsPanel.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        SettingsButton.Opacity = SettingsPanel.Visibility == Visibility.Visible ? 1 : 0;
    }

    private void SettingsButton_MouseEnter(object sender, MouseEventArgs e)
    {
        SettingsButton.Opacity = 1;
    }

    private void SettingsButton_MouseLeave(object sender, MouseEventArgs e)
    {
        if (SettingsPanel.Visibility != Visibility.Visible)
        {
            SettingsButton.Opacity = 0;
        }
    }

    private void ThemeDropdownButton_Click(object sender, RoutedEventArgs e)
    {
        ThemeDropdownList.Visibility = ThemeDropdownList.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
    }

    private void ThemeDropdownItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button item || item.Tag is not string themePath)
        {
            return;
        }

        _settings.ThemeFile = themePath;
        _settings.Save();
        ApplyTheme();
        ThemeDropdownText.Text = Theme.Load(themePath).Name;
        ThemeDropdownList.Visibility = Visibility.Collapsed;
    }

    private void AutoStartCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (_isApplyingSettingsControls)
        {
            return;
        }

        var enabled = AutoStartCheckBox.IsChecked == true;

        try
        {
            StartupService.SetEnabled(enabled);
            _settings.AutoStartOnSystemStart = enabled;
            _settings.Save();
            SettingsHelpText.Text = enabled
                ? "STNDBY will open when Windows starts."
                : "STNDBY will stay out of Windows startup.";
        }
        catch
        {
            _isApplyingSettingsControls = true;
            AutoStartCheckBox.IsChecked = _settings.AutoStartOnSystemStart;
            _isApplyingSettingsControls = false;
            SettingsHelpText.Text = "Windows startup could not be changed.";
        }
    }

    private void StartFullscreenCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (_isApplyingSettingsControls)
        {
            return;
        }

        _settings.StartFullscreen = StartFullscreenCheckBox.IsChecked == true;
        _settings.Save();
        SettingsHelpText.Text = _settings.StartFullscreen
            ? "STNDBY will start fullscreen next time."
            : "STNDBY will start windowed next time.";
    }

    private void ApplySettingsControls()
    {
        _isApplyingSettingsControls = true;
        AutoStartCheckBox.IsChecked = _settings.AutoStartOnSystemStart;
        StartFullscreenCheckBox.IsChecked = _settings.StartFullscreen;
        _isApplyingSettingsControls = false;
    }

    private void ApplyStartupPreference()
    {
        try
        {
            StartupService.SetEnabled(_settings.AutoStartOnSystemStart);
        }
        catch
        {
            _settings.AutoStartOnSystemStart = false;
        }
    }

    private void ToggleFullscreen()
    {
        if (!_isFullscreen)
        {
            _previousState = WindowState;
            _previousStyle = WindowStyle;
            _previousResizeMode = ResizeMode;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowState = WindowState.Maximized;
            _isFullscreen = true;
            return;
        }

        WindowStyle = _previousStyle;
        ResizeMode = _previousResizeMode;
        WindowState = _previousState;
        _isFullscreen = false;
    }

    private static SolidColorBrush Brush(string value) => new(Color(value));

    private static Color Color(string value)
    {
        try
        {
            return (Color)ColorConverter.ConvertFromString(value);
        }
        catch
        {
            return Colors.White;
        }
    }
}
