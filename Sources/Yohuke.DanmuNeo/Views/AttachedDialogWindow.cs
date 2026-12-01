using Avalonia.Controls;
using Avalonia.Media;

namespace Yohuke.DanmuNeo.Views;

internal class AttachedDialogWindow : Window
{
    public AttachedDialogWindow()
    {
        WindowDecorations = WindowDecorations.None;
        ShowInTaskbar = false;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Background = Brushes.Transparent;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
    }
}
