using System.Text.Json.Serialization;

namespace Yohuke.DanmuNeo.Models.Workspace;

/// <summary>可跨应用分享的单条转发规则，不包含本地配置引用。</summary>
public sealed class DanmuForwardRuleShareEntry
{
    /// <summary>来源直播间房间号。</summary>
    [JsonRequired]
    public string SourceRoomId { get; set; } = "";

    /// <summary>匹配的发送人 UID，空值表示不按发送人筛选。</summary>
    [JsonRequired]
    public string SenderUid { get; set; } = "";

    /// <summary>匹配弹幕内容的正则表达式。</summary>
    [JsonRequired]
    public string ContentPattern { get; set; } = "";
}
