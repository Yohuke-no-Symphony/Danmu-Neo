using System.Collections;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Yohuke.DanmuNeo.Models.Workspace;
using Yohuke.DanmuNeo.ViewModels.Items;
using Yohuke.DanmuNeo.Windowing;

namespace Yohuke.DanmuNeo.Views.Components;

/// <summary>
/// 独立的 SC 消息面板。
/// </summary>
public partial class SuperChatPanelView : WorkbenchFeedListPanel
{
    /// <summary>
    /// 创建并连接 SC 面板。
    /// </summary>
    public SuperChatPanelView(WorkbenchContext context, WorkbenchInteractionCoordinator coordinator) : this()
    {
        InitializeFeedContext(context, coordinator);
    }

    /// <summary>创建供 XAML 加载器使用的 SC 面板。</summary>
    public SuperChatPanelView()
    {
        InitializeComponent();
        InitializeFeedList(SuperChatListBox);
    }

    /// <inheritdoc/>
    protected override IList? GetFeedItems(LiveRoomTabViewModel? room)
    {
        return room?.SuperChats;
    }

    private void SuperChat_OnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: SuperChatItem item } button)
        {
            FeedInteractions.Insert(button, item);
        }
    }
}
