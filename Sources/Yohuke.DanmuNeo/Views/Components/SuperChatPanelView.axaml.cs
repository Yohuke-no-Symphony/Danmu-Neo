using System.Collections;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Yohuke.DanmuNeo.Models.Workspace;
using Yohuke.DanmuNeo.ViewModels.Items;
using Yohuke.DanmuNeo.Windowing;

namespace Yohuke.DanmuNeo.Views.Components;

/// <summary>
/// 独立 SC 与上舰消息面板。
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

    private async void SuperChat_OnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: SuperChatItem item } button)
        {
            return;
        }

        if (item.IsGuardPurchase)
        {
            await FeedInteractions.CopyAsync(item.UserName);
        }
        else if (item.CanInsertContent)
        {
            FeedInteractions.Insert(button, item);
        }
    }
}
