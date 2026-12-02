using Avalonia.Media;
using Yohuke.DanmuCore.Apis.Models.Bilibili;

namespace Yohuke.DanmuNeo.Tests;

/// <summary>
/// 房间弹幕元数据与付费事件列表测试。
/// </summary>
public class LiveRoomFeedMetadataTests
{
    /// <summary>
    /// 收到的粉丝牌名称与等级映射到展示项。
    /// </summary>
    [Fact]
    public void DanmuPreservesMedalAndAdminStatus()
    {
        using var context = new RoomModerationTestContext();
        context.Room.AddDanmu(new()
        {
            RoomId = "100", Uid = 42, UserName = "带牌用户", Content = "弹幕", IsRoomAdmin = true,
            MedalName = "夜更", MedalLevel = 25, MedalGuardLevel = 3
        });

        var item = context.Room.DanmuItems[^1];
        Assert.Equal("100", item.RoomId);
        Assert.True(item.IsRoomAdmin);
        Assert.True(item.HasMedal);
        Assert.Equal("夜更 25", item.MedalText);
        Assert.Equal(3, item.MedalGuardLevel);
        Assert.Equal(Color.Parse("#3171D2"), item.MedalBorderColor);
        Assert.False(context.Item.HasMedal);
        Assert.Empty(context.Item.MedalText);
    }

    /// <summary>
    /// 三个上舰档位和 SC 分别进入各自的实时列表。
    /// </summary>
    [Theory]
    [InlineData(1, "总督", "#E89539")]
    [InlineData(2, "提督", "#B45AB8")]
    [InlineData(3, "舰长", "#3171D2")]
    public void GuardAndSuperChatPopulateSeparateFeeds(int level, string label, string color)
    {
        using var context = new RoomModerationTestContext();
        context.Room.AddSuperChat(new()
        {
            MessageId = "sc1", RoomId = "100", UserName = "SC用户", Content = "留言", PriceText = "¥30",
            Timestamp = 1800000000
        });
        context.Room.AddGuardPurchase(new()
        {
            RoomId = "100", Uid = 42, UserName = "上舰用户", GuardLevel = level, Timestamp = 1800000001, Quantity = 1
        });

        var purchase = Assert.Single(context.Room.GuardPurchaseItems);
        Assert.Equal(label, purchase.GuardLevelName);
        Assert.Equal(Color.Parse(color), purchase.BorderColor);
        Assert.Equal("上舰用户", purchase.UserName);
        var superChat = Assert.Single(context.Room.SuperChats);
        Assert.Equal("¥30", superChat.PriceText);
        context.Room.CopySuperChat(superChat);
        Assert.Contains("留言", context.Room.InputDraft);
    }

    /// <summary>大量上舰记录和 SC 分别淘汰各自最早的记录。</summary>
    [Fact]
    public void PaidFeedsKeepIndependentRetentionLimits()
    {
        using var context = new RoomModerationTestContext();

        for (var index = 0; index <= 100; index++)
        {
            context.Room.AddSuperChat(new() { MessageId = $"sc-{index}", RoomId = "100" });
            context.Room.AddGuardPurchase(new()
            {
                MessageId = $"guard-{index}", RoomId = "100", Uid = 42, GuardLevel = 3,
                Timestamp = 1800000000 + index
            });
        }

        Assert.Equal(100, context.Room.SuperChats.Count);
        Assert.Equal("sc-1", context.Room.SuperChats[0].MessageId);
        Assert.Equal("sc-100", context.Room.SuperChats[^1].MessageId);
        Assert.Equal(100, context.Room.GuardPurchaseItems.Count);
        Assert.Equal("guard-1", context.Room.GuardPurchaseItems[0].MessageId);
        Assert.Equal("guard-100", context.Room.GuardPurchaseItems[^1].MessageId);
    }

    /// <summary>
    /// 相同购买记录去重，后续续费保留。
    /// </summary>
    [Fact]
    public void GuardDuplicateIsSuppressedButRenewalRemains()
    {
        using var context = new RoomModerationTestContext();
        var purchase = new BilibiliGuardPurchaseMessage
        {
            RoomId = "100", Uid = 42, UserName = "用户", GuardLevel = 3, Timestamp = 1800000000, Quantity = 1
        };
        context.Room.AddGuardPurchase(purchase);
        context.Room.AddGuardPurchase(purchase);
        Assert.Single(context.Room.GuardPurchaseItems);
        purchase.Timestamp++;
        context.Room.AddGuardPurchase(purchase);
        Assert.Equal(2, context.Room.GuardPurchaseItems.Count);
    }

    /// <summary>
    /// 没有服务器时间时显示接收时间，不使用虚构时间作去重。
    /// </summary>
    [Fact]
    public void GuardWithoutTimestampUsesReceptionTimeOnlyForDisplay()
    {
        using var context = new RoomModerationTestContext();
        var before = DateTimeOffset.Now;
        context.Room.AddGuardPurchase(new() { RoomId = "100", Uid = 42, UserName = "用户", GuardLevel = 3 });

        Assert.InRange(Assert.Single(context.Room.GuardPurchaseItems).Time, before, DateTimeOffset.Now);
    }
}
