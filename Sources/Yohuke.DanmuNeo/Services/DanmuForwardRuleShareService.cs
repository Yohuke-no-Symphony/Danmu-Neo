using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Yohuke.DanmuNeo.I18n;
using Yohuke.DanmuNeo.Models.Workspace;

namespace Yohuke.DanmuNeo.Services;

/// <summary>转换与校验仅含房间号、发送人 UID、正则表达式的规则文件。</summary>
public static class DanmuForwardRuleShareService
{
    internal const int MAX_TEXT_LENGTH = 1024 * 1024;

    private static readonly JsonSerializerOptions OPTIONS = new()
    {
        WriteIndented = true,
        MaxDepth = 8,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    /// <summary>生成带格式标识与版本的跨应用规则 JSON 配置包。</summary>
    public static string Serialize(IEnumerable<DanmuForwardRuleShareEntry> rules)
    {
        var entries = rules.Take(1001).ToArray();
        Validate(entries);
        var text = JsonSerializer.Serialize(new DanmuForwardRuleFilePackage { Rules = entries }, OPTIONS);
        CheckLength(text);
        return text;
    }

    /// <summary>整批校验规则文件，任何条目无效时拒绝整个文件。</summary>
    public static IReadOnlyList<DanmuForwardRuleShareEntry> Deserialize(string text)
    {
        CheckLength(text);
        try
        {
            var package = JsonSerializer.Deserialize<DanmuForwardRuleFilePackage>(text, OPTIONS);
            if (package is null || package.Format != DanmuForwardRuleFilePackage.FORMAT ||
                package.Version != DanmuForwardRuleFilePackage.CURRENT_VERSION)
            {
                throw InvalidFile();
            }

            Validate(package.Rules);
            return package.Rules;
        }
        catch (JsonException exception)
        {
            throw InvalidFile(exception);
        }
    }

    private static void CheckLength(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > MAX_TEXT_LENGTH)
        {
            throw InvalidFile();
        }
    }

    private static void Validate(DanmuForwardRuleShareEntry[]? entries)
    {
        if (entries is null || entries.Length is 0 or > 1000 || entries.Any(entry => entry is null ||
                !long.TryParse(entry.SourceRoomId, NumberStyles.None, CultureInfo.InvariantCulture, out var roomId) ||
                roomId == 0 || entry.SenderUid is null || entry.ContentPattern is null))
        {
            throw InvalidFile();
        }
    }

    private static InvalidDataException InvalidFile(Exception? inner = null)
    {
        return LocalizedExceptionText.Create("Services.ForwardRuleFile.InvalidFile",
            message => new InvalidDataException(message, inner));
    }
}
