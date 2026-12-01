namespace Win11EasyConfig.Core.Models;

/// <summary>调整项所属分类，对应左侧导航项。</summary>
public enum TweakCategory
{
    System,
    Explorer,
    Privacy,
    Performance,
    Security,
    Apps,
    Tools,
    Info,
}

/// <summary>调整项的交互形态。</summary>
public enum TweakKind
{
    /// <summary>开关：只有开/关两态。</summary>
    Toggle,

    /// <summary>多选项：下拉框。</summary>
    Choice,

    /// <summary>数值：数值框。</summary>
    Number,

    /// <summary>动作：一次性执行，无持久状态。</summary>
    Action,
}

/// <summary>风险等级。High 项在界面上必须二次确认。</summary>
public enum RiskLevel
{
    Low,
    Medium,
    High,
}

/// <summary>注册表作用域。刻意只保留两项，避免 HKU/HKCR 混用带来的写错位置。</summary>
public enum RegScope
{
    CurrentUser,
    LocalMachine,
}

/// <summary>一个下拉选项。<paramref name="Value"/> 是写入注册表的原始字符串。</summary>
public sealed record TweakOption(string Label, string Value, string? Description = null);

/// <summary>调整项的当前状态。IsOn 为 null 表示无法判定（动作项、权限不足或读取失败）。</summary>
public readonly record struct TweakState(bool? IsOn, string Display, bool IsIndeterminate = false, string? Error = null)
{
    public static TweakState On(string display = "已启用") => new(true, display);

    public static TweakState Off(string display = "未启用") => new(false, display);

    public static TweakState Unknown(string? error = null, string display = "无法读取")
        => new(null, display, true, error);
}

/// <summary>用户提交的值。Toggle 用 Flag，Choice/Number 用 Text，Action 两者皆 null。</summary>
public readonly record struct TweakValue(bool? Flag, string? Text)
{
    public static TweakValue On => new(true, null);

    public static TweakValue Off => new(false, null);

    public static TweakValue Of(string text) => new(null, text);

    public static TweakValue None => new(null, null);
}

/// <summary>一次应用的结果。</summary>
public sealed record ApplyResult(bool Success, string Message, bool Verified = false)
{
    public static ApplyResult Ok(string message = "已应用") => new(true, message);

    public static ApplyResult Fail(string message) => new(false, message);
}

/// <summary>可快照的注册表目标，用于写入前留存原值。</summary>
public sealed record RegistryTarget(RegScope Scope, string KeyPath, string ValueName);
