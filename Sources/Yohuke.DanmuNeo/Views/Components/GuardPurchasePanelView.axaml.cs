using System.Collections;
using Yohuke.DanmuNeo.ViewModels.Items;
using Yohuke.DanmuNeo.Windowing;

namespace Yohuke.DanmuNeo.Views.Components;

/// <summary>显示当前房间上舰和续费记录的独立面板。</summary>
public sealed partial class GuardPurchasePanelView : WorkbenchFeedListPanel
{
    /// <summary>创建并连接工作台大航海面板。</summary>
    public GuardPurchasePanelView(WorkbenchContext context) : this()
    {
        InitializeContext(context);
    }

    /// <summary>创建供 XAML 加载器使用的大航海面板。</summary>
    public GuardPurchasePanelView()
    {
        InitializeComponent();
        InitializeFeedList(GuardPurchaseListBox);
    }

    /// <inheritdoc />
    protected override IList? GetFeedItems(LiveRoomTabViewModel? room)
    {
        return room?.GuardPurchaseItems;
    }
}
