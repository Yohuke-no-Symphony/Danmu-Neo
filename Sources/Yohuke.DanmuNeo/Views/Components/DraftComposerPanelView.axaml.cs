using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Input;
using System.ComponentModel;
using Lucide.Avalonia;
using Yohuke.DanmuNeo.Models.Workspace;
using Yohuke.DanmuNeo.ViewModels;
using Yohuke.DanmuNeo.Windowing;

namespace Yohuke.DanmuNeo.Views.Components;

/// <summary>
/// 独立同传输入面板，草稿与发送队列由房间视图模型持有。
/// </summary>
public partial class DraftComposerPanelView : WorkbenchRoomPanel
{
    private Flyout MarkGroupFilterFlyout => (Flyout)MarkGroupFilterButton.Flyout!;

    /// <summary>将所选弹幕位置转换为紧凑选择器的方向角标。</summary>
    public static FuncValueConverter<DanmuModeOption?, LucideIconKind> ModeBadgeIconConverter { get; } = new(option => option?.Value switch
    {
        1 => LucideIconKind.MoveLeft,
        4 => LucideIconKind.ArrowDownToLine,
        5 => LucideIconKind.ArrowUpToLine,
        _ => LucideIconKind.BadgeQuestionMark
    });

    /// <summary>
    /// 创建并连接输入面板。
    /// </summary>
    public DraftComposerPanelView(WorkbenchContext context) : this()
    {
        InitializeContext(context);
    }

    /// <summary>
    /// 创建供 XAML 加载器使用的面板实例，运行时通过带上下文的构造入口连接。
    /// </summary>
    public DraftComposerPanelView()
    {
        InitializeComponent();
        ComposerFooter.SizeChanged += ComposerFooter_OnSizeChanged;
    }

    /// <inheritdoc/>
    protected override void OnContextInitialized()
    {
        base.OnContextInitialized();
        MarkGroupFilterSurface.DataContext = Context.Application;
        Context.Application.PropertyChanged += Application_OnPropertyChanged;
    }

    /// <inheritdoc/>
    protected override void OnContextReleased()
    {
        if (Context is not null)
        {
            Context.Application.PropertyChanged -= Application_OnPropertyChanged;
        }

        MarkGroupFilterFlyout.Hide();
        base.OnContextReleased();
    }

    /// <summary>
    /// 提供给工作台焦点和光标协调器的输入控件。
    /// </summary>
    public TextBox Input => InputDraftTextBox;

    private void ComposerFooter_OnSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (ComposerFooter.Bounds.Height <= 0)
        {
            return;
        }

        var minimumHeight = InputDraftTextBox.MinHeight + ComposerFooter.Bounds.Height + ComposerLayout.RowSpacing +
                            ComposerFrame.Padding.Top + ComposerFrame.Padding.Bottom +
                            ComposerFrame.BorderThickness.Top + ComposerFrame.BorderThickness.Bottom;

        if (Math.Abs(MinHeight - minimumHeight) > 0.5)
        {
            MinHeight = minimumHeight;
        }
    }

    private void InputDraft_OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || e.Key != Key.Enter || WorkbenchTextInput.IsComposing(sender) || Context.CurrentRoom is not { } room ||
            !room.SendDraftCommand.CanExecute(null))
        {
            return;
        }

        e.Handled = true;
        room.SendDraftCommand.Execute(null);
    }

    private async void DanmuConfigSelector_OnDropDownOpened(object? sender, EventArgs e)
    {
        if (Context.CurrentRoom is { } room)
        {
            await room.RetryDanmuConfigurationAsync();
        }
    }

    private void MarkGroupFilterButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        Context.Application.BeginMarkGroupFilterEdit();
    }

    private void MarkGroupFilterFlyout_OnOpened(object? sender, EventArgs e)
    {
        Context.Application.IsMarkGroupFilterOpen = true;
    }

    private void MarkGroupFilterFlyout_OnClosed(object? sender, EventArgs e)
    {
        Context.Application.CancelMarkGroupFilterEdit();
    }

    private void Application_OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainWindowViewModel.IsMarkGroupFilterOpen) &&
            !Context.Application.IsMarkGroupFilterOpen && MarkGroupFilterFlyout.IsOpen)
        {
            MarkGroupFilterFlyout.Hide();
        }
    }
}
