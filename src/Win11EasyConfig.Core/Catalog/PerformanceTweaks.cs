using Win11EasyConfig.Core.Models;
using Win11EasyConfig.Core.Tweaks;

namespace Win11EasyConfig.Core.Catalog;

/// <summary>
/// 性能与内核类调整项（按钮分文件：一个分类一个文件）。
/// 本类只负责"描述"调整项，不含任何执行逻辑；执行统一由 TweakEngine 完成。
/// 判定原则：凡是会改变调度、缓存、预读、休眠行为的项，一律不低于 Medium。
/// </summary>
public static class PerformanceTweaks
{
    private const string Desktop = @"Control Panel\Desktop";
    private const string Mouse = @"Control Panel\Mouse";
    private const string PriorityControl = @"SYSTEM\CurrentControlSet\Control\PriorityControl";
    private const string MemoryManagement = @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management";
    private const string PrefetchParameters = @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters";
    private const string FileSystem = @"SYSTEM\CurrentControlSet\Control\FileSystem";

    public static IReadOnlyList<ITweak> All { get; } = new ITweak[]
    {
        // ---- 界面响应速度 ----------------------------------------------------
        new NumberTweak(
            "performance.menu-delay",
            TweakCategory.Performance,
            "菜单展开延迟",
            "菜单弹出前的等待毫秒数，系统默认 400。调到 0~100 可明显加快右键菜单弹出；数值过大（>1000）会显得卡顿。写入后注销或重启资源管理器生效。",
            RiskLevel.Low,
            RegScope.CurrentUser,
            Desktop,
            "MenuShowDelay",
            min: 0,
            max: 4000,
            defaultValue: 400),

        new NumberTweak(
            "performance.mouse-hover-time",
            TweakCategory.Performance,
            "鼠标悬停展开延迟",
            "鼠标停留在菜单项上自动展开子菜单的等待毫秒数，系统默认 400。调低可减少等待，过低会导致误触展开。",
            RiskLevel.Low,
            RegScope.CurrentUser,
            Mouse,
            "MouseHoverTime",
            min: 0,
            max: 4000,
            defaultValue: 400),

        // ---- 调度与预读 ------------------------------------------------------
        new ChoiceTweak(
            "performance.priority-separation",
            TweakCategory.Performance,
            "处理器调度偏好",
            "决定前台程序与后台服务的时间片分配。前台优先会让交互更跟手，但后台任务（压缩、编译、下载）会更慢。该项直接改写内核调度参数，属于 Medium 风险。",
            RiskLevel.Medium,
            RegScope.LocalMachine,
            PriorityControl,
            "Win32PrioritySeparation",
            new TweakOption("前台程序优先（26）", "26", "游戏与桌面交互最跟手"),
            new TweakOption("均衡（2）", "2", "Windows 默认，长短时间片各半"),
            new TweakOption("后台服务优先（38）", "38", "适合长期跑后台任务的工作站")).AsDword(),

        new ChoiceTweak(
            "performance.prefetcher",
            TweakCategory.Performance,
            "预读取策略",
            "Prefetcher 通过提前读入常用程序文件缩短启动时间。SSD 上收益有限，机械盘上收益明显；禁用会让常用程序首次打开变慢。需重启生效。",
            RiskLevel.Medium,
            RegScope.LocalMachine,
            PrefetchParameters,
            "EnablePrefetcher",
            new TweakOption("禁用（0）", "0", "不再预读，Prefetch 目录停止增长"),
            new TweakOption("仅应用预读（1）", "1"),
            new TweakOption("仅启动预读（2）", "2"),
            new TweakOption("全部启用（3）", "3", "系统默认")).AsDword(),

        // ---- 内存与文件系统 --------------------------------------------------
        new RegistryTweak(
            "performance.memory-compression",
            TweakCategory.Performance,
            "内存压缩",
            "让系统把冷页压缩后留在内存中，减少换页到磁盘的次数。8GB 内存机器建议保持开启；关闭后内存占用更直观，但低内存时更容易卡顿。需重启生效。",
            RiskLevel.Medium,
            RegScope.LocalMachine,
            MemoryManagement,
            "EnableMemCompression",
            onValue: "1",
            offValue: "0"),

        new RegistryTweak(
            "performance.ntfs-last-access",
            TweakCategory.Performance,
            "禁用 NTFS 最后访问时间戳",
            "每次读取文件都更新\"最后访问时间\"会带来额外写入。关闭后减少小文件密集读写的磁盘压力，代价是取证类时间信息失真。需重启生效。",
            RiskLevel.Medium,
            RegScope.LocalMachine,
            FileSystem,
            "NtfsDisableLastAccessUpdate",
            onValue: "1",
            offValue: "0"),

        // ---- 服务与电源 ------------------------------------------------------
        new CommandTweak(
            "performance.sysmain-stop",
            TweakCategory.Performance,
            "停用 SysMain（原 SuperFetch）",
            "把 SysMain 启动类型改为禁用并立即停止服务。机械盘上该服务负责预读加速，禁用后开机与常用程序启动可能变慢；SSD 上影响较小。",
            RiskLevel.Medium,
            "sc.exe",
            "config SysMain start= disabled",
            successMessage: "已把 SysMain 设为禁用（服务将在下次重启后彻底不再加载）"),

        new CommandTweak(
            "performance.hibernation-off",
            TweakCategory.Performance,
            "关闭休眠（删除 hiberfil.sys）",
            "执行 powercfg /h off：删除与物理内存等大的 hiberfil.sys，回收数 GB 磁盘空间，同时关闭快速启动与休眠。恢复需执行 powercfg /h on。",
            RiskLevel.High,
            "powercfg.exe",
            "/h off",
            successMessage: "已关闭休眠，hiberfil.sys 已释放"),
    };
}
