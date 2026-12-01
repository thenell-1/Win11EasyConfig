using Win11EasyConfig.Core.Models;
using Win11EasyConfig.Core.Tweaks;

namespace Win11EasyConfig.Core.Catalog;

/// <summary>
/// 工具集类调整项（按钮分文件：一个分类一个文件）。
/// 本分类全部是"一次性动作"：无持久状态、不回读、失败时以退出码与输出前 300 字符作为错误信息。
/// 约定：凡是会改动网络栈、引导层、磁盘结构的命令，一律标 High。
/// </summary>
public static class ToolsTweaks
{
    public static IReadOnlyList<ITweak> All { get; } = new ITweak[]
    {
        // ---- 常用系统面板跳转 ------------------------------------------------
        new CommandTweak(
            "tools.open-windows-update",
            TweakCategory.Tools,
            "打开 Windows 更新",
            "跳转 ms-settings:windowsupdate。检查更新、暂停更新、查看更新历史都在该页面完成。",
            RiskLevel.Low,
            "cmd.exe",
            "/c start \"\" ms-settings:windowsupdate",
            successMessage: "已打开 Windows 更新页面"),

        new CommandTweak(
            "tools.open-storage-sense",
            TweakCategory.Tools,
            "打开存储感知",
            "跳转 ms-settings:storagesense。可配置自动清理临时文件、回收站与下载目录的保留天数。",
            RiskLevel.Low,
            "cmd.exe",
            "/c start \"\" ms-settings:storagesense",
            successMessage: "已打开存储感知设置"),

        new CommandTweak(
            "tools.open-device-manager",
            TweakCategory.Tools,
            "打开设备管理器",
            "启动 devmgmt.msc，用于排查驱动异常（黄色感叹号）、禁用设备、回滚驱动。",
            RiskLevel.Low,
            "devmgmt.msc",
            "",
            successMessage: "已打开设备管理器"),

        // ---- 系统映像与文件完整性 --------------------------------------------
        new CommandTweak(
            "tools.dism-checkhealth",
            TweakCategory.Tools,
            "检查系统映像健康",
            "执行 DISM /Online /Cleanup-Image /CheckHealth：只读取组件存储状态，不修改任何文件，通常 10~30 秒完成。若报告可修复损坏，再执行 ScanHealth 与 RestoreHealth。",
            RiskLevel.Low,
            "dism.exe",
            "/Online /Cleanup-Image /CheckHealth",
            successMessage: "组件存储检查完成（详细结论见输出）"),

        new CommandTweak(
            "tools.sfc-verifyonly",
            TweakCategory.Tools,
            "校验系统文件完整性",
            "执行 sfc /verifyonly：只校验受保护的系统文件哈希，不自动修复。完整校验在机械盘或低配机器上可能超过 90 秒，超时会返回退出码 -1，属预期行为，可改用命令提示符手动执行。",
            RiskLevel.Medium,
            "sfc.exe",
            "/verifyonly",
            successMessage: "系统文件校验完成（详细结论见输出）"),

        // ---- 网络与磁盘 ------------------------------------------------------
        new CommandTweak(
            "tools.winsock-reset",
            TweakCategory.Tools,
            "重置 Winsock 目录",
            "执行 netsh winsock reset：清空 Winsock 目录并恢复默认 LSP 链。用于代理软件卸载后无法上网、DNS 解析异常等问题；执行后必须重启，否则网络可能暂时不可用。",
            RiskLevel.High,
            "netsh.exe",
            "winsock reset",
            successMessage: "Winsock 已重置，请重启电脑后生效"),

        new CommandTweak(
            "tools.disk-cleanup",
            TweakCategory.Tools,
            "打开磁盘清理",
            "启动 cleanmgr 并指定系统盘：先扫描可清理项，由用户在界面上勾选后才执行删除，本工具不会代替用户确认删除。",
            RiskLevel.Low,
            "cleanmgr.exe",
            "/d C:",
            successMessage: "已启动磁盘清理扫描"),

        new CommandTweak(
            "tools.battery-report",
            TweakCategory.Tools,
            "生成电池健康报告",
            "执行 powercfg /batteryreport，HTML 报告输出到当前用户临时目录下的 battery-report.html。报告含设计容量、实际满充容量与近三日耗电曲线，用于判断电池衰减。",
            RiskLevel.Low,
            "cmd.exe",
            "/c powercfg /batteryreport /output \"%TEMP%\\battery-report.html\"",
            successMessage: "报告已生成：%TEMP%\\battery-report.html"),

        new CommandTweak(
            "tools.winget-upgrade",
            TweakCategory.Tools,
            "升级全部 winget 应用",
            "执行 winget upgrade --all --silent：按清单批量升级已安装的第三方应用。静默升级可能跳过需要交互的安装器；首次执行需接受源协议，耗时会超过 90 秒的机器请改用命令行。",
            RiskLevel.Medium,
            "winget.exe",
            "upgrade --all --silent --accept-source-agreements --accept-package-agreements",
            successMessage: "已提交批量升级任务"),
    };
}
