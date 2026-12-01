using System.Globalization;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using Win11EasyConfig.Core.Abstractions;
using Win11EasyConfig.Core.Models;
using Win11EasyConfig.Core.Tweaks;

namespace Win11EasyConfig.Core.Catalog;

/// <summary>
/// 系统信息类（按钮分文件：一个分类一个文件）。
/// 全部为只读项：点击只做采集与回显，不写注册表、不改系统状态，因此统一 Low 风险。
/// 采集实现刻意只用注册表、环境变量与已声明的 Win32 API，避免依赖 WMI（AOT 裁剪后 WMI 查询器不可靠）。
/// </summary>
public static class InfoTweaks
{
    private const string CurrentVersion = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";

    public static IReadOnlyList<ITweak> All { get; } = new ITweak[]
    {
        new InfoTweak(
            "info.os",
            TweakCategory.Info,
            "操作系统版本",
            "读取注册表 CurrentVersion 分支：产品名、显示版本、内部版本、UBR 补丁号与版本类型。判断能否使用某项功能时，UBR 号比主版本号更有参考价值。",
            (context, _) => Task.FromResult(BuildOsInfo(context))),

        new InfoTweak(
            "info.cpu-memory",
            TweakCategory.Info,
            "处理器与内存",
            "读取 PROCESSOR_IDENTIFIER 环境变量、逻辑处理器数量，并通过 GlobalMemoryStatusEx 查询物理内存总量与当前可用量。",
            (_, _) => Task.FromResult(BuildCpuMemoryInfo())),

        new InfoTweak(
            "info.disks",
            TweakCategory.Info,
            "磁盘与剩余空间",
            "枚举所有已就绪的驱动器，显示文件系统、总容量与可用空间。低于 10% 可用空间的盘会标注告警，因为系统更新与临时文件写入需要余量。",
            (_, _) => Task.FromResult(BuildDiskInfo())),

        new InfoTweak(
            "info.runtime",
            TweakCategory.Info,
            "运行时与进程架构",
            "显示 .NET 运行时版本、进程位数、操作系统架构与程序所在目录。排查\"缺少运行库\"或\"装错架构\"时先看这一项。",
            (_, _) => Task.FromResult(BuildRuntimeInfo())),

        new InfoTweak(
            "info.host",
            TweakCategory.Info,
            "主机与账户",
            "显示计算机名、登录用户、用户域、系统目录与当前会话时间，用于远程协助时确认操作对象。",
            (_, _) => Task.FromResult(BuildHostInfo())),

        new InfoTweak(
            "info.network",
            TweakCategory.Info,
            "网络适配器与地址",
            "列出处于 Up 状态的物理/虚拟网卡及其 IPv4 地址、网关与 DNS。排查\"能上内网不能上外网\"时先确认默认网关是否为空。",
            (_, _) => Task.FromResult(BuildNetworkInfo())),

        new InfoTweak(
            "info.uptime",
            TweakCategory.Info,
            "开机时长",
            "通过 Environment.TickCount64 计算本次开机已运行时长。长时间不重启会让待处理的更新与驱动安装一直挂起，是很多\"越用越慢\"的根因。",
            (_, _) => Task.FromResult(BuildUptimeInfo())),
    };

    private static string BuildOsInfo(TweakContext context)
    {
        string Read(string name) => context.Registry.ReadString(RegScope.LocalMachine, CurrentVersion, name) ?? "未知";

        var builder = new StringBuilder();
        builder.AppendLine("产品名称：" + Read("ProductName"));
        builder.AppendLine("显示版本：" + Read("DisplayVersion"));
        builder.AppendLine("内部版本：" + Read("CurrentBuildNumber") + "." + Read("UBR"));
        builder.AppendLine("版本类型：" + Read("EditionID"));
        builder.AppendLine("安装类型：" + Read("InstallationType"));
        builder.AppendLine("注册所有者：" + Read("RegisteredOwner"));
        return builder.ToString().TrimEnd();
    }

    private static string BuildCpuMemoryInfo()
    {
        var builder = new StringBuilder();
        string identifier = Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "未知";
        builder.AppendLine("处理器：" + identifier);
        builder.AppendLine("逻辑处理器：" + Environment.ProcessorCount.ToString(CultureInfo.InvariantCulture));

        if (TryQueryMemory(out ulong total, out ulong available, out uint load))
        {
            builder.AppendLine("物理内存总量：" + FormatBytes(total));
            builder.AppendLine("当前可用：" + FormatBytes(available));
            builder.AppendLine("内存占用率：" + load.ToString(CultureInfo.InvariantCulture) + "%");
        }
        else
        {
            builder.AppendLine("物理内存：查询失败（GlobalMemoryStatusEx 返回 0）");
        }

        return builder.ToString().TrimEnd();
    }

    private static string BuildDiskInfo()
    {
        var builder = new StringBuilder();

        foreach (DriveInfo drive in DriveInfo.GetDrives())
        {
            if (!drive.IsReady)
            {
                continue;
            }

            try
            {
                double usedPercent = drive.TotalSize == 0
                    ? 0
                    : (drive.TotalSize - drive.AvailableFreeSpace) * 100d / drive.TotalSize;

                string warn = usedPercent >= 90 ? "   [空间不足]" : string.Empty;
                builder.AppendLine(
                    $"{drive.Name}  {drive.DriveFormat}  可用 {FormatBytes((ulong)drive.AvailableFreeSpace)} / 总计 {FormatBytes((ulong)drive.TotalSize)}  已用 {usedPercent:0.#}%{warn}");
            }
            catch (IOException)
            {
                builder.AppendLine(drive.Name + "  读取失败");
            }
            catch (UnauthorizedAccessException)
            {
                builder.AppendLine(drive.Name + "  无权访问");
            }
        }

        return builder.Length == 0 ? "未发现已就绪的驱动器" : builder.ToString().TrimEnd();
    }

    private static string BuildRuntimeInfo()
    {
        var builder = new StringBuilder();
        builder.AppendLine("运行时：" + RuntimeInformation.FrameworkDescription);
        builder.AppendLine("操作系统架构：" + RuntimeInformation.OSArchitecture);
        builder.AppendLine("进程架构：" + RuntimeInformation.ProcessArchitecture);
        builder.AppendLine("64 位进程：" + (Environment.Is64BitProcess ? "是" : "否"));
        builder.AppendLine("程序目录：" + AppContext.BaseDirectory);
        builder.AppendLine("系统目录：" + Environment.SystemDirectory);
        return builder.ToString().TrimEnd();
    }

    private static string BuildHostInfo()
    {
        var builder = new StringBuilder();
        builder.AppendLine("计算机名：" + Environment.MachineName);
        builder.AppendLine("登录用户：" + Environment.UserName);
        builder.AppendLine("用户域：" + Environment.UserDomainName);
        builder.AppendLine("系统时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
        builder.AppendLine("时区：" + TimeZoneInfo.Local.DisplayName);
        return builder.ToString().TrimEnd();
    }

    private static string BuildNetworkInfo()
    {
        var builder = new StringBuilder();

        foreach (NetworkInterface adapter in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (adapter.OperationalStatus != OperationalStatus.Up
                || adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback)
            {
                continue;
            }

            IPInterfaceProperties properties = adapter.GetIPProperties();
            var addresses = new List<string>();

            foreach (UnicastIPAddressInformation unicast in properties.UnicastAddresses)
            {
                if (unicast.Address.AddressFamily == AddressFamily.InterNetwork)
                {
                    addresses.Add(unicast.Address.ToString());
                }
            }

            if (addresses.Count == 0)
            {
                continue;
            }

            string gateways = string.Join(
                ", ",
                properties.GatewayAddresses
                    .Where(g => g.Address.AddressFamily == AddressFamily.InterNetwork)
                    .Select(g => g.Address.ToString()));

            string dns = string.Join(
                ", ",
                properties.DnsAddresses
                    .Where(a => a.AddressFamily == AddressFamily.InterNetwork)
                    .Select(a => a.ToString()));

            builder.AppendLine($"{adapter.Name}（{adapter.NetworkInterfaceType}）");
            builder.AppendLine("  IPv4：" + string.Join(", ", addresses));

            if (gateways.Length > 0)
            {
                builder.AppendLine("  网关：" + gateways);
            }

            if (dns.Length > 0)
            {
                builder.AppendLine("  DNS：" + dns);
            }

            if (gateways.Length == 0)
            {
                builder.AppendLine("  提示：该网卡没有默认网关，只能访问同网段设备");
            }
        }

        return builder.Length == 0 ? "没有处于连接状态且带 IPv4 地址的网卡" : builder.ToString().TrimEnd();
    }

    private static string BuildUptimeInfo()
    {
        TimeSpan uptime = TimeSpan.FromMilliseconds(Environment.TickCount64);
        DateTime bootAt = DateTime.Now - uptime;

        var builder = new StringBuilder();
        builder.AppendLine($"本次已运行：{uptime.Days} 天 {uptime.Hours} 小时 {uptime.Minutes} 分钟");
        builder.AppendLine("开机时间：" + bootAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));

        if (uptime.TotalDays >= 7)
        {
            builder.AppendLine("提示：连续运行超过 7 天，建议重启以完成挂起的更新与驱动安装");
        }

        return builder.ToString().TrimEnd();
    }

    private static string FormatBytes(ulong bytes)
        => (bytes / 1024d / 1024d / 1024d).ToString("0.0", CultureInfo.InvariantCulture) + " GB";

    private static bool TryQueryMemory(out ulong total, out ulong available, out uint load)
    {
        var status = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };

        if (!GlobalMemoryStatusEx(ref status))
        {
            total = 0;
            available = 0;
            load = 0;
            return false;
        }

        total = status.TotalPhys;
        available = status.AvailPhys;
        load = status.MemoryLoad;
        return true;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhys;
        public ulong AvailPhys;
        public ulong TotalPageFile;
        public ulong AvailPageFile;
        public ulong TotalVirtual;
        public ulong AvailVirtual;
        public ulong AvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);
}
