using Win11EasyConfig.Core.Models;
using Win11EasyConfig.Core.Tweaks;

namespace Win11EasyConfig.Core.Catalog;

/// <summary>
/// 应用管理类调整项（按钮分文件：一个分类一个文件）。
/// 本分类的操作对象是"应用与系统组件"，而不是系统策略：
/// 注册表类用于关闭组件的集成入口，命令类用于调用 winget / ms-settings 完成安装、卸载与跳转。
/// </summary>
public static class AppTweaks
{
    private const string CopilotPolicy = @"Software\Policies\Microsoft\Windows\WindowsCopilot";
    private const string GameDvr = @"Software\Microsoft\Windows\CurrentVersion\GameDVR";
    private const string GameBar = @"Software\Microsoft\GameBar";
    private const string StorePolicy = @"SOFTWARE\Policies\Microsoft\WindowsStore";
    private const string AppPrivacyPolicy = @"SOFTWARE\Policies\Microsoft\Windows\AppPrivacy";
    private const string Communications = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Communications";

    public static IReadOnlyList<ITweak> All { get; } = new ITweak[]
    {
        // ---- 系统内置体验组件 ------------------------------------------------
        new RegistryTweak(
            "apps.copilot",
            TweakCategory.Apps,
            "禁用 Windows Copilot",
            "通过用户策略键关闭任务栏 Copilot 入口。企业版可用组策略强制覆盖此键；家庭版写入后注销生效。",
            RiskLevel.Medium,
            RegScope.CurrentUser,
            CopilotPolicy,
            "TurnOffWindowsCopilot",
            onValue: "1",
            offValue: "0"),

        new RegistryTweak(
            "apps.teams-auto-install",
            TweakCategory.Apps,
            "禁止聊天组件自动安装",
            "阻止系统在登录后自动拉取 Microsoft Teams（消费者版）并添加聊天入口。已有安装不受影响。",
            RiskLevel.Low,
            RegScope.LocalMachine,
            Communications,
            "ConfigureChatAutoInstall",
            onValue: "0",
            offValue: "1"),

        // ---- 游戏相关 --------------------------------------------------------
        new RegistryTweak(
            "apps.game-dvr",
            TweakCategory.Apps,
            "后台录制（Game DVR）",
            "关闭 Xbox Game Bar 的后台录制。开启时即使不录制也会常驻占用一部分 GPU 与磁盘写入，竞技类游戏建议关闭。",
            RiskLevel.Low,
            RegScope.CurrentUser,
            GameDvr,
            "AppCaptureEnabled",
            onValue: "1",
            offValue: "0"),

        new RegistryTweak(
            "apps.game-mode",
            TweakCategory.Apps,
            "游戏模式",
            "游戏模式下系统会抑制后台更新与通知，把 CPU/GPU 资源优先给前台游戏。少数老游戏与录屏软件在开启后会出现掉帧。",
            RiskLevel.Low,
            RegScope.CurrentUser,
            GameBar,
            "AutoGameModeEnabled",
            onValue: "1",
            offValue: "0"),

        // ---- 商店与后台 ------------------------------------------------------
        new RegistryTweak(
            "apps.store-auto-update",
            TweakCategory.Apps,
            "商店应用自动更新",
            "AutoDownload：4 允许自动下载更新，2 关闭。关闭后仍需手动在商店点\"获取更新\"，可避免带宽被突发占用。",
            RiskLevel.Low,
            RegScope.LocalMachine,
            StorePolicy,
            "AutoDownload",
            onValue: "4",
            offValue: "2"),

        new ChoiceTweak(
            "apps.background-apps",
            TweakCategory.Apps,
            "UWP 后台运行权限",
            "LetAppsRunInBackground：1 允许、2 强制拒绝、0 由用户决定。强制拒绝后邮件、日历、微信等依赖后台唤醒的应用将收不到实时通知。",
            RiskLevel.Medium,
            RegScope.LocalMachine,
            AppPrivacyPolicy,
            "LetAppsRunInBackground",
            new TweakOption("由用户决定（0）", "0", "系统默认"),
            new TweakOption("允许后台（1）", "1"),
            new TweakOption("拒绝后台（2）", "2", "所有 UWP 应用均不得后台运行")).AsDword(),

        // ---- 一键动作 --------------------------------------------------------
        new CommandTweak(
            "apps.uninstall-onedrive",
            TweakCategory.Apps,
            "卸载 OneDrive 客户端",
            "执行 winget 卸载 Microsoft.OneDrive。卸载不会删除云端文件，但本机已同步的文件夹会保留为普通目录；重新安装需从官网下载。",
            RiskLevel.High,
            "winget.exe",
            "uninstall Microsoft.OneDrive --silent --accept-source-agreements",
            successMessage: "已提交 OneDrive 卸载请求"),

        new CommandTweak(
            "apps.open-installed",
            TweakCategory.Apps,
            "打开\"已安装的应用\"",
            "跳转到系统设置的应用列表（ms-settings:appsfeatures），用于手动卸载、修改或移动应用。",
            RiskLevel.Low,
            "cmd.exe",
            "/c start \"\" ms-settings:appsfeatures",
            successMessage: "已打开已安装应用列表"),
    };
}
