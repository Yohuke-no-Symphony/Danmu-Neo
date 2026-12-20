using System.Text.Json.Serialization;

namespace Yohuke.DanmuNeo.Models.Workspace;

/// <summary>跨应用转发规则文件的格式标识、版本与规则列表。</summary>
public sealed class DanmuForwardRuleFilePackage
{
    /// <summary>文件格式标识。</summary>
    public const string FORMAT = "Yohuke.DanmuNeo.ForwardRules.FileFormat";

    /// <summary>当前文件格式版本。</summary>
    public const int CURRENT_VERSION = 1;

    /// <summary>文件格式标识，读取时必须提供。</summary>
    [JsonRequired]
    public string Format { get; set; } = FORMAT;

    /// <summary>文件格式版本，读取时必须提供。</summary>
    [JsonRequired]
    public int Version { get; set; } = CURRENT_VERSION;

    /// <summary>按导出顺序排列的规则配置。</summary>
    [JsonRequired]
    public DanmuForwardRuleShareEntry[] Rules { get; set; } = [];
}
