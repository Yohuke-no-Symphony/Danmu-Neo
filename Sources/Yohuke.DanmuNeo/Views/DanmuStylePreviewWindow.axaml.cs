using Avalonia.Input.Platform;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Yohuke.DanmuNeo.Services;
using Yohuke.DanmuNeo.ViewModels;
using Yohuke.DanmuNeo.ViewModels.Items;
using Yohuke.DanmuNeo.Views.Components;
using Yohuke.DanmuNeo.Windowing;

namespace Yohuke.DanmuNeo.Views;

/// <summary>
/// 提供普通弹幕、礼物、粉丝牌、SC 和上舰记录的离线样式与滚动行为预览。
/// </summary>
public partial class DanmuStylePreviewWindow : Window
{
    private readonly DanmuStylePreviewViewModel viewModel = new();
    private readonly FeedScrollController danmuScrollController;
    private readonly FeedScrollController superChatScrollController;
    private readonly FeedScrollController guardPurchaseScrollController;

    /// <summary>
    /// 初始化离线预览样本并连接与正式房间相同的滚动行为。
    /// </summary>
    public DanmuStylePreviewWindow()
    {
        InitializeComponent();
        DanmuItemsControl.AddHandler(Button.ClickEvent, FeedUserName_OnClick);
        WindowChrome.AttachFrame(this);
        DataContext = viewModel;
        danmuScrollController = new(DanmuScrollViewer, DanmuItemsControl);
        danmuScrollController.Attach(viewModel.DanmuItems);
        superChatScrollController = new(SuperChatListBox);
        superChatScrollController.Attach(viewModel.SuperChats);
        guardPurchaseScrollController = new(GuardPurchaseListBox);
        guardPurchaseScrollController.Attach(viewModel.GuardPurchaseItems);
        Closed += (_, _) =>
        {
            danmuScrollController.Dispose();
            superChatScrollController.Dispose();
            guardPurchaseScrollController.Dispose();
            viewModel.Dispose();
        };
        Opened += (_, _) =>
        {
            var ownerViewModel = Owner?.DataContext as MainWindowViewModel;
            CurrentMarkGroupPanel.IsVisible = ownerViewModel is not null;
            CurrentMarkGroupText.DataContext = ownerViewModel;
        };
        AddHandler(KeyDownEvent, PreviewWindow_OnPreviewKeyDown, RoutingStrategies.Tunnel);
        ThemeModeComboBox.SelectedIndex = 0;
    }

    private void PreviewWindow_OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || Owner?.DataContext is not MainWindowViewModel ownerViewModel ||
            ownerViewModel.IsRecordingShortcut || ownerViewModel.IsSettingsOpen || ownerViewModel.IsWorkspaceSettingsOpen ||
            ownerViewModel.IsAddDialogOpen ||
            ownerViewModel.IsConfirmDeleteDialogOpen || ownerViewModel.IsUpdateDialogOpen ||
            ownerViewModel.SelectedWorkspace is null ||
            ownerViewModel.SymbolGroups.Count == 0)
        {
            return;
        }

        var actionKey = ShortcutBindingService.GetTriggeredActionKey(
            ownerViewModel.Settings.ShortcutBindings, e.Key, e.KeyModifiers);

        if (actionKey == ShortcutActionKeys.INPUT_CYCLE_MARK_GROUP)
        {
            ownerViewModel.CycleWorkspaceMarkGroupCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void ThemeMode_OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is not ComboBox comboBox)
        {
            return;
        }

        RequestedThemeVariant = comboBox.SelectedIndex switch
        {
            1 => ThemeVariant.Light,
            2 => ThemeVariant.Dark,
            _ => ThemeVariant.Default
        };
    }

    private void AddDanmu_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        viewModel.AddDanmu();
    }

    private void AddDanmuBatch_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        viewModel.AddDanmuBatch();
    }

    private void AddSuperChat_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (viewModel.AddSuperChat())
        {
            PaidFeedTabs.SelectedItem = SuperChatTab;
        }
    }

    private async void FeedUserName_OnClick(object? sender, RoutedEventArgs e)
    {
        if (e.Source is Button { Content: TextBlock { Text: { } userName } } button &&
            button.Classes.Contains("feedUserNameButton") && Clipboard is { } clipboard)
        {
            e.Handled = true;
            await clipboard.SetTextAsync(userName);
        }
    }

    private void AddGuardPurchase_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (viewModel.AddGuardPurchase())
        {
            PaidFeedTabs.SelectedItem = GuardPurchaseTab;
        }
    }

    private void ResetSamples_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        viewModel.ResetSamples();
    }

    private void ClearSamples_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        viewModel.ClearSamples();
    }
}
