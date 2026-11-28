using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Yohuke.DanmuNeo.Views;
using Yohuke.DanmuNeo.Views.Components;
using Yohuke.DanmuNeo.Windowing;

namespace Yohuke.DanmuNeo.Tests;

/// <summary>
/// 验证工作台设置的统一关闭入口和保存结果。
/// </summary>
public class WorkbenchSettingsCloseTests
{
    /// <summary>旧设置默认在底部刷新，切换复选框后通过关闭入口保存。</summary>
    [AvaloniaFact]
    public async Task ClosingSettingsPersistsNewestFeedFirst()
    {
        using var context = new WorkspaceSidebarTestContext(240);
        File.WriteAllText(context.StateService.SettingsFilePath, """{"SidebarWidth":240}""");
        Assert.False(context.StateService.Load().Settings.NewestFeedFirst);
        var main = new MainWindow { DataContext = context.ViewModel };

        try
        {
            main.Show();
            await main.Initialization;
            var workbench = Assert.IsType<WorkbenchSession>(main.Workbench);
            workbench.MenuCatalog.SettingsCommand.Execute(null);
            var settings = Assert.IsAssignableFrom<Window>(workbench.Windows.FindAuxiliary("settings"));
            var view = Assert.Single(settings.GetVisualDescendants().OfType<SettingsDialogView>());
            var toggle = Assert.Single(settings.GetVisualDescendants().OfType<CheckBox>(),
                checkBox => checkBox.Name == "NewestFeedFirstCheckBox");
            Assert.Equal(false, toggle.IsChecked);

            toggle.SetCurrentValue(CheckBox.IsCheckedProperty, true);
            Assert.True(context.ViewModel.IsNewestFeedFirst);
            var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            settings.Closed += (_, _) => closed.TrySetResult();
            view.CloseSettingsCommand.Execute(null);
            await closed.Task.WaitAsync(TimeSpan.FromSeconds(5));

            Assert.True(context.StateService.Load().Settings.NewestFeedFirst);
        }
        finally
        {
            await main.CloseWorkbenchAsync();
        }
    }

    /// <summary>
    /// 页面按钮和原生关闭保存失败时保留设置及录制清理结果，恢复存储后可再次关闭。
    /// </summary>
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SaveFailureKeepsSettingsOpenAndCanRetry(bool closeFromPage)
    {
        using var context = new WorkspaceSidebarTestContext(240);
        var main = new MainWindow { DataContext = context.ViewModel };
        var settingsPath = context.StateService.SettingsFilePath;

        try
        {
            main.Show();
            await main.Initialization;
            var workbench = Assert.IsType<WorkbenchSession>(main.Workbench);
            workbench.MenuCatalog.SettingsCommand.Execute(null);
            var settings = Assert.IsAssignableFrom<Window>(workbench.Windows.FindAuxiliary("settings"));
            var view = Assert.Single(settings.GetVisualDescendants().OfType<SettingsDialogView>());
            var recording = context.ViewModel.ShortcutBindingGroups.SelectMany(group => group.Bindings).First();
            context.ViewModel.BeginRecordShortcut(recording);
            File.Delete(settingsPath);
            Directory.CreateDirectory(settingsPath);

            if (closeFromPage)
            {
                view.CloseSettingsCommand.Execute(null);
            }
            else
            {
                settings.Close();
            }

            var deadline = DateTime.UtcNow.AddSeconds(5);

            while (!settings.Title!.StartsWith("保存失败：", StringComparison.Ordinal) && DateTime.UtcNow < deadline)
            {
                await Task.Delay(10);
                Dispatcher.UIThread.RunJobs();
            }

            Assert.StartsWith("保存失败：", settings.Title);
            Assert.True(settings.IsVisible);
            Assert.True(view.IsEnabled);
            Assert.True(context.ViewModel.IsSettingsOpen);
            Assert.False(context.ViewModel.IsRecordingShortcut);
            Assert.True(workbench.Windows.IsModal);
            Directory.Delete(settingsPath);
            var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            settings.Closed += (_, _) => closed.TrySetResult();
            view.CloseSettingsCommand.Execute(null);
            await closed.Task.WaitAsync(TimeSpan.FromSeconds(5));

            Assert.False(context.ViewModel.IsSettingsOpen);
            Assert.False(workbench.Windows.IsModal);
            Assert.True(File.Exists(settingsPath));
        }
        finally
        {
            if (Directory.Exists(settingsPath))
            {
                Directory.Delete(settingsPath);
            }

            await main.CloseWorkbenchAsync();
        }
    }
}
