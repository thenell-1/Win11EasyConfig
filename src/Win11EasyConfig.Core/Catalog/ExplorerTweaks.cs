using Win11EasyConfig.Core.Models;
using Win11EasyConfig.Core.Tweaks;

namespace Win11EasyConfig.Core.Catalog;

/// <summary>文件资源管理器类调整项。</summary>
public static class ExplorerTweaks
{
    private const string Advanced = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";

    public static IReadOnlyList<ITweak> All { get; } = new ITweak[]
    {
        new RegistryTweak(
            "explorer.file-ext",
            TweakCategory.Explorer,
            "显示文件扩展名",
            "显示已知文件类型的扩展名（如 .txt、.exe），避免伪装文件误点。",
            RiskLevel.Low,
            RegScope.CurrentUser,
            Advanced,
            "HideFileExt",
            onValue: "0",
            offValue: "1"),

        new RegistryTweak(
            "explorer.hidden-files",
            TweakCategory.Explorer,
            "显示隐藏文件",
            "显示属性为\"隐藏\"的文件与文件夹。",
            RiskLevel.Low,
            RegScope.CurrentUser,
            Advanced,
            "Hidden",
            onValue: "1",
            offValue: "2"),

        new RegistryTweak(
            "explorer.system-files",
            TweakCategory.Explorer,
            "显示受保护的系统文件",
            "同时需开启\"显示隐藏文件\"。误删系统文件可能导致系统异常。",
            RiskLevel.Medium,
            RegScope.CurrentUser,
            Advanced,
            "ShowSuperHidden",
            onValue: "1",
            offValue: "0"),

        new RegistryTweak(
            "explorer.full-path",
            TweakCategory.Explorer,
            "标题栏显示完整路径",
            "资源管理器标题栏显示目录的完整路径而非仅文件夹名。",
            RiskLevel.Low,
            RegScope.CurrentUser,
            Advanced,
            "FullPath",
            onValue: "1",
            offValue: "0"),

        new RegistryTweak(
            "explorer.thumbnails",
            TweakCategory.Explorer,
            "显示缩略图",
            "关闭后仅显示图标，可提升大目录的打开速度。",
            RiskLevel.Low,
            RegScope.CurrentUser,
            Advanced,
            "IconsOnly",
            onValue: "0",
            offValue: "1"),

        new RegistryTweak(
            "explorer.recent-files",
            TweakCategory.Explorer,
            "记录最近使用的文件",
            "关闭后\"快速访问\"不再记录最近打开的文件。",
            RiskLevel.Low,
            RegScope.CurrentUser,
            Advanced,
            "Start_TrackDocs",
            onValue: "1",
            offValue: "0"),

        new RegistryTweak(
            "explorer.frequent-folders",
            TweakCategory.Explorer,
            "记录常用文件夹",
            "关闭后\"快速访问\"不再显示高频使用的目录。",
            RiskLevel.Low,
            RegScope.CurrentUser,
            Advanced,
            "Start_TrackProgs",
            onValue: "1",
            offValue: "0"),

        new RegistryTweak(
            "explorer.launch-to-this-pc",
            TweakCategory.Explorer,
            "打开位置为此电脑",
            "资源管理器默认打开\"此电脑\"而非\"主文件夹/快速访问\"。",
            RiskLevel.Low,
            RegScope.CurrentUser,
            Advanced,
            "LaunchTo",
            onValue: "1",
            offValue: "2"),

        new RegistryTweak(
            "explorer.onedrive-policy",
            TweakCategory.Explorer,
            "禁用 OneDrive 集成",
            "通过策略键关闭 OneDrive 在资源管理器中的集成入口。企业策略环境下可能被覆盖。",
            RiskLevel.Medium,
            RegScope.LocalMachine,
            @"SOFTWARE\Policies\Microsoft\Windows\OneDrive",
            "DisableFileSyncNGSC",
            onValue: "1",
            offValue: "0"),

        new CommandTweak(
            "explorer.refresh-icons",
            TweakCategory.Explorer,
            "重建图标缓存",
            "图标显示异常或白块时执行：结束后资源管理器会短暂重启。",
            RiskLevel.Medium,
            "ie4uinit.exe",
            "-show"),
    };
}
