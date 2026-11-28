using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;

namespace Yohuke.DanmuNeo.Tests;

internal static class FeedScrollTestInput
{
    internal static void ScrollByWheel(ScrollViewer scroll, double delta)
    {
        var window = Assert.IsAssignableFrom<Window>(TopLevel.GetTopLevel(scroll));
        var point = scroll.TranslatePoint(new Point(scroll.Bounds.Width / 2, scroll.Bounds.Height / 2), window)!.Value;
        window.MouseMove(point);
        window.MouseWheel(point, new Vector(0, delta));
    }
}
