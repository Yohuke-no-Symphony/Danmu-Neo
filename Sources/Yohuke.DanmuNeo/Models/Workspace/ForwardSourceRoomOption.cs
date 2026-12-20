using CommunityToolkit.Mvvm.ComponentModel;

namespace Yohuke.DanmuNeo.Models.Workspace;

/// <summary>
/// 可作为转发源的直播间选项。
/// </summary>
public class ForwardSourceRoomOption : ObservableObject
{
    private string workspaceName = "";
    private string roomId = "";
    private string roomName = "";

    /// <summary>
    /// 选项键。
    /// </summary>
    public string Key => $"{WorkspaceId}|{RoomStateId}";

    /// <summary>
    /// 工作区 ID。
    /// </summary>
    public string WorkspaceId { get; set; } = "";

    /// <summary>
    /// 工作区名称。
    /// </summary>
    public string WorkspaceName
    {
        get => workspaceName;
        set
        {
            if (SetProperty(ref workspaceName, value))
            {
                OnPropertyChanged(nameof(DisplayName));
            }
        }
    }

    /// <summary>
    /// 直播间状态 ID。
    /// </summary>
    public string RoomStateId { get; set; } = "";

    /// <summary>
    /// 直播间 ID。
    /// </summary>
    public string RoomId
    {
        get => roomId;
        set
        {
            if (SetProperty(ref roomId, value))
            {
                OnPropertyChanged(nameof(DisplayName));
            }
        }
    }

    /// <summary>
    /// 直播间名称。
    /// </summary>
    public string RoomName
    {
        get => roomName;
        set
        {
            if (SetProperty(ref roomName, value))
            {
                OnPropertyChanged(nameof(DisplayName));
            }
        }
    }

    /// <summary>
    /// 显示名称。
    /// </summary>
    public string DisplayName => $"{WorkspaceName} / {(string.IsNullOrWhiteSpace(RoomName) ? RoomId : RoomName)} · {RoomId}";
}
