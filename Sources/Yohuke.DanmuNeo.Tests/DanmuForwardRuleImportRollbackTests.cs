using System.ComponentModel;
using Avalonia.Headless.XUnit;
using Yohuke.DanmuNeo.I18n;
using Yohuke.DanmuNeo.Models.Workspace;
using Yohuke.DanmuNeo.ViewModels;
using Yohuke.DanmuNeo.Windowing;

namespace Yohuke.DanmuNeo.Tests;

/// <summary>使用真实文件占用验证文件规则导入的回滚、提示和重试。</summary>
public class DanmuForwardRuleImportRollbackTests
{
    [AvaloniaTheory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task FailedSaveRollsBackOnlyImportedItemsAndAllowsRetry(bool releaseBeforeRollback, bool lockWorkspaces)
    {
        using var language = new LocalizationTestScope();
        Localization.SetLanguage("zh-CN");
        using var context = new DanmuForwardViewTestContext();
        var avatars = new FakeRoomAvatarService();
        using var app = new MainWindowViewModel(context.StateService, avatarCacheService: avatars,
            userNameService: new FakeBilibiliUserNameService());
        var workspace = app.Workspaces[0];
        var target = workspace.Rooms.Single(room => room.Id == "target-room");
        workspace.MoveRoom(target, 1);
        var originalRooms = workspace.Rooms.ToArray();
        var originalRule = Assert.Single(target.ForwardRules);
        using var selection = new WorkbenchContext(app);
        var capturedSelection = selection.CaptureSelection();
        DanmuForwardRuleShareEntry[] entries =
        [
            new() { SourceRoomId = "300", SenderUid = "84", ContentPattern = "^中文.*$" },
            new() { SourceRoomId = "300", SenderUid = "126", ContentPattern = "^【.*】$" }
        ];
        var path = lockWorkspaces ? context.StateService.WorkspacesFilePath : context.StateService.SettingsFilePath;
        using var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
        void ReleaseLock(object? sender, PropertyChangedEventArgs e)
        {
            if (releaseBeforeRollback && e.PropertyName == nameof(app.StatusMessage))
            {
                locked.Dispose();
            }
        }

        app.PropertyChanged += ReleaseLock;
        InvalidOperationException error;
        try
        {
            error = await Assert.ThrowsAsync<InvalidOperationException>(() => app.ImportForwardRulesAsync(target, entries));
        }
        finally
        {
            app.PropertyChanged -= ReleaseLock;
            locked.Dispose();
        }

        Assert.Equal(originalRooms, workspace.Rooms);
        Assert.Same(originalRule, Assert.Single(target.ForwardRules));
        Assert.Same(originalRule.State, Assert.Single(target.State.ForwardRules));
        Assert.Same(target, workspace.SelectedRoom);
        Assert.True(selection.IsCurrent(capturedSelection));
        Assert.DoesNotContain("300", avatars.RequestedRooms);
        Assert.Contains(releaseBeforeRollback ? "可以重试" : "回滚后的配置保存失败", LocalizedExceptionText.Get(error));
        Localization.SetLanguage("en-US");
        Assert.Contains(releaseBeforeRollback ? "rolled back" : "could not be saved", LocalizedExceptionText.Get(error));
        var persisted = context.StateService.Load().Workspaces[0];
        Assert.Equal(2, persisted.LiveRooms.Count);
        Assert.Single(persisted.LiveRooms.Single(room => room.Id == target.Id).ForwardRules);

        Assert.Equal(2, await app.ImportForwardRulesAsync(target, entries));
        Assert.Equal(3, workspace.Rooms.Count);
        Assert.Equal(3, target.ForwardRules.Count);
        Assert.Contains("300", avatars.RequestedRooms);
        var retried = context.StateService.Load().Workspaces[0];
        Assert.Equal(3, retried.LiveRooms.Count);
        Assert.Equal(3, retried.LiveRooms.Single(room => room.Id == target.Id).ForwardRules.Count);
        Assert.Equal(0, await app.ImportForwardRulesAsync(target, entries));
    }
}
