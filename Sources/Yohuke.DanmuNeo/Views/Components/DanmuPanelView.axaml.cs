using System.Collections;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Yohuke.DanmuNeo.Models.Workspace;
using Yohuke.DanmuNeo.ViewModels.Items;
using Yohuke.DanmuNeo.Windowing;

namespace Yohuke.DanmuNeo.Views.Components;

/// <summary>
/// 独立弹幕列表，保留翻阅锚点和上下文操作。
/// </summary>
public partial class DanmuPanelView : WorkbenchFeedListPanel
{
    /// <summary>
    /// 创建并连接弹幕面板。
    /// </summary>
    public DanmuPanelView(WorkbenchContext context, WorkbenchInteractionCoordinator coordinator) : this()
    {
        InitializeFeedContext(context, coordinator);
    }

    /// <summary>创建供 XAML 加载器使用的弹幕面板。</summary>
    public DanmuPanelView()
    {
        InitializeComponent();
        DanmuItemsControl.AddHandler(Button.ClickEvent, Danmu_OnClick);
        DanmuItemsControl.AddHandler(ContextRequestedEvent, Danmu_OnContextRequested);
        DanmuItemsControl.ContainerClearing += Danmu_OnContainerClearing;
        InitializeFeedList(DanmuScrollViewer, DanmuItemsControl);
    }

    /// <inheritdoc/>
    protected override IList? GetFeedItems(LiveRoomTabViewModel? room)
    {
        return room?.DanmuItems;
    }

    /// <inheritdoc/>
    protected override void DisposePanel()
    {
        DanmuItemsControl.ContainerClearing -= Danmu_OnContainerClearing;
        base.DisposePanel();
    }

    internal ContextMenu CreateDanmuContextMenu(DanmuFeedItem item, LiveRoomTabViewModel room)
    {
        return FeedInteractions.CreateDanmuContextMenu(item, room);
    }

    private void Danmu_OnContainerClearing(object? sender, ContainerClearingEventArgs e)
    {
        if (e.Container is DanmuFeedRow row)
        {
            FeedInteractions?.ForgetActivation(row);
        }
    }

    private async void Danmu_OnClick(object? sender, RoutedEventArgs e)
    {
        if (e.Source is Button { DataContext: DanmuFeedItem item } button)
        {
            if (button is DanmuFeedRow)
            {
                FeedInteractions.Insert(button, item);
            }
            else if (button.Classes.Contains("feedUserNameButton"))
            {
                e.Handled = true;
                await FeedInteractions.CopyAsync(item.UserName);
            }
        }
    }

    private void Danmu_OnContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        if (e.Source is Control source && source.FindAncestorOfType<DanmuFeedRow>(includeSelf: true) is
            { DataContext: DanmuFeedItem item } row && Context.CurrentRoom is { } room && room.DanmuItems.Contains(item))
        {
            e.Handled = true;
            row.OpenMessageMenu(FeedInteractions.CreateDanmuContextMenu(item, room));
        }
    }
}
