using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Yohuke.DanmuNeo.I18n;
using Yohuke.DanmuNeo.Services;
using Yohuke.DanmuNeo.ViewModels;
using Yohuke.DanmuNeo.Views.Components;

namespace Yohuke.DanmuNeo.Tests;

/// <summary>验证内置转发符号在标签设置中的显示和保存。</summary>
public class MarkSymbolSettingsViewTests
{
    [AvaloniaFact]
    public async Task BuiltinIsEditableAndCustomizationsSurviveSaveAndReload()
    {
        using var context = new DanmuForwardViewTestContext();
        var app = context.ViewModel;
        app.SelectedSettingsSection = app.SettingsSectionOptions.Single(option => option.Key == "marks");
        var group = Assert.Single(app.SymbolGroups.Where(item => item.IsBuiltIn));
        var view = new MarkSymbolSettingsView { DataContext = app };
        var window = new Window { Content = view, Width = 900, Height = 650 };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            var fields = view.GetVisualDescendants().OfType<TextBox>()
                .Where(box => ReferenceEquals(box.DataContext, group)).ToArray();
            Assert.Equal(5, fields.Length);
            Assert.All(fields, box =>
            {
                Assert.True(box.IsEffectivelyVisible);
                Assert.False(box.IsReadOnly);
            });
            Assert.Contains(fields, box => box.Text == "默认转发符号");
            fields.Single(box => box.Text == "默认转发符号").Text = "我的转发符号";
            foreach (var (key, value) in new[]
                     {
                         ("TranslationPrefix", "["), ("TranslationSuffix", "]"),
                         ("LyricPrefix", "♪"), ("LyricSuffix", "♫")
                     })
            {
                fields.Single(box => box.PlaceholderText == Localization.Get($"UI.MarkSymbolSettingsView.{key}")).Text = value;
            }
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("我的转发符号", group.Name);
            var delete = view.GetVisualDescendants().OfType<Button>()
                .Single(button => ReferenceEquals(button.DataContext, group) &&
                                  ReferenceEquals(button.Command, view.DeleteSymbolGroupCommand));
            Assert.False(delete.IsEnabled);
            await app.DeleteSymbolGroupAsync(group);
            Assert.Contains(group, app.SymbolGroups);
            await app.SaveAsync();
            var reloaded = Assert.Single(context.StateService.Load().Settings.MarkGroups.Where(item => item.IsBuiltIn));
            Assert.Equal("我的转发符号", reloaded.Name);
            Assert.Equal("[", reloaded.TranslateOpenMark);
            Assert.Equal("]", reloaded.TranslateCloseMark);
            Assert.Equal("♪", reloaded.LyricOpenMark);
            Assert.Equal("♫", reloaded.LyricCloseMark);
            using var restarted = new MainWindowViewModel(context.StateService,
                avatarCacheService: new FakeRoomAvatarService(), userNameService: new FakeBilibiliUserNameService());
            var restoredGroup = Assert.Single(restarted.SymbolGroups.Where(item => item.IsBuiltIn));
            Assert.Equal("我的转发符号", restoredGroup.Name);
            var content = new DanmuForwardService().CreateForwardContent(
                new() { Content = "中文正文" }, new() { MarkSymbolGroupId = restoredGroup.Id }, new(), restarted.SymbolGroups);
            Assert.Equal("[", content.Prefix);
            Assert.Equal("]", content.Suffix);
            Assert.Equal("中文正文", content.Body);
        }
        finally
        {
            window.Close();
        }
    }
}
