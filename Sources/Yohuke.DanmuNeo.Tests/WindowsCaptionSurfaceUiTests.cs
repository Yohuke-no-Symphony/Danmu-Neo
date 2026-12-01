using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using SkiaSharp;
using Yohuke.DanmuNeo.Windowing;

namespace Yohuke.DanmuNeo.Tests;

/// <summary>
/// 验证 Windows 装饰与应用标题栏共用连续背景和独立的命中区域。
/// </summary>
public sealed class WindowsCaptionSurfaceUiTests
{
    /// <summary>
    /// 各主题的系统按钮预留区和普通标题区域绘制相同的实色背景。
    /// </summary>
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void CaptionAndTitleShareOneOpaqueSurface(bool dark)
    {
        var window = new Window
        {
            Width = 450,
            Height = 240,
            RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light,
            Content = new Border { Background = Brushes.DarkSlateGray }
        };
        var action = new Button { Content = "置顶" };
        var bar = WindowChrome.AttachFrame(window, action);
        WindowChrome.ConfigureWindowsTitleBar(window, bar);
        var transparency = window.TransparencyLevelHint;
        try
        {
            window.Show();
            bar.CaptionInsets = WindowsCaptionGeometry.GetInsets(WindowState.Normal, true, true, 1, default);
            FlushLayout(window);

            Assert.Null(window.Clip);
            Assert.Same(transparency, window.TransparencyLevelHint);
            Assert.NotNull(window.WindowDecorationsTheme);
            Assert.Equal(WindowDecorations.Full, window.WindowDecorations);
            Assert.True(window.ExtendClientAreaToDecorationsHint);
            Assert.Equal(WindowDecorationsElementRole.TitleBar, WindowDecorationProperties.GetElementRole(bar));
            Assert.Equal(WindowDecorationsElementRole.User, WindowDecorationProperties.GetElementRole(action));
            Assert.True(action.TranslatePoint(new(action.Bounds.Width, 0), bar)!.Value.X <= bar.Bounds.Width - bar.CaptionInsets.Right);
            using var pixels = Render(window);
            var title = pixels.GetPixel(40, 15);
            Assert.Equal(255, title.Alpha);
            Assert.Equal(title, pixels.GetPixel(pixels.Width - 5, 15));
            Assert.NotEqual(title, pixels.GetPixel(40, 100));
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// DWM 实际按钮宽度随缩放换算；窗口能力与全屏状态决定测量失败时的预留。
    /// </summary>
    [Theory]
    [InlineData(WindowState.Normal, true, true, 1.5, 207, 138)]
    [InlineData(WindowState.Maximized, true, true, 1.25, 200, 160)]
    [InlineData(WindowState.Normal, true, true, 1, 0, 138)]
    [InlineData(WindowState.Normal, false, true, 1.5, 0, 92)]
    [InlineData(WindowState.Normal, false, false, 2, 0, 46)]
    [InlineData(WindowState.FullScreen, true, true, 1, 138, 0)]
    public void CaptionReservationFollowsDpiAndVisibleButtons(WindowState state, bool minimize, bool maximize,
        double scaling, int pixels, double expected)
    {
        var bounds = new WindowsRect { Left = 1200, Top = 0, Right = 1200 + pixels, Bottom = 30 };
        Assert.Equal(new Thickness(0, 0, expected, 0),
            WindowsCaptionGeometry.GetInsets(state, minimize, maximize, scaling, bounds));
    }

    private static void FlushLayout(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private static SKBitmap Render(Window window)
    {
        using var target = new RenderTargetBitmap(new((int)Math.Ceiling(window.ClientSize.Width),
            (int)Math.Ceiling(window.ClientSize.Height)), new(96, 96));
        target.Render(window);
        using var stream = new MemoryStream();
        target.Save(stream, PngBitmapEncoderOptions.Default);
        stream.Position = 0;
        return SKBitmap.Decode(stream);
    }
}
