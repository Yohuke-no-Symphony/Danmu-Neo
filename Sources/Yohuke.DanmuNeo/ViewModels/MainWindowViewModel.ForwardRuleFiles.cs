using System.Globalization;
using Yohuke.DanmuNeo.I18n;
using Yohuke.DanmuNeo.Models.State;
using Yohuke.DanmuNeo.Models.Workspace;
using Yohuke.DanmuNeo.Services;
using Yohuke.DanmuNeo.ViewModels.Items;

namespace Yohuke.DanmuNeo.ViewModels;

public partial class MainWindowViewModel
{
    /// <summary>将本地来源引用转换为可跨应用分享的房间号，缺失来源时拒绝导出。</summary>
    public IReadOnlyList<DanmuForwardRuleShareEntry> ExportForwardRules(IEnumerable<DanmuForwardRuleState> rules)
    {
        return rules.Select(rule =>
        {
            var source = Workspaces.FirstOrDefault(workspace => workspace.Id == rule.SourceWorkspaceId)?
                .Rooms.FirstOrDefault(room => room.Id == rule.SourceRoomStateId);
            if (source is null)
            {
                throw LocalizedExceptionText.Create("Services.ForwardRuleFile.MissingSource",
                    message => new InvalidDataException(message));
            }

            return new DanmuForwardRuleShareEntry
            {
                SourceRoomId = source.RoomId, SenderUid = rule.SenderUid, ContentPattern = rule.ContentPattern
            };
        }).ToArray();
    }

    /// <summary>
    /// 向目标房间追加文件规则，按房间号、UID 与正则去重，缺失来源在目标工作区补建。
    /// 新规则继承目标房间账号，使用内置空符号组并保持禁用。
    /// </summary>
    /// <remarks>失败时撤销本批次新增内容并尝试保存还原后的状态，异常中包含回滚结果。</remarks>
    public async Task<int> ImportForwardRulesAsync(LiveRoomTabViewModel target,
        IReadOnlyList<DanmuForwardRuleShareEntry> entries)
    {
        ObjectDisposedException.ThrowIf(isDisposed, this);
        var workspace = Workspaces.FirstOrDefault(item => item.Rooms.Contains(target))
            ?? throw new ArgumentException("Target room must belong to this application.", nameof(target));
        var validated = DanmuForwardRuleShareService.Deserialize(DanmuForwardRuleShareService.Serialize(entries));
        var existing = ExportForwardRules(target.State.ForwardRules.Where(rule => Workspaces.Any(item =>
                item.Id == rule.SourceWorkspaceId && item.Rooms.Any(room => room.Id == rule.SourceRoomStateId))))
            .Select(RuleKey).ToHashSet();
        var states = new List<DanmuForwardRuleState>();
        var createdRooms = new List<LiveRoomTabViewModel>();
        IReadOnlyList<DanmuForwardRuleViewModel> addedRules = [];
        try
        {
            foreach (var entry in validated)
            {
                if (RoomNumber(entry.SourceRoomId) == RoomNumber(target.RoomId) || !existing.Add(RuleKey(entry)))
                {
                    continue;
                }

                var sourceWorkspace = workspace;
                var source = workspace.Rooms.FirstOrDefault(room => RoomNumber(room.RoomId) == RoomNumber(entry.SourceRoomId));
                if (source is null)
                {
                    sourceWorkspace = Workspaces.FirstOrDefault(item => item.Rooms.Any(room =>
                        RoomNumber(room.RoomId) == RoomNumber(entry.SourceRoomId))) ?? workspace;
                    source = sourceWorkspace.Rooms.FirstOrDefault(room => RoomNumber(room.RoomId) == RoomNumber(entry.SourceRoomId));
                }

                if (source is null)
                {
                    source = workspace.AddRoom(RoomNumber(entry.SourceRoomId), "", select: false);
                    createdRooms.Add(source);
                }

                states.Add(new()
                {
                    SourceWorkspaceId = sourceWorkspace.Id, SourceRoomStateId = source.Id,
                    SenderUid = entry.SenderUid.Trim(), ContentPattern = entry.ContentPattern,
                    AccountOverrideId = "", MarkSymbolGroupId = MarkSymbolService.DEFAULT_FORWARD_GROUP_ID
                });
            }

            if (states.Count == 0)
            {
                return 0;
            }

            RefreshForwardSourceRooms();
            addedRules = target.AppendForwardRuleStates(states);
            await SaveAsync();
            foreach (var room in createdRooms)
            {
                ConfigureRoom(room, workspace);
            }
        }
        catch (Exception importError)
        {
            var memoryRestored = false;
            try
            {
                target.RollbackForwardRuleStates(addedRules);
                foreach (var room in createdRooms)
                {
                    workspace.RemoveRoom(room, preserveSelection: true);
                }

                RefreshForwardSourceRooms();
                memoryRestored = true;
                await SaveAsync();
            }
            catch (Exception rollbackError)
            {
                throw LocalizedExceptionText.Create(memoryRestored
                        ? "Services.ForwardRuleFile.RollbackSaveFailed"
                        : "Services.ForwardRuleFile.RollbackFailed",
                    message => new InvalidOperationException(message, new AggregateException(importError, rollbackError)),
                    new Func<string>(() => LocalizedExceptionText.Get(importError)),
                    new Func<string>(() => LocalizedExceptionText.Get(rollbackError)));
            }

            throw LocalizedExceptionText.Create("Services.ForwardRuleFile.ImportRolledBack",
                message => new InvalidOperationException(message, importError),
                new Func<string>(() => LocalizedExceptionText.Get(importError)));
        }

        return states.Count;
    }

    private static (string Room, string Uid, string Pattern) RuleKey(DanmuForwardRuleShareEntry entry)
        => (RoomNumber(entry.SourceRoomId), entry.SenderUid.Trim(), entry.ContentPattern);

    private static string RoomNumber(string roomId)
        => long.TryParse(roomId, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number.ToString(CultureInfo.InvariantCulture) : roomId;
}
