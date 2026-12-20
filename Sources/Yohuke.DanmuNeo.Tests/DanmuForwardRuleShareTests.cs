using System.Text.Json;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Yohuke.DanmuNeo.Models.Workspace;
using Yohuke.DanmuNeo.Services;
using Yohuke.DanmuNeo.ViewModels;

namespace Yohuke.DanmuNeo.Tests;

/// <summary>跨应用文件导入的房间补建、去重、账号与空符号集成验证。</summary>
public class DanmuForwardRuleShareTests
{
    [AvaloniaFact]
    public async Task ImportSkipsTargetRoomAndRepeatedImportsDoNotCreateBlankSources()
    {
        using var context = new DanmuForwardViewTestContext();
        var state = context.StateService.Load();
        state.Workspaces[0].LiveRooms.Single(room => room.Id == "target-room").RoomId = "27016766";
        state.Workspaces[0].LiveRooms.Single(room => room.Id == "source-room").RoomId = "21685677";
        state.Workspaces.Add(new()
        {
            Id = "another-workspace", LiveRooms = [new() { RoomId = "27016766" }]
        });
        context.StateService.Save(state);
        using var app = new MainWindowViewModel(context.StateService, avatarCacheService: new FakeRoomAvatarService(),
            userNameService: new FakeBilibiliUserNameService());
        var workspace = app.Workspaces.Single(item => item.Id == "workspace");
        var target = workspace.Rooms.Single(room => room.Id == "target-room");
        var originalRule = Assert.Single(target.ForwardRules);
        DanmuForwardRuleShareEntry[] entries =
        [
            new() { SourceRoomId = "21685677", SenderUid = "112312", ContentPattern = "^0【.*?】$" },
            new() { SourceRoomId = "27016766", SenderUid = "10029571", ContentPattern = "^熊【.*?】$" },
            new() { SourceRoomId = "027016766", SenderUid = "10029571", ContentPattern = "^熊【.*?】$" },
            new() { SourceRoomId = "21685677", SenderUid = "12312312", ContentPattern = "^菜【.*?】$" },
            new() { SourceRoomId = "14327465", SenderUid = "23423423", ContentPattern = "^猫【.*?】$" },
            new() { SourceRoomId = "1321846", SenderUid = "34534534", ContentPattern = "^夏【.*?】$" }
        ];

        Assert.Equal(4, await app.ImportForwardRulesAsync(target, entries));
        Assert.Equal(0, await app.ImportForwardRulesAsync(target, entries));
        Assert.Equal(5, target.ForwardRules.Count);
        Assert.Same(originalRule, target.ForwardRules[0]);
        Assert.Equal(4, workspace.Rooms.Count);
        Assert.All(target.ForwardRules, rule =>
        {
            var source = Assert.Single(target.ForwardSourceRooms.Where(option => option.Key == rule.SourceRoomKey));
            Assert.NotEqual(target.RoomId, source.RoomId);
        });
        var saved = context.StateService.Load().Workspaces.Single(item => item.Id == workspace.Id);
        Assert.DoesNotContain(saved.LiveRooms.Single(room => room.Id == target.Id).ForwardRules,
            rule => rule.SourceWorkspaceId == workspace.Id && rule.SourceRoomStateId == target.Id);
    }

    [AvaloniaFact]
    public async Task SelfOnlyFileDoesNotCreateRulesOrRooms()
    {
        using var context = new DanmuForwardViewTestContext();
        var app = context.ViewModel;
        Assert.Equal(0, await app.ImportForwardRulesAsync(context.Room,
            [new() { SourceRoomId = context.Room.RoomId, SenderUid = "10029571", ContentPattern = "^熊【.*?】$" }]));
        Assert.Single(context.Room.ForwardRules);
        Assert.Equal(2, app.Workspaces[0].Rooms.Count);
    }

    [AvaloniaFact]
    public async Task ExistingUnnamedRoomIsRepairedOnApplicationLoad()
    {
        using var context = new DanmuForwardViewTestContext();
        var state = context.StateService.Load();
        state.Workspaces[0].LiveRooms.Add(new() { Id = "old-import", RoomId = "300", RoomName = "300" });
        context.StateService.Save(state);
        var response = new TaskCompletionSource<RoomAvatarResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var avatars = new FakeRoomAvatarService
        {
            RespondAsync = room => room == "300" ? response.Task : Task.FromResult(new RoomAvatarResult())
        };
        using var app = new MainWindowViewModel(context.StateService, avatarCacheService: avatars,
            userNameService: new FakeBilibiliUserNameService());
        response.SetResult(new() { OwnerName = "补全主播名", OwnerUid = "12345" });
        for (var attempt = 0; attempt < 200; attempt++)
        {
            Dispatcher.UIThread.RunJobs();
            if (context.StateService.Load().Workspaces[0].LiveRooms.Single(room => room.Id == "old-import").RoomName == "补全主播名")
            {
                break;
            }

            await Task.Delay(10);
        }

        Assert.Contains("300", avatars.RequestedRooms);
        Assert.All(app.Workspaces[0].Rooms.Where(room => room.Id != "old-import"), room =>
            Assert.Contains("补全主播名", room.ForwardSourceRooms.Single(option => option.RoomStateId == "old-import").DisplayName));
        Assert.Equal("补全主播名", context.StateService.Load().Workspaces[0].LiveRooms.Single(room => room.Id == "old-import").RoomName);
    }

    [AvaloniaTheory]
    [InlineData("", false)]
    [InlineData("avatar.png", false)]
    [InlineData("", true)]
    public async Task ImportedRoomIdentityUpdatesExistingSourceOptionAndIsSaved(string avatarPath, bool customName)
    {
        using var context = new DanmuForwardViewTestContext();
        var response = new TaskCompletionSource<RoomAvatarResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var avatars = new FakeRoomAvatarService
        {
            RespondAsync = room => room == "300" ? response.Task : Task.FromResult(new RoomAvatarResult())
        };
        using var app = new MainWindowViewModel(context.StateService, avatarCacheService: avatars,
            userNameService: new FakeBilibiliUserNameService());
        var workspace = app.Workspaces[0];
        var target = workspace.Rooms.Single(room => room.Id == "target-room");
        await app.ImportForwardRulesAsync(target, [new() { SourceRoomId = "300", SenderUid = "84", ContentPattern = ".*" }]);
        var source = workspace.Rooms.Single(room => room.RoomId == "300");
        var rule = target.ForwardRules.Last();
        var option = target.ForwardSourceRooms.Single(item => item.RoomStateId == source.Id);
        var key = rule.SourceRoomKey;
        var resets = 0;
        var displayUpdates = 0;
        target.ForwardSourceRooms.CollectionChanged += (_, _) => resets++;
        option.PropertyChanged += (_, e) => displayUpdates += e.PropertyName == nameof(option.DisplayName) ? 1 : 0;
        if (customName)
        {
            source.RoomName = "自定义名称";
        }

        response.SetResult(new() { OwnerUid = "12345", OwnerName = "主播昵称", AvatarPath = avatarPath });
        var expectedName = customName ? "自定义名称" : "主播昵称";
        for (var attempt = 0; attempt < 200; attempt++)
        {
            Dispatcher.UIThread.RunJobs();
            var saved = context.StateService.Load().Workspaces[0].LiveRooms.Single(room => room.Id == source.Id);
            if (saved.RoomName == expectedName && saved.OwnerUid == "12345")
            {
                break;
            }

            await Task.Delay(10);
        }

        Assert.Equal(expectedName, source.RoomName);
        Assert.Equal("12345", source.OwnerUid);
        Assert.Same(option, target.ForwardSourceRooms.Single(item => item.RoomStateId == source.Id));
        Assert.Contains(expectedName, option.DisplayName);
        Assert.True(displayUpdates > 0);
        Assert.Equal(0, resets);
        Assert.Equal(key, rule.SourceRoomKey);
        Assert.Same(target, workspace.SelectedRoom);
        var persisted = context.StateService.Load().Workspaces[0].LiveRooms.Single(room => room.Id == source.Id);
        Assert.Equal(expectedName, persisted.RoomName);
        Assert.Equal("12345", persisted.OwnerUid);
    }

    [Fact]
    public void DefaultForwardSymbolsAreEmptyWhenPersistedGroupIsMissing()
    {
        var service = new DanmuForwardService();
        var content = service.CreateForwardContent(new() { Content = "【中文】" },
            new() { MarkSymbolGroupId = MarkSymbolService.DEFAULT_FORWARD_GROUP_ID }, new(), []);
        Assert.Equal("", content.Prefix);
        Assert.Equal("", content.Suffix);
        Assert.Equal("【中文】", content.Body);
    }

    [AvaloniaFact]
    public async Task ImportReusesSourceFromAnotherWorkspace()
    {
        using var context = new DanmuForwardViewTestContext();
        var state = context.StateService.Load();
        state.Workspaces.Add(new()
        {
            Id = "other-workspace", Name = "Other",
            LiveRooms = [new() { Id = "other-source", RoomId = "400" }]
        });
        context.StateService.Save(state);
        using var app = new MainWindowViewModel(context.StateService, avatarCacheService: new FakeRoomAvatarService(),
            userNameService: new FakeBilibiliUserNameService());
        var workspace = app.Workspaces.Single(item => item.Id == "workspace");
        var target = workspace.Rooms.Single(room => room.Id == "target-room");
        Assert.Equal(1, await app.ImportForwardRulesAsync(target,
            [new() { SourceRoomId = "400", SenderUid = "84", ContentPattern = "^.*$" }]));
        Assert.Equal(2, workspace.Rooms.Count);
        Assert.Equal("other-workspace", target.ForwardRules.Last().State.SourceWorkspaceId);
        Assert.Equal("other-source", target.ForwardRules.Last().State.SourceRoomStateId);
    }

    [AvaloniaFact]
    public async Task ImportCreatesMissingRoomsSkipsDuplicatesAndPersistsDefaults()
    {
        using var context = new DanmuForwardViewTestContext();
        using var app = new MainWindowViewModel(context.StateService, avatarCacheService: new FakeRoomAvatarService(),
            userNameService: new FakeBilibiliUserNameService());
        var workspace = app.Workspaces[0];
        var target = workspace.Rooms.Single(room => room.Id == "target-room");
        target.State.AccountOverrideId = "default-account";
        DanmuForwardRuleShareEntry[] entries =
        [
            new() { SourceRoomId = "100", SenderUid = "42", ContentPattern = "" },
            new() { SourceRoomId = "300", SenderUid = "84", ContentPattern = "^中文.*$" },
            new() { SourceRoomId = "300", SenderUid = "84", ContentPattern = "^中文.*$" },
            new() { SourceRoomId = "300", SenderUid = "126", ContentPattern = "^【.*】$" }
        ];

        Assert.Equal(2, await app.ImportForwardRulesAsync(target, entries));
        Assert.Same(target, workspace.SelectedRoom);
        var source = Assert.Single(workspace.Rooms.Where(room => room.RoomId == "300"));
        Assert.Equal(3, target.ForwardRules.Count);
        Assert.All(target.ForwardRules.Skip(1), rule =>
        {
            Assert.Equal(source.Id, rule.State.SourceRoomStateId);
            Assert.Equal(workspace.Id, rule.State.SourceWorkspaceId);
            Assert.Equal("", rule.AccountOverrideId);
            Assert.False(rule.IsEnabled);
            Assert.Equal(MarkSymbolService.DEFAULT_FORWARD_GROUP_ID, rule.MarkSymbolGroupId);
            var marks = Assert.Single(rule.SymbolGroups.Where(group => group.Id == rule.MarkSymbolGroupId));
            Assert.Equal("默认转发符号", marks.Name);
            Assert.Equal("", marks.TranslateOpenMark);
            Assert.Equal("", marks.TranslateCloseMark);
        });
        Assert.Equal(0, await app.ImportForwardRulesAsync(target, entries));
        Assert.Equal(3, workspace.Rooms.Count);
        var restored = context.StateService.Load().Workspaces[0];
        Assert.Equal(3, restored.LiveRooms.Count);
        Assert.All(restored.LiveRooms.Single(room => room.Id == target.Id).ForwardRules.Skip(1), rule =>
            Assert.Equal(MarkSymbolService.DEFAULT_FORWARD_GROUP_ID, rule.MarkSymbolGroupId));
    }

    [AvaloniaFact]
    public void ExportContainsOnlyPortableFieldsAndClipboardRemainsUnchanged()
    {
        using var context = new DanmuForwardViewTestContext();
        var entries = context.ViewModel.ExportForwardRules(context.Room.State.ForwardRules);
        var entry = Assert.Single(entries);
        Assert.Equal("100", entry.SourceRoomId);
        using var file = JsonDocument.Parse(DanmuForwardRuleShareService.Serialize(entries));
        Assert.Equal("Yohuke.DanmuNeo.ForwardRules.FileFormat", file.RootElement.GetProperty("Format").GetString());
        Assert.Equal(1, file.RootElement.GetProperty("Version").GetInt32());
        Assert.Equal(["Format", "Version", "Rules"], file.RootElement.EnumerateObject().Select(property => property.Name));
        Assert.Equal(["SourceRoomId", "SenderUid", "ContentPattern"],
            file.RootElement.GetProperty("Rules")[0].EnumerateObject().Select(property => property.Name));
        using var clipboard = JsonDocument.Parse(DanmuForwardRuleClipboardService.Serialize(context.Room.State.ForwardRules));
        Assert.Equal(1, clipboard.RootElement.GetProperty("Version").GetInt32());
        Assert.Equal("workspace", clipboard.RootElement.GetProperty("Rules")[0].GetProperty("SourceWorkspaceId").GetString());
    }

    [AvaloniaFact]
    public async Task InvalidBatchDoesNotCreateRoomsOrRules()
    {
        using var context = new DanmuForwardViewTestContext();
        DanmuForwardRuleShareEntry[] entries = [new() { SourceRoomId = "300" }, new() { SourceRoomId = "invalid" }];
        await Assert.ThrowsAsync<InvalidDataException>(() => context.ViewModel.ImportForwardRulesAsync(context.Room, entries));
        Assert.Equal(2, context.ViewModel.Workspaces[0].Rooms.Count);
        Assert.Single(context.Room.ForwardRules);
    }
}
