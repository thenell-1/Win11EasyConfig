using Win11EasyConfig.Core.Models;
using Win11EasyConfig.Core.Tweaks;

namespace Win11EasyConfig.Core.Catalog;

/// <summary>
/// 目录总装配。刻意使用静态数组 + 显式注册，避免 Assembly.GetTypes() 反射扫描——
/// 在 Native AOT 裁剪后，反射扫描会因类型被移除而返回空集。
///
/// 按钮分类分文件规范：每个 <see cref="TweakCategory"/> 对应 Catalog 目录下的一个
/// XxxTweaks.cs 文件，文件内只有一个静态类，暴露 <c>All</c> 列表。
/// 新增分类时只需两步：新建文件 + 在下方 Concat 链上补一行。
/// </summary>
public static class CatalogRegistry
{
    /// <summary>全部调整项。顺序即界面内同类别的展示顺序。</summary>
    public static IReadOnlyList<ITweak> All { get; } = SystemTweaks.All
        .Concat(ExplorerTweaks.All)
        .Concat(PrivacyTweaks.All)
        .Concat(PerformanceTweaks.All)
        .Concat(SecurityTweaks.All)
        .Concat(AppTweaks.All)
        .Concat(ToolsTweaks.All)
        .Concat(InfoTweaks.All)
        .ToArray();

    /// <summary>按界面显示顺序返回存在调整项的分类。</summary>
    public static IReadOnlyList<TweakCategory> Categories { get; } = new[]
    {
        TweakCategory.System,
        TweakCategory.Explorer,
        TweakCategory.Privacy,
        TweakCategory.Performance,
        TweakCategory.Security,
        TweakCategory.Apps,
        TweakCategory.Tools,
        TweakCategory.Info,
    }.Where(category => All.Any(tweak => tweak.Category == category)).ToArray();

    public static IReadOnlyList<ITweak> InCategory(TweakCategory category)
        => All.Where(tweak => tweak.Category == category).ToArray();

    public static string DisplayName(TweakCategory category) => category switch
    {
        TweakCategory.System => "系统与任务栏",
        TweakCategory.Explorer => "文件资源管理器",
        TweakCategory.Privacy => "隐私与数据",
        TweakCategory.Performance => "性能与内核",
        TweakCategory.Security => "安全组件",
        TweakCategory.Apps => "应用管理",
        TweakCategory.Tools => "工具集",
        _ => "系统信息",
    };
}
