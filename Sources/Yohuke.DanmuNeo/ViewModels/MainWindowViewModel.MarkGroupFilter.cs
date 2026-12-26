using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Yohuke.DanmuNeo.Models.State;
using Yohuke.DanmuNeo.ViewModels.Items;

namespace Yohuke.DanmuNeo.ViewModels;

/// <summary>
/// 管理每个工作区在当前应用会话中的同传符号组筛选。
/// </summary>
public partial class MainWindowViewModel
{
    private WorkspaceViewModel? markGroupFilterEditWorkspace;
    private MarkSymbolGroup? composerSelectedMarkGroup;

    /// <summary>
    /// 同传输入框当前显示的符号组。
    /// </summary>
    public MarkSymbolGroup? ComposerSelectedMarkGroup
    {
        get => composerSelectedMarkGroup;
        set
        {
            if (value is null)
            {
                composerSelectedMarkGroup = null;
                OnPropertyChanged();
                return;
            }

            if (!ReferenceEquals(value, SelectedWorkspaceMarkGroup))
            {
                TrySelectWorkspaceMarkGroup(value);
            }

            composerSelectedMarkGroup = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// 当前工作区筛选弹窗中的临时选项。
    /// </summary>
    public ObservableCollection<MarkGroupFilterOption> MarkGroupFilterOptions { get; } = [];

    /// <summary>
    /// 是否正在编辑当前工作区的符号组筛选。
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSaveMarkGroupFilter))]
    private bool isMarkGroupFilterOpen;

    /// <summary>
    /// 是否可以保存当前临时选择。
    /// </summary>
    public bool CanSaveMarkGroupFilter => MarkGroupFilterOptions.Any(option => option.IsChecked);

    /// <summary>
    /// 打开当前工作区的符号组筛选编辑。
    /// </summary>
    public void BeginMarkGroupFilterEdit()
    {
        if (SelectedWorkspace is null)
        {
            return;
        }

        markGroupFilterEditWorkspace = SelectedWorkspace;
        var workspace = markGroupFilterEditWorkspace;
        var useFilter = workspace.IsMarkGroupFilterEnabled;
        ClearMarkGroupFilterOptions();

        foreach (var group in SymbolGroups)
        {
            var isChecked = !useFilter || workspace.MarkGroupFilterIds.Contains(group.Id);
            var option = new MarkGroupFilterOption(group, isChecked);
            option.PropertyChanged += MarkGroupFilterOption_OnPropertyChanged;
            MarkGroupFilterOptions.Add(option);
        }

        IsMarkGroupFilterOpen = true;
        OnPropertyChanged(nameof(CanSaveMarkGroupFilter));
    }

    /// <summary>
    /// 保存当前工作区的临时筛选。
    /// </summary>
    public bool ApplyMarkGroupFilter()
    {
        var workspace = markGroupFilterEditWorkspace;

        if (workspace is null || !ReferenceEquals(workspace, SelectedWorkspace) || !CanSaveMarkGroupFilter)
        {
            return false;
        }

        var selectedIds = MarkGroupFilterOptions
            .Where(option => option.IsChecked && SymbolGroups.Contains(option.Group))
            .Select(option => option.Group.Id)
            .ToArray();
        workspace.ApplyMarkGroupFilter(selectedIds);
        RefreshComposerMarkGroups();
        EnsureSelectedWorkspaceMarkGroupAllowed(workspace);
        OnPropertyChanged(nameof(IsComposerMarkGroupFilterEnabled));
        CloseMarkGroupFilterEdit();
        RefreshComposerSelectionBinding();
        return true;
    }

    /// <summary>
    /// 保存弹窗中的符号组筛选。
    /// </summary>
    [RelayCommand]
    private void SaveMarkGroupFilter()
    {
        ApplyMarkGroupFilter();
    }

    /// <summary>
    /// 恢复当前工作区的全部符号组并关闭筛选。
    /// </summary>
    public void ClearCurrentWorkspaceMarkGroupFilter()
    {
        var workspace = markGroupFilterEditWorkspace ?? SelectedWorkspace;

        if (workspace is null || !ReferenceEquals(workspace, SelectedWorkspace))
        {
            return;
        }

        workspace.ClearMarkGroupFilter();
        RefreshComposerMarkGroups();
        OnPropertyChanged(nameof(IsComposerMarkGroupFilterEnabled));
        CloseMarkGroupFilterEdit();
        RefreshComposerSelectionBinding();
    }

    /// <summary>
    /// 恢复当前工作区的全部符号组。
    /// </summary>
    [RelayCommand]
    private void RestoreAllMarkGroups()
    {
        ClearCurrentWorkspaceMarkGroupFilter();
    }

    /// <summary>
    /// 取消当前筛选编辑。
    /// </summary>
    public void CancelMarkGroupFilterEdit()
    {
        if (!IsMarkGroupFilterOpen && markGroupFilterEditWorkspace is null)
        {
            return;
        }

        CloseMarkGroupFilterEdit();
    }

    private void CloseMarkGroupFilterEdit()
    {
        IsMarkGroupFilterOpen = false;
        ClearMarkGroupFilterOptions();
        markGroupFilterEditWorkspace = null;
        OnPropertyChanged(nameof(CanSaveMarkGroupFilter));
    }

    private void ClearMarkGroupFilterOptions()
    {
        foreach (var option in MarkGroupFilterOptions)
        {
            option.PropertyChanged -= MarkGroupFilterOption_OnPropertyChanged;
        }

        MarkGroupFilterOptions.Clear();
    }

    private void MarkGroupFilterOption_OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MarkGroupFilterOption.IsChecked))
        {
            OnPropertyChanged(nameof(CanSaveMarkGroupFilter));
        }
    }

    private void MarkGroupFilter_OnSymbolGroupsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (var workspace in Workspaces)
        {
            workspace.PruneMarkGroupFilter(SymbolGroups);
        }

        RefreshComposerMarkGroups();

        if (IsMarkGroupFilterOpen)
        {
            RefreshMarkGroupFilterOptionsAfterSymbolGroupsChanged();
        }

        OnPropertyChanged(nameof(SelectedWorkspaceMarkGroup));
        OnPropertyChanged(nameof(IsComposerMarkGroupFilterEnabled));
    }

    private void RefreshMarkGroupFilterOptionsAfterSymbolGroupsChanged()
    {
        if (markGroupFilterEditWorkspace is null)
        {
            return;
        }

        var checkedIds = MarkGroupFilterOptions
            .Where(option => option.IsChecked)
            .Select(option => option.Group.Id)
            .ToHashSet(StringComparer.Ordinal);
        var hadPendingOptions = MarkGroupFilterOptions.Count > 0;
        var useFilter = markGroupFilterEditWorkspace.IsMarkGroupFilterEnabled;
        ClearMarkGroupFilterOptions();

        foreach (var group in SymbolGroups)
        {
            var isChecked = hadPendingOptions
                ? checkedIds.Contains(group.Id)
                : !useFilter || markGroupFilterEditWorkspace.MarkGroupFilterIds.Contains(group.Id);
            var option = new MarkGroupFilterOption(group, isChecked);
            option.PropertyChanged += MarkGroupFilterOption_OnPropertyChanged;
            MarkGroupFilterOptions.Add(option);
        }

        OnPropertyChanged(nameof(CanSaveMarkGroupFilter));
    }

    private void RefreshComposerMarkGroups()
    {
        var groups = SelectedWorkspace?.GetAvailableMarkGroups(SymbolGroups).ToArray() ?? SymbolGroups.ToArray();

        for (var index = 0; index < groups.Length; index++)
        {
            if (index < AvailableComposerMarkGroups.Count &&
                ReferenceEquals(AvailableComposerMarkGroups[index], groups[index]))
            {
                continue;
            }

            var currentIndex = AvailableComposerMarkGroups.IndexOf(groups[index]);

            if (currentIndex >= 0)
            {
                AvailableComposerMarkGroups.Move(currentIndex, index);
            }
            else
            {
                AvailableComposerMarkGroups.Insert(index, groups[index]);
            }
        }

        while (AvailableComposerMarkGroups.Count > groups.Length)
        {
            AvailableComposerMarkGroups.RemoveAt(AvailableComposerMarkGroups.Count - 1);
        }
    }

    private void EnsureSelectedWorkspaceMarkGroupAllowed(WorkspaceViewModel workspace)
    {
        var available = workspace.GetAvailableMarkGroups(SymbolGroups).ToArray();

        if (available.Length == 0 || workspace.SelectedMarkGroupId is not { } selectedId ||
            available.Any(group => group.Id == selectedId))
        {
            return;
        }

        if (TrySelectWorkspaceMarkGroup(available[0]))
        {
            _ = QueueWorkspaceMarkGroupSave();
        }
    }

    private void RefreshComposerSelectionBinding()
    {
        OnPropertyChanged(nameof(SelectedWorkspaceMarkGroup));
        composerSelectedMarkGroup = null;
        OnPropertyChanged(nameof(ComposerSelectedMarkGroup));
        composerSelectedMarkGroup = SelectedWorkspaceMarkGroup;
        OnPropertyChanged(nameof(ComposerSelectedMarkGroup));
        Dispatcher.UIThread.Post(() =>
        {
            if (!isDisposed)
            {
                composerSelectedMarkGroup = SelectedWorkspaceMarkGroup;
                OnPropertyChanged(nameof(ComposerSelectedMarkGroup));
            }
        }, DispatcherPriority.DataBind);
    }
}
