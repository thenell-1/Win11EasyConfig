using Win11EasyConfig.Core.Models;
using Win11EasyConfig.Core.Tweaks;

namespace Win11EasyConfig.Core.Catalog;

/// <summary>任务栏与开始菜单类调整项。全部为 HKCU，不需要提权。</summary>
public static class SystemTweaks
{
    private const string Advanced = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";

    public static IReadOnlyList<ITweak> All { get; } = new ITweak[]
    {
        new ChoiceTweak(
            "system.taskbar-align",
            TweakCategory.System,
            "任务栏对齐方式",
            "居中为 Windows 11 默认；靠左沿用 Windows 10 的操作习惯。",
            RiskLevel.Low,
            RegScope.CurrentUser,
            Advanced,
            "TaskbarAl",
            new TweakOption("居中对齐", "1"),
            new TweakOption("靠左对齐", "0")),

        new ChoiceTweak(
            "system.taskbar-combine",
            TweakCategory.System,
            "任务栏按钮合并",
            "控制同一程序的多个窗口是否合并为一个按钮。",
            RiskLevel.Low,
            RegScope.CurrentUser,
            Advanced,
            "TaskbarGlomLevel",
            new TweakOption("始终合并", "0"),
            new TweakOption("任务栏已满时合并", "1"),
            new TweakOption("从不合并", "2")),

        new RegistryTweak(
            "system.clock-seconds",
            TweakCategory.System,
            "时钟显示秒",
            "在任务栏右下角时钟中显示秒数。",
            RiskLevel.Low,
            RegScope.CurrentUser,
            Advanced,
            "ShowSecondsInSystemClock",
            onValue: "1",
            offValue: "0"),

        new RegistryTweak(
            "system.widgets-button",
            TweakCategory.System,
            "显示小组件按钮",
            "关闭后任务栏左侧不再显示天气/资讯卡片入口。",
            RiskLevel.Low,
            RegScope.CurrentUser,
            Advanced,
            "TaskbarDa",
            onValue: "1",
            offValue: "0"),

        new RegistryTweak(
            "system.chat-button",
            TweakCategory.System,
            "显示聊天按钮",
            "任务栏聊天入口（Microsoft Teams 消费者版）。",
            RiskLevel.Low,
            RegScope.CurrentUser,
            Advanced,
            "TaskbarMn",
            onValue: "1",
            offValue: "0"),

        new RegistryTweak(
            "system.taskview-button",
            TweakCategory.System,
            "显示任务视图按钮",
            "任务栏上的任务视图 / 虚拟桌面入口。",
            RiskLevel.Low,
            RegScope.CurrentUser,
            Advanced,
            "ShowTaskViewButton",
            onValue: "1",
            offValue: "0"),

        new RegistryTweak(
            "system.start-recommendations",
            TweakCategory.System,
            "开始菜单推荐项",
            "关闭后开始菜单不再显示\"建议\"区域的应用与文件推荐。",
            RiskLevel.Low,
            RegScope.CurrentUser,
            Advanced,
            "Start_IrisRecommendations",
            onValue: "1",
            offValue: "0"),

        new CommandTweak(
            "system.restart-explorer",
            TweakCategory.System,
            "重启资源管理器",
            "多数任务栏与资源管理器设置需要重启 explorer.exe 才能立即生效。",
            RiskLevel.Low,
            "taskkill.exe",
            "/f /im explorer.exe"),
    };
}
