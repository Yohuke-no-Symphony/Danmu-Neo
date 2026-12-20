using System.Text;
using Yohuke.DanmuNeo.Models.Workspace;

namespace Yohuke.DanmuNeo.Services;

/// <summary>
/// 读写跨应用转发规则 JSON 文件，保留调用方的流所有权。
/// </summary>
public static class DanmuForwardRuleFileService
{
    /// <summary>
    /// 将可分享规则配置以 UTF-8 写入流。
    /// </summary>
    public static async Task ExportAsync(IEnumerable<DanmuForwardRuleShareEntry> rules, Stream stream)
    {
        var text = DanmuForwardRuleShareService.Serialize(rules);
        if (stream.CanSeek)
        {
            stream.Position = 0;
            stream.SetLength(0);
        }

        await using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true);
        await writer.WriteAsync(text);
    }

    /// <summary>
    /// 读取 UTF-8 文件（兼容 BOM），整批校验并限制文件大小。
    /// </summary>
    public static async Task<IReadOnlyList<DanmuForwardRuleShareEntry>> ImportAsync(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var buffer = new char[DanmuForwardRuleShareService.MAX_TEXT_LENGTH + 1];
        var length = await reader.ReadBlockAsync(buffer.AsMemory());
        return DanmuForwardRuleShareService.Deserialize(new string(buffer, 0, length));
    }
}
