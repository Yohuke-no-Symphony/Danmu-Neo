using Avalonia;
using Avalonia.Controls;

namespace Yohuke.DanmuNeo.Windowing;

internal static class WindowsCaptionGeometry
{
    private const double BUTTON_WIDTH = 46;

    internal static Thickness GetInsets(WindowState state, bool canMinimize, bool canMaximize, double scaling,
        WindowsRect bounds)
    {
        if (state == WindowState.FullScreen)
        {
            return default;
        }

        var width = (long)bounds.Right - bounds.Left;
        var right = width > 0 && bounds.Bottom > bounds.Top
            ? width / scaling
            : BUTTON_WIDTH * (1 + (canMinimize ? 1 : 0) + (canMaximize ? 1 : 0));
        return new(0, 0, right, 0);
    }
}
