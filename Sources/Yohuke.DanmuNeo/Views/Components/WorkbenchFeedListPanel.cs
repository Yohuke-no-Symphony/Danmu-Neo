using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using CommunityToolkit.Mvvm.Input;
using Lucide.Avalonia;
using Yohuke.DanmuNeo.Models.Workspace;
using Yohuke.DanmuNeo.ViewModels;
using Yohuke.DanmuNeo.ViewModels.Items;
using Yohuke.DanmuNeo.Windowing;

namespace Yohuke.DanmuNeo.Views.Components;

/// <summary>为实时消息列表共享显示方向、滚动与消息交互。</summary>
public abstract class WorkbenchFeedListPanel : WorkbenchRoomPanel
{
    /// <summary>当前最新消息所在边缘对应的标题栏图标属性。</summary>
    public static readonly DirectProperty<WorkbenchFeedListPanel, LucideIconKind> ScrollToLatestIconKindProperty =
        AvaloniaProperty.RegisterDirect<WorkbenchFeedListPanel, LucideIconKind>(nameof(ScrollToLatestIconKind),
            panel => panel.ScrollToLatestIconKind);

    private ItemsControl feedList = null!;
    private FeedScrollController scrollController = null!;
    private ReversedFeedItems? reversedItems;
    private LucideIconKind scrollToLatestIconKind = LucideIconKind.ArrowDownToLine;

    private protected WorkbenchFeedInteraction FeedInteractions { get; private set; } = null!;

    /// <summary>创建面板标题栏使用的滚动命令。</summary>
    protected WorkbenchFeedListPanel()
    {
        ScrollToLatestCommand = new RelayCommand(ScrollToLatest, () => DataContext is LiveRoomTabViewModel);
    }

    /// <summary>回到最新记录并恢复自动跟随。</summary>
    public IRelayCommand ScrollToLatestCommand { get; }

    /// <summary>指向当前最新记录所在边缘的图标。</summary>
    public LucideIconKind ScrollToLatestIconKind => scrollToLatestIconKind;

    /// <summary>结束历史翻阅并定位到最新记录。</summary>
    public void ScrollToLatest()
    {
        scrollController.ScrollToLatest();
    }

    /// <summary>将面板的列表连接到滚动控制器。</summary>
    protected void InitializeFeedList(ListBox list)
    {
        feedList = list;
        scrollController = new(list);
    }

    /// <summary>将使用外部滚动容器的列表连接到滚动控制器。</summary>
    protected void InitializeFeedList(ScrollViewer scrollViewer, ItemsControl list)
    {
        feedList = list;
        scrollController = new(scrollViewer, list);
    }

    /// <summary>连接工作台上下文与共用的消息交互。</summary>
    protected void InitializeFeedContext(WorkbenchContext context, WorkbenchInteractionCoordinator coordinator)
    {
        FeedInteractions = new(this, context, coordinator);
        InitializeContext(context);
    }

    /// <summary>取得当前房间按原顺序排列、支持变更通知的消息集合。</summary>
    protected abstract IList? GetFeedItems(LiveRoomTabViewModel? room);

    /// <inheritdoc/>
    protected override void OnContextInitialized()
    {
        Context.Application.PropertyChanged += Application_OnPropertyChanged;
        base.OnContextInitialized();
    }

    /// <inheritdoc/>
    protected override void OnContextReleased()
    {
        if (Context is not null)
        {
            Context.Application.PropertyChanged -= Application_OnPropertyChanged;
        }

        base.OnContextReleased();
    }

    /// <inheritdoc/>
    protected sealed override void OnCurrentRoomChanged(LiveRoomTabViewModel? oldRoom, LiveRoomTabViewModel? newRoom)
    {
        UpdateFeed(newRoom);
        ScrollToLatestCommand.NotifyCanExecuteChanged();
    }

    /// <inheritdoc/>
    protected override void DisposePanel()
    {
        scrollController.Dispose();
        FeedInteractions?.Dispose();
    }

    /// <summary>复制所点击消息的完整用户名。</summary>
    protected async void FeedUserName_OnClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;

        if (sender is Button { Content: TextBlock { Text: { } name } })
        {
            await FeedInteractions.CopyAsync(name);
        }
    }

    /// <summary>将消息摘要插入来源房间的输入框。</summary>
    protected void Message_OnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: DanmuFeedItem item } button)
        {
            FeedInteractions.Insert(button, item);
        }
    }

    /// <summary>打开消息的复制、转发和用户管理菜单。</summary>
    protected void Message_OnContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        if (sender is Button { DataContext: DanmuFeedItem item } button && Context.CurrentRoom is { } room)
        {
            e.Handled = true;
            FeedInteractions.CreateDanmuContextMenu(item, room).Open(button);
        }
    }

    private void Application_OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainWindowViewModel.IsNewestFeedFirst))
        {
            UpdateFeed(Context.CurrentRoom);
        }
    }

    private void UpdateFeed(LiveRoomTabViewModel? room)
    {
        scrollController.Attach(null);
        reversedItems?.Dispose();

        var source = GetFeedItems(room);
        var newestFirst = Context?.Application.IsNewestFeedFirst == true;
        reversedItems = newestFirst && source is not null ? new(source) : null;
        var displayedItems = reversedItems ?? source;
        feedList.ItemsSource = displayedItems;

        if (displayedItems is not null)
        {
            scrollController.Attach((INotifyCollectionChanged)displayedItems, newestFirst);
        }

        SetAndRaise(ScrollToLatestIconKindProperty, ref scrollToLatestIconKind,
            newestFirst ? LucideIconKind.ArrowUpToLine : LucideIconKind.ArrowDownToLine);
    }
}
