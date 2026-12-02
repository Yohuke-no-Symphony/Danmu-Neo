using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Yohuke.DanmuNeo.Models.Workspace;
using Yohuke.DanmuNeo.Services;

namespace Yohuke.DanmuNeo.Views.Components;

/// <summary>工作台和离线样式预览共用的大航海记录卡片。</summary>
public sealed partial class GuardPurchaseCardView : Button
{
    /// <summary>共享的用户头像缓存服务。</summary>
    public static readonly StyledProperty<IUserAvatarService?> AvatarServiceProperty =
        UserAvatarView.AvatarServiceProperty.AddOwner<GuardPurchaseCardView>();

    /// <summary>是否显示头像。</summary>
    public static readonly StyledProperty<bool> ShowAvatarProperty =
        UserAvatarView.ShowAvatarProperty.AddOwner<GuardPurchaseCardView>();

    /// <summary>创建可复制用户名的大航海记录卡片。</summary>
    public GuardPurchaseCardView()
    {
        InitializeComponent();
    }

    /// <summary>共享的用户头像缓存服务。</summary>
    public IUserAvatarService? AvatarService
    {
        get => GetValue(AvatarServiceProperty);
        set => SetValue(AvatarServiceProperty, value);
    }

    /// <summary>是否显示头像。</summary>
    public bool ShowAvatar
    {
        get => GetValue(ShowAvatarProperty);
        set => SetValue(ShowAvatarProperty, value);
    }

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(Button);

    private async void CopyUserName_OnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is GuardPurchaseItem item && TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard)
        {
            e.Handled = true;
            await clipboard.SetTextAsync(item.UserName);
        }
    }
}
