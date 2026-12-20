using Yohuke.DanmuNeo.Models.State;
using Yohuke.DanmuNeo.Services;

namespace Yohuke.DanmuNeo.Tests;

public class MarkSymbolServiceTests
{
    [Fact]
    public void NormalizeCreatesDefaultGroupFromLegacyMarks()
    {
        var settings = new AppSettings
        {
            TranslateOpenMark = "「",
            TranslateCloseMark = "」",
            LyricOpenMark = "♪",
            LyricCloseMark = "♪"
        };

        MarkSymbolService.Normalize(settings);

        Assert.Equal(2, settings.MarkGroups.Count);
        Assert.Equal("「", settings.MarkGroups[0].TranslateOpenMark);
        Assert.Equal("♪", settings.MarkGroups[0].LyricOpenMark);
    }

    [Fact]
    public void NormalizeAddsBuiltinOnceAndPreservesSelectionAndCustomizations()
    {
        var settings = new AppSettings { MarkGroups = [new() { Id = "existing", Name = "自定义" }] };
        MarkSymbolService.Normalize(settings);
        var builtin = Assert.Single(settings.MarkGroups.Where(group => group.IsBuiltIn));
        builtin.TranslateOpenMark = "[";
        builtin.TranslateCloseMark = "]";
        builtin.Name = "changed";
        builtin.LyricOpenMark = "♪";
        builtin.LyricCloseMark = "♫";
        MarkSymbolService.Normalize(settings);
        Assert.Equal(2, settings.MarkGroups.Count);
        Assert.Same(builtin, settings.MarkGroups[1]);
        Assert.Equal("existing", new MarkSymbolService().Resolve(settings, null).Id);
        Assert.Equal("changed", builtin.Name);
        Assert.Equal("[", builtin.TranslateOpenMark);
        Assert.Equal("]", builtin.TranslateCloseMark);
        Assert.Equal("♪", builtin.LyricOpenMark);
        Assert.Equal("♫", builtin.LyricCloseMark);
    }

    [Fact]
    public void ResolveUsesWorkspaceSelectedGroup()
    {
        var settings = new AppSettings
        {
            MarkGroups =
            [
                new()
                {
                    Id = "default",
                    Name = "默认"
                },
                new()
                {
                    Id = "live",
                    Name = "节目",
                    TranslateOpenMark = "【TL:"
                }
            ]
        };
        var workspace = new WorkspaceState
        {
            SelectedMarkGroupId = "live"
        };
        var service = new MarkSymbolService();

        var group = service.Resolve(settings, workspace);

        Assert.Equal("节目", group.Name);
        Assert.Equal("【TL:", group.TranslateOpenMark);
    }
}
