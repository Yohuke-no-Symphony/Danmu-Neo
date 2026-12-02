using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Yohuke.DanmuNeo.I18n;

namespace Yohuke.DanmuNeo.Models.Workspace;

/// <summary>
/// Super Chat 留言的展示项。
/// </summary>
public class SuperChatItem : ObservableObject
{
    private string userName = "";
    private string priceText = "";
    private string content = "";

    /// <summary>
    /// SC 消息 ID。
    /// </summary>
    public string MessageId { get; set; } = "";

    /// <summary>发送 SC 的用户 UID。</summary>
    public long UserUid { get; set; }

    /// <summary>
    /// 发送时间。
    /// </summary>
    public DateTimeOffset Time { get; set; } = DateTimeOffset.Now;

    /// <summary>
    /// 用户名。
    /// </summary>
    public string UserName
    {
        get => userName;
        set => SetProperty(ref userName, value);
    }

    /// <summary>
    /// 金额文本。
    /// </summary>
    public string PriceText
    {
        get => BatteryAmount is { } amount ? Localization.Format("Preview.BatteryAmount", amount) : priceText;
        set
        {
            if (SetProperty(ref priceText, value))
            {
                OnPropertyChanged(nameof(DetailLine));
            }
        }
    }

    /// <summary>
    /// 应用生成的 SC 预览档位金额；真实消息保持服务器提供的金额文本。
    /// </summary>
    public int? BatteryAmount { get; set; }

    /// <summary>
    /// SC 边框颜色。
    /// </summary>
    public Color BorderColor { get; set; } = Color.Parse("#2A60B2");

    /// <summary>
    /// 展示时间。
    /// </summary>
    public string DisplayTime => Time.ToLocalTime().ToString("HH:mm:ss");

    /// <summary>
    /// 刷新预览金额的本地化显示。
    /// </summary>
    public void RefreshLocalization()
    {
        OnPropertyChanged(nameof(PriceText));
        OnPropertyChanged(nameof(DetailLine));
    }

    /// <summary>
    /// 详情行。
    /// </summary>
    public string DetailLine => string.IsNullOrWhiteSpace(PriceText) ? DisplayTime : $"{DisplayTime} · {PriceText}";

    /// <summary>
    /// SC 内容。
    /// </summary>
    public string Content
    {
        get => content;
        set => SetProperty(ref content, value);
    }
}
