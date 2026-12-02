using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Lucide.Avalonia;
using Yohuke.DanmuNeo.Layouts;
using Yohuke.DanmuNeo.Models.Workspace;
using Yohuke.DanmuNeo.ViewModels.Items;
using Yohuke.DanmuNeo.Views.Components;
using Yohuke.DanmuNeo.Windowing;

namespace Yohuke.DanmuNeo.Tests;

/// <summary>
/// 独立面板复用和跨房间交互归属的回归测试。
/// </summary>
public class WorkbenchPanelTests
{
    /// <summary>
    /// 消息列表及业务面板在窄、宽尺寸下只保留一层统一内容边距。
    /// </summary>
    [AvaloniaTheory]
    [InlineData(WorkbenchPanelIds.DANMU)]
    [InlineData(WorkbenchPanelIds.GIFT)]
    [InlineData(WorkbenchPanelIds.RED_POCKET)]
    [InlineData(WorkbenchPanelIds.SUPER_CHAT)]
    [InlineData(WorkbenchPanelIds.GUARD_PURCHASE)]
    [InlineData(WorkbenchPanelIds.HISTORY)]
    [InlineData(WorkbenchPanelIds.LYRICS)]
    [InlineData(WorkbenchPanelIds.FORWARDING)]
    public void BusinessPanelsKeepOneSharedContentInset(string panelId)
    {
        using var fixture = new LiveRoomFeedViewTestContext();
        using var context = new WorkbenchContext(fixture.ViewModel);
        using var panels = new WorkbenchPanelSet(context);
        var panel = Assert.IsAssignableFrom<WorkbenchRoomPanel>(panels.Panels[panelId]);
        var window = new Window { Width = 320, Height = 620, Content = panel };

        try
        {
            window.Show();

            foreach (var width in new[] { 320d, 640d })
            {
                window.Width = width;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                var surface = Assert.IsType<Border>(panel.Content);
                var content = Assert.IsType<Grid>(surface.Child);
                var bounds = new Rect(content.TranslatePoint(default, panel)!.Value, content.Bounds.Size);
                Assert.InRange(bounds.Left, 11.5, 12.5);
                Assert.InRange(bounds.Top, 11.5, 12.5);
                Assert.InRange(panel.Bounds.Width - bounds.Right, 11.5, 12.5);
                Assert.InRange(panel.Bounds.Height - bounds.Bottom, 11.5, 12.5);
                Assert.True(content.IsEffectivelyVisible && content.IsEnabled);
            }
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// 直接更改房间选择时，所有面板复用实例并同步数据上下文。
    /// </summary>
    [AvaloniaFact]
    public void AllPanelsReuseInstancesWhenSelectionChanges()
    {
        using var fixture = new LiveRoomFeedViewTestContext();
        using var context = new WorkbenchContext(fixture.ViewModel);
        using var panels = new WorkbenchPanelSet(context);
        var original = panels.Panels.ToDictionary();
        var firstSelection = context.CaptureSelection();
        var workspace = fixture.ViewModel.SelectedWorkspace!;
        var second = workspace.AddRoom("200", "第二直播间");

        Assert.False(context.IsCurrent(firstSelection));
        Assert.Same(second, context.CurrentRoom);
        Assert.Equal(WorkbenchPanelIds.All.Count - 2, panels.Panels.Count);

        foreach (var pair in panels.Panels)
        {
            Assert.Same(original[pair.Key], pair.Value);
            if (pair.Value is WorkbenchRoomPanel)
            {
                Assert.Same(second, pair.Value.DataContext);
            }
        }

        workspace.SelectedRoom = fixture.Room;
        Assert.Same(fixture.Room, context.CurrentRoom);
        Assert.All(panels.Panels.Values.OfType<WorkbenchRoomPanel>(), panel => Assert.Same(fixture.Room, panel.DataContext));
    }

    /// <summary>礼物列表按房间显示四列，连击更新原行的金额与边框。</summary>
    [AvaloniaFact]
    public void GiftPanelShowsOnlyTheSelectedRoomsGifts()
    {
        using var fixture = new LiveRoomFeedViewTestContext();
        using var context = new WorkbenchContext(fixture.ViewModel);
        using var panels = new WorkbenchPanelSet(context);
        fixture.Room.AddGift(new()
        {
            RoomId = "100", Uid = 42, UserName = "赠送者", GiftName = "小电视", Quantity = 2, UnitPrice = 3000,
            BatchComboId = "combo"
        });
        var panel = panels.Gift;
        var list = panel.FindControl<ListBox>("GiftListBox")!;
        var window = new Window { Width = 320, Height = 500, Content = panel };

        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            var item = Assert.Single(fixture.Room.GiftItems);
            Assert.Same(item, Assert.Single(list.Items));
            var button = FindMessageButton(panel);
            var frame = Assert.IsType<Border>(button.Content);
            var avatar = Assert.Single(frame.GetVisualDescendants().OfType<UserAvatarView>());
            var textBlocks = button.GetVisualDescendants().OfType<TextBlock>().ToArray();
            var name = Assert.Single(textBlocks, text => text.Text == "赠送者");
            var gift = Assert.Single(textBlocks, text => text.Text == item.GiftText);
            var value = Assert.Single(textBlocks, text => text.Text == "￥6");
            Assert.Equal(new Thickness(2), frame.BorderThickness);
            Assert.Equal(Color.Parse("#65B87A"), Assert.IsAssignableFrom<ISolidColorBrush>(frame.BorderBrush).Color);
            var columns = new Control[] { avatar, name, gift, value };
            Assert.All(columns, column => Assert.True(column.IsEffectivelyVisible && column.Bounds.Width > 0));
            var positions = columns.Select(column =>
                column.TranslatePoint(new Point(0, column.Bounds.Height / 2), frame)!.Value).ToArray();
            Assert.All(positions, position => Assert.InRange(position.Y, positions[0].Y - 2, positions[0].Y + 2));
            Assert.True(positions[0].X < positions[1].X && positions[1].X < positions[2].X && positions[2].X < positions[3].X);

            fixture.Room.AddGift(new()
            {
                RoomId = "100", Uid = 42, UserName = "赠送者", GiftName = "小电视", Quantity = 2,
                BatchComboId = "combo", BatchComboCount = 4
            });
            Dispatcher.UIThread.RunJobs();
            Assert.Same(item, Assert.Single(list.Items));
            Assert.Contains("小电视 × 4", gift.Text);
            Assert.Equal("￥12", value.Text);
            Assert.Equal(Color.Parse("#39B5C8"), Assert.IsAssignableFrom<ISolidColorBrush>(frame.BorderBrush).Color);

            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Contains("小电视", fixture.Room.InputDraft);

            var workspace = fixture.ViewModel.SelectedWorkspace!;
            workspace.AddRoom("200", "第二直播间");
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(list.Items);

            workspace.SelectedRoom = fixture.Room;
            Dispatcher.UIThread.RunJobs();
            Assert.Same(item, Assert.Single(list.Items));
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// 切房后迟到的插入聚焦不能覆盖新房间草稿。
    /// </summary>
    [AvaloniaFact]
    public void DelayedFeedInsertionCannotCrossRoomSelection()
    {
        using var fixture = new LiveRoomFeedViewTestContext();
        using var context = new WorkbenchContext(fixture.ViewModel);
        using var panels = new WorkbenchPanelSet(context);
        var interactions = new WorkbenchInteractionCoordinator(context, panels.Composer);
        var activated = new List<string>();
        interactions.SetPanelActivator(activated.Add);
        panels.Composer.Input.Text = "旧草稿";
        panels.Composer.Input.CaretIndex = 1;
        interactions.InsertFeedContent(fixture.Room, context.CaptureSelection()!, "弹幕");
        var workspace = fixture.ViewModel.SelectedWorkspace!;
        var second = workspace.AddRoom("200", "第二直播间");
        second.InputDraft = "新房间草稿";
        Dispatcher.UIThread.RunJobs();

        Assert.Equal([WorkbenchPanelIds.COMPOSER], activated);
        Assert.Equal("新房间草稿", panels.Composer.Input.Text);
        Assert.Equal("新房间草稿", second.InputDraft);
        Assert.Contains("弹幕", fixture.Room.InputDraft);
    }

    /// <summary>
    /// 按下旧消息后切房或更改房间身份，迟到的点击不能写入新草稿。
    /// 同时覆盖回收后的按钮，以及显式恢复旧消息上下文以模拟仍持有来源的迟到回调。
    /// </summary>
    [AvaloniaTheory]
    [InlineData(WorkbenchPanelIds.DANMU, false)]
    [InlineData(WorkbenchPanelIds.DANMU, true)]
    [InlineData(WorkbenchPanelIds.SUPER_CHAT, false)]
    [InlineData(WorkbenchPanelIds.SUPER_CHAT, true)]
    public void PressedFeedCannotInsertAfterRoomSelectionOrIdentityChanges(string panelId, bool changeIdentity)
    {
        using var fixture = new LiveRoomFeedViewTestContext();
        using var context = new WorkbenchContext(fixture.ViewModel);
        using var panels = new WorkbenchPanelSet(context);
        var panel = panels.Panels[panelId];
        var window = new Window { Width = 500, Height = 500, Content = panel };

        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            var button = FindMessageButton(panel);
            var content = button.GetVisualDescendants().OfType<Control>()
                .Single(control => control.Classes.Contains("regularFeedContent"));
            var point = content.TranslatePoint(new Point(content.Bounds.Width / 2, content.Bounds.Height / 2), window)!
                .Value;
            var item = button.DataContext;
            fixture.Room.InputDraft = "旧房间草稿";
            window.MouseDown(point, MouseButton.Left);

            if (changeIdentity)
            {
                fixture.Room.RoomId = "200";
            }
            else
            {
                fixture.ViewModel.SelectedWorkspace!.AddRoom("200", "第二直播间");
            }

            var currentRoom = context.CurrentRoom!;
            currentRoom.InputDraft = "新房间草稿";
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal("新房间草稿", currentRoom.InputDraft);
            button.DataContext = item;
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            window.MouseUp(point, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("新房间草稿", currentRoom.InputDraft);
            Assert.Equal("新房间草稿", panels.Composer.Input.Text);

            if (!changeIdentity)
            {
                Assert.Equal("旧房间草稿", fixture.Room.InputDraft);
            }
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// 迟到点击的消息已离开当前列表时，不能通过当前房间令牌插入。
    /// </summary>
    [AvaloniaTheory]
    [InlineData(WorkbenchPanelIds.DANMU)]
    [InlineData(WorkbenchPanelIds.SUPER_CHAT)]
    public void RemovedFeedCannotInsertIntoCurrentDraft(string panelId)
    {
        using var fixture = new LiveRoomFeedViewTestContext();
        using var context = new WorkbenchContext(fixture.ViewModel);
        using var panels = new WorkbenchPanelSet(context);
        var panel = panels.Panels[panelId];
        var window = new Window { Width = 500, Height = 500, Content = panel };

        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            var button = FindMessageButton(panel);
            fixture.Room.InputDraft = "保留草稿";

            if (button.DataContext is DanmuFeedItem danmu)
            {
                fixture.Room.DanmuItems.Remove(danmu);
            }
            else
            {
                fixture.Room.SuperChats.Remove(Assert.IsType<SuperChatItem>(button.DataContext));
            }

            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("保留草稿", fixture.Room.InputDraft);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// 同一个房间实例修改直播间号也会使旧交互代次失效。
    /// </summary>
    [AvaloniaFact]
    public async Task RoomIdentityChangeInvalidatesSelectionTokenWithoutDuplicateConfigurationLoad()
    {
        using var fixture = new LiveRoomFeedViewTestContext();
        using var context = new WorkbenchContext(fixture.ViewModel);
        await fixture.Room.DanmuConfigurationTask;
        Assert.Single(fixture.DanmuConfigService.GetRequests);
        var original = context.CaptureSelection();
        var notifications = 0;
        context.SelectionChanged += (_, _) => notifications++;
        fixture.Room.RoomId = "200";
        await fixture.Room.DanmuConfigurationTask;

        Assert.False(context.IsCurrent(original));
        Assert.True(context.IsCurrent(context.CaptureSelection()));
        Assert.Equal(1, notifications);
        Assert.Equal(2, fixture.DanmuConfigService.GetRequests.Count);
        Assert.Equal("200", fixture.DanmuConfigService.GetRequests[1].RoomId);
    }

    /// <summary>
    /// 普通视觉树卸载不改变房间的播放意图。
    /// </summary>
    [AvaloniaFact]
    public void DetachingPlayerDoesNotStopRoomPlaybackIntent()
    {
        using var fixture = new LiveRoomFeedViewTestContext();
        using var context = new WorkbenchContext(fixture.ViewModel);
        using var panel = new LivePlayerPanelView(context);
        var window = new Window { Content = panel };

        try
        {
            window.Show();
            fixture.Room.IsLivePlayerVisible = true;
            window.Content = null;
            Dispatcher.UIThread.RunJobs();
            Assert.True(fixture.Room.IsLivePlayerVisible);
            window.Content = panel;
            Dispatcher.UIThread.RunJobs();
            Assert.True(fixture.Room.IsLivePlayerVisible);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// 歌词库选择器在切房时要求宿主关闭，避免选择结果落入另一房间。
    /// </summary>
    [AvaloniaFact]
    public void PickerRequestsCloseWhenCurrentRoomChanges()
    {
        using var fixture = new LiveRoomFeedViewTestContext();
        using var context = new WorkbenchContext(fixture.ViewModel);
        using var picker = new LyricLibraryPickerView(context);
        fixture.ViewModel.OpenLyricLibraryPicker();
        var closeRequests = 0;
        picker.CloseRequested += (_, _) => closeRequests++;
        fixture.ViewModel.SelectedWorkspace!.AddRoom("200", "第二直播间");

        Assert.Equal(1, closeRequests);
        Assert.False(fixture.ViewModel.IsLyricLibraryPickerOpen);
    }

    /// <summary>
    /// 输入和追帧工具条在窄面板中换行，各操作保持在面板内部。
    /// </summary>
    [AvaloniaTheory]
    [InlineData(WorkbenchPanelIds.COMPOSER)]
    [InlineData(WorkbenchPanelIds.LIVE_PLAYER)]
    public void NarrowPanelToolbarsWrapWithoutHorizontalOverflow(string panelId)
    {
        using var fixture = new LiveRoomFeedViewTestContext();
        using var context = new WorkbenchContext(fixture.ViewModel);
        using var panels = new WorkbenchPanelSet(context);
        var panel = panels.Panels[panelId];
        var window = new Window { Width = 220, Height = 400, Content = panel };

        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            var toolbar = panel.GetVisualDescendants().OfType<WrapPanel>().Single();
            Assert.True(toolbar.Bounds.Height > toolbar.Children.Max(control => control.Bounds.Height) + 4);

            foreach (var control in toolbar.Children)
            {
                Assert.InRange(control.Bounds.Right, 0, toolbar.Bounds.Width + 0.5);
            }
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>红包面板显示当前房间的发包人、开奖状态和价值。</summary>
    [AvaloniaFact]
    public void RedPocketPanelShowsOnlyTheSelectedRoomsRedPockets()
    {
        using var fixture = new LiveRoomFeedViewTestContext();
        using var context = new WorkbenchContext(fixture.ViewModel);
        using var panels = new WorkbenchPanelSet(context);
        fixture.Room.AddRedPocket(new()
        {
            RoomId = "100", RedPocket = new() { LotId = 1, SenderUid = 42, SenderName = "发包人", TotalPrice = 2000 }
        });
        var panel = panels.RedPocket;
        var list = panel.FindControl<ListBox>("RedPocketListBox")!;
        var window = new Window { Width = 320, Height = 500, Content = panel };

        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            var item = Assert.Single(fixture.Room.RedPocketItems);
            Assert.Same(item, Assert.Single(list.Items));
            var button = FindMessageButton(panel);
            var textBlocks = button.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible).ToArray();
            Assert.Contains(textBlocks, text => text.Text == "发包人");
            var status = Assert.Single(textBlocks, text => text.Text?.Contains("等待开奖") == true);
            Assert.Contains(textBlocks, text => text.Text == "￥2");

            fixture.Room.AddRedPocket(new() { RoomId = "100", IsDrawn = true, RedPocket = new() { LotId = 1 } });
            Dispatcher.UIThread.RunJobs();
            Assert.Same(item, Assert.Single(list.Items));
            Assert.Contains("已开奖", status.Text);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Contains("已开奖", fixture.Room.InputDraft);

            var workspace = fixture.ViewModel.SelectedWorkspace!;
            workspace.AddRoom("200", "第二直播间");
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(list.Items);

            workspace.SelectedRoom = fixture.Room;
            Dispatcher.UIThread.RunJobs();
            Assert.Same(item, Assert.Single(list.Items));
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>所有实时列表切换方向时同步调整记录顺序、图标和定位边缘。</summary>
    [AvaloniaTheory]
    [InlineData(WorkbenchPanelIds.DANMU)]
    [InlineData(WorkbenchPanelIds.SUPER_CHAT)]
    [InlineData(WorkbenchPanelIds.GUARD_PURCHASE)]
    [InlineData(WorkbenchPanelIds.GIFT)]
    [InlineData(WorkbenchPanelIds.RED_POCKET)]
    public void FeedDirectionReordersItemsAndChangesLatestAction(string panelId)
    {
        using var fixture = new LiveRoomFeedViewTestContext();
        using var context = new WorkbenchContext(fixture.ViewModel);
        using var panels = new WorkbenchPanelSet(context);
        for (var index = 1; index <= 30; index++)
        {
            AddFeedMessage(fixture.Room, panelId, index);
        }

        var panel = Assert.IsAssignableFrom<WorkbenchFeedListPanel>(panels.Panels[panelId]);
        var button = Assert.IsType<Button>(panel.HeaderActionsTemplate!.Build(panel));
        button.DataContext = panel;
        DockPanel.SetDock(button, Avalonia.Controls.Dock.Top);
        var window = new Window
        {
            Width = 480, Height = 420, Content = new DockPanel { Children = { button, panel } }
        };

        try
        {
            window.Show();
            PumpLayout(window);
            var list = Assert.Single(panel.GetVisualDescendants().OfType<ItemsControl>(),
                control => control is ListBox or DanmuFeedList);
            var scroll = Assert.Single(panel.GetVisualDescendants().OfType<ScrollViewer>());
            var icon = Assert.IsType<LucideIcon>(button.Content);
            var chronological = list.Items.ToArray();
            Assert.True(scroll.ScrollBarMaximum.Y > 1);
            Assert.Equal(scroll.ScrollBarMaximum.Y, scroll.Offset.Y, 0.5);
            Assert.Equal(LucideIconKind.ArrowDownToLine, icon.Kind);

            FeedScrollTestInput.ScrollByWheel(scroll, 6);
            PumpLayout(window);
            Assert.InRange(scroll.Offset.Y, 0, scroll.ScrollBarMaximum.Y - 1);
            fixture.ViewModel.IsNewestFeedFirst = true;
            PumpLayout(window);

            Assert.Equal(chronological.Reverse(), list.Items);
            Assert.Equal(0, scroll.Offset.Y, 0.5);
            Assert.Equal(LucideIconKind.ArrowUpToLine, icon.Kind);
            var latest = AddFeedMessage(fixture.Room, panelId, 31);
            PumpLayout(window);
            Assert.Same(latest, list.Items[0]);
            Assert.NotNull(list.ContainerFromItem(latest));
            Assert.Equal(0, scroll.Offset.Y, 0.5);

            FeedScrollTestInput.ScrollByWheel(scroll, -6);
            PumpLayout(window);
            Assert.True(scroll.Offset.Y > 1);
            Assert.Same(panel.ScrollToLatestCommand, button.Command);
            button.Command!.Execute(null);
            PumpLayout(window);
            Assert.Equal(0, scroll.Offset.Y, 0.5);

            fixture.ViewModel.IsNewestFeedFirst = false;
            PumpLayout(window);
            Assert.Equal(chronological.Append(latest), list.Items);
            Assert.Equal(scroll.ScrollBarMaximum.Y, scroll.Offset.Y, 0.5);
            Assert.Equal(LucideIconKind.ArrowDownToLine, icon.Kind);
        }
        finally
        {
            window.Close();
        }
    }

    private static object AddFeedMessage(LiveRoomTabViewModel room, string panelId, int index)
    {
        var content = $"测试消息 {index}";
        switch (panelId)
        {
            case WorkbenchPanelIds.DANMU:
                room.AddDanmu(new() { RoomId = "100", Content = content });
                return room.DanmuItems[^1];
            case WorkbenchPanelIds.SUPER_CHAT:
                room.AddSuperChat(new() { RoomId = "100", MessageId = $"sc-{index}", Content = content });
                return room.SuperChats[^1];
            case WorkbenchPanelIds.GUARD_PURCHASE:
                room.AddGuardPurchase(new()
                {
                    RoomId = "100", MessageId = $"guard-{index}", Timestamp = 1800000000 + index,
                    Uid = 42, GuardLevel = 3, UserName = content
                });
                return room.GuardPurchaseItems[^1];
            case WorkbenchPanelIds.GIFT:
                room.AddGift(new() { RoomId = "100", Uid = 42, UserName = content, GiftName = "小电视", Quantity = 1 });
                return room.GiftItems[^1];
            case WorkbenchPanelIds.RED_POCKET:
                room.AddRedPocket(new()
                {
                    RoomId = "100", RedPocket = new() { LotId = index, SenderUid = 42, SenderName = content }
                });
                return room.RedPocketItems[^1];
            default:
                throw new ArgumentOutOfRangeException(nameof(panelId), panelId, null);
        }
    }

    private static void PumpLayout(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private static Button FindMessageButton(Control panel)
    {
        return panel.GetVisualDescendants().OfType<Button>().First(button =>
            button.Classes.Contains("danmuFeedButton") ||
            button.Classes.Contains("scFeedButton") && button.DataContext is SuperChatItem);
    }
}
