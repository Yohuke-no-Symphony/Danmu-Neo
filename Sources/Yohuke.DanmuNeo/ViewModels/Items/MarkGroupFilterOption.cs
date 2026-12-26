using CommunityToolkit.Mvvm.ComponentModel;
using Yohuke.DanmuNeo.Models.State;

namespace Yohuke.DanmuNeo.ViewModels.Items;

/// <summary>
/// 同传符号组筛选弹窗中的临时选项。
/// </summary>
public sealed partial class MarkGroupFilterOption : ObservableObject
{
    public MarkGroupFilterOption(MarkSymbolGroup group, bool isChecked)
    {
        Group = group;
        IsChecked = isChecked;
    }

    /// <summary>
    /// 符号组。
    /// </summary>
    public MarkSymbolGroup Group { get; }

    /// <summary>
    /// 是否在本次筛选中保留。
    /// </summary>
    [ObservableProperty]
    private bool isChecked;
}
