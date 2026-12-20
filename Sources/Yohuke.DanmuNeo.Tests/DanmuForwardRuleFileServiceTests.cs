using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Yohuke.DanmuNeo.Models.Workspace;
using Yohuke.DanmuNeo.Services;

namespace Yohuke.DanmuNeo.Tests;

/// <summary>
/// 验证跨应用规则文件的往返保存、覆盖、编码和无效文件处理。
/// </summary>
public class DanmuForwardRuleFileServiceTests
{
    /// <summary>文件房间号与运行时使用相同的正 long 范围。</summary>
    [Theory]
    [InlineData("1", true)]
    [InlineData("9223372036854775807", true)]
    [InlineData("9223372036854775808", false)]
    [InlineData("18446744073709551615", false)]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    public void RoomIdsUsePositiveLongRange(string roomId, bool valid)
    {
        DanmuForwardRuleShareEntry[] entries = [new() { SourceRoomId = roomId, SenderUid = "42" }];
        var json = JsonSerializer.Serialize(new DanmuForwardRuleFilePackage { Rules = entries });
        if (valid)
        {
            Assert.Equal(roomId, Assert.Single(DanmuForwardRuleShareService.Deserialize(json)).SourceRoomId);
            Assert.NotEmpty(DanmuForwardRuleShareService.Serialize(entries));
        }
        else
        {
            Assert.Throws<InvalidDataException>(() => DanmuForwardRuleShareService.Deserialize(json));
            Assert.Throws<InvalidDataException>(() => DanmuForwardRuleShareService.Serialize(entries));
        }
    }

    /// <summary>文件与剪贴板各自校验格式标识，不能混用。</summary>
    [Fact]
    public void FileAndClipboardFormatsAreDistinct()
    {
        var file = DanmuForwardRuleShareService.Serialize([new() { SourceRoomId = "100", SenderUid = "42" }]);
        var clipboard = DanmuForwardRuleClipboardService.Serialize([new() { SenderUid = "42" }]);
        using var document = JsonDocument.Parse(clipboard);
        Assert.Equal("Yohuke.DanmuNeo.ForwardRules.ClipBoardFormat",
            document.RootElement.GetProperty("Format").GetString());
        Assert.Throws<InvalidDataException>(() => DanmuForwardRuleShareService.Deserialize(clipboard));
        Assert.Throws<InvalidDataException>(() => DanmuForwardRuleClipboardService.Deserialize(file));
    }

    /// <summary>缺少、无效或不受支持的文件头与规则列表必须拒绝。</summary>
    [Theory]
    [InlineData("Format", null)]
    [InlineData("Format", "\"other\"")]
    [InlineData("Format", "\"Yohuke.DanmuNeo.ForwardRules\"")]
    [InlineData("Format", "\"Yohuke.DanmuNeo.ForwardRules.ClipBoardFormat\"")]
    [InlineData("Version", null)]
    [InlineData("Version", "2")]
    [InlineData("Version", "\"1\"")]
    [InlineData("Rules", null)]
    [InlineData("Rules", "null")]
    [InlineData("Rules", "[]")]
    public void ImportRejectsInvalidPackageFields(string field, string? value)
    {
        var package = JsonNode.Parse(DanmuForwardRuleShareService.Serialize([new() { SourceRoomId = "100" }]))!.AsObject();
        if (value is null)
        {
            package.Remove(field);
        }
        else
        {
            package[field] = JsonNode.Parse(value);
        }

        Assert.Throws<InvalidDataException>(() => DanmuForwardRuleShareService.Deserialize(package.ToJsonString()));
    }

    /// <summary>
    /// 导出覆盖已有文件，不留下尾部数据，文件内容仅包含可分享配置。
    /// </summary>
    [Fact]
    public async Task FileRoundTripUsesPortableFormatAndTruncatesPreviousContents()
    {
        var path = Path.Combine(Path.GetTempPath(), $"forward-rules-{Guid.NewGuid():N}.json");
        var rules = new[]
        {
            new DanmuForwardRuleShareEntry
            {
                SourceRoomId = "100", SenderUid = "42", ContentPattern = "^【中文🎵.*】$"
            },
            new DanmuForwardRuleShareEntry { SourceRoomId = "101", SenderUid = "84", ContentPattern = "^翻译.*$" }
        };

        try
        {
            await File.WriteAllTextAsync(path, new string('x', 10000));
            await using (var output = File.OpenWrite(path))
            {
                await DanmuForwardRuleFileService.ExportAsync(rules, output);
                Assert.True(output.CanWrite);
            }

            Assert.Equal(DanmuForwardRuleShareService.Serialize(rules), await File.ReadAllTextAsync(path));
            await using var input = File.OpenRead(path);
            var imported = await DanmuForwardRuleFileService.ImportAsync(input);
            Assert.True(input.CanRead);
            Assert.Equal(DanmuForwardRuleShareService.Serialize(rules),
                DanmuForwardRuleShareService.Serialize(imported));
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>
    /// 手动保存的 UTF-8 BOM 文件也能导入。
    /// </summary>
    [Fact]
    public async Task ImportAcceptsPortableJsonWithUtf8Bom()
    {
        var text = DanmuForwardRuleShareService.Serialize([new() { SourceRoomId = "100", ContentPattern = "中文.*" }]);
        await using var stream = new MemoryStream([.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(text)]);
        var rules = await DanmuForwardRuleFileService.ImportAsync(stream);
        Assert.Equal("中文.*", Assert.Single(rules).ContentPattern);
    }

    /// <summary>
    /// 无效和过大的文件整批拒绝。
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{\"Format\":\"other\",\"Version\":1,\"Rules\":[]}")]
    [InlineData("{\"Format\": \"Yohuke.DanmuNeo.ForwardRules.FileFormat\", \"Version\": 1, \"Rules\": [{\"SourceRoomId\": \"0\", \"SenderUid\": \"\", \"ContentPattern\": \".*\"}]}")]
    [InlineData("{\"Format\": \"Yohuke.DanmuNeo.ForwardRules.FileFormat\", \"Version\": 1, \"Rules\": [{\"SourceRoomId\": \"100\"}]}")]
    [InlineData("{\"Format\": \"Yohuke.DanmuNeo.ForwardRules.FileFormat\", \"Version\": 1, \"Rules\": [{\"SourceRoomId\": \"100\", \"SenderUid\": \"42\", \"ContentPattern\": \".*\", \"AccountOverrideId\": \"local\"}]}")]
    [InlineData(null)]
    public async Task ImportRejectsInvalidOrOversizedFiles(string? text)
    {
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text ?? new string(' ', 1024 * 1024 + 1)));
        await Assert.ThrowsAsync<InvalidDataException>(() => DanmuForwardRuleFileService.ImportAsync(stream));
    }
}
