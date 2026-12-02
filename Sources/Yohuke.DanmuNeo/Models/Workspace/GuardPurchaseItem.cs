using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Yohuke.DanmuNeo.Services;

namespace Yohuke.DanmuNeo.Models.Workspace;

/// <summary>一次大航海购买或续费的展示项。</summary>
public sealed class GuardPurchaseItem : ObservableObject
{
    private string userName = "";

    /// <summary>大航海消息 ID。</summary>
    public string MessageId { get; init; } = "";

    /// <summary>购买或续费的用户 UID。</summary>
    public long UserUid { get; init; }

    /// <summary>事件时间，缺少服务器时间时使用接收时间。</summary>
    public DateTimeOffset Time { get; init; } = DateTimeOffset.Now;

    /// <summary>购买或续费的用户名。</summary>
    public string UserName
    {
        get => userName;
        set => SetProperty(ref userName, value);
    }

    /// <summary>大航海档位，1 为总督、2 为提督、3 为舰长。</summary>
    public required int GuardLevel { get; init; }

    /// <summary>当前界面语言下的大航海档位名称。</summary>
    public string GuardLevelName => GuardPurchaseStyleService.GetLevelName(GuardLevel);

    /// <summary>与粉丝牌一致的大航海档位颜色。</summary>
    public Color BorderColor => GuardPurchaseStyleService.GetBorderColor(GuardLevel);

    /// <summary>通知已显示的卡片重新读取本地化档位名称。</summary>
    public void RefreshLocalization()
    {
        OnPropertyChanged(nameof(GuardLevelName));
    }
}
