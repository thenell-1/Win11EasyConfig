using Win11EasyConfig.Core.Models;
using Win11EasyConfig.Core.Tweaks;

namespace Win11EasyConfig.Core.Catalog;

/// <summary>
/// 安全组件类调整项（按钮分文件：一个分类一个文件）。
/// 本分类的每一项都在"降低防护"或"提高防护"两个方向上有真实代价：
/// 降低防护的项统一标 High，界面上会强制二次确认；提高防护的项在部分企业策略下会被覆盖。
/// </summary>
public static class SecurityTweaks
{
    private const string ExplorerKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer";
    private const string SystemPolicy = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System";
    private const string DefenderPolicy = @"SOFTWARE\Policies\Microsoft\Windows Defender\Real-Time Protection";
    private const string ExplorerPolicy = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer";
    private const string LsaKey = @"SYSTEM\CurrentControlSet\Control\Lsa";
    private const string WDigestKey = @"SYSTEM\CurrentControlSet\Control\SecurityProviders\WDigest";
    private const string TerminalServer = @"SYSTEM\CurrentControlSet\Control\Terminal Server";
    private const string DnsClientPolicy = @"SOFTWARE\Policies\Microsoft\Windows NT\DNSClient";

    public static IReadOnlyList<ITweak> All { get; } = new ITweak[]
    {
        // ---- 应用与下载防护 --------------------------------------------------
        new ChoiceTweak(
            "security.smartscreen",
            TweakCategory.Security,
            "SmartScreen 应用检查",
            "下载文件与运行未知程序时的云端信誉检查。选择\"关闭\"后不再拦截未签名程序，也不再提示下载风险。该项为字符串值（Warn/Off），写错类型不会生效。",
            RiskLevel.Medium,
            RegScope.CurrentUser,
            ExplorerKey,
            "SmartScreenEnabled",
            new TweakOption("开启（Warn）", "Warn", "拦截并提示，系统默认"),
            new TweakOption("关闭（Off）", "Off", "不再检查下载与应用信誉")),

        new RegistryTweak(
            "security.autorun",
            TweakCategory.Security,
            "禁用介质自动运行",
            "阻止 U 盘、移动硬盘、光盘插入后自动执行 autorun.inf。这是 U 盘传播型病毒最常见的入口，建议保持开启（即禁用自动运行）。",
            RiskLevel.Medium,
            RegScope.LocalMachine,
            ExplorerPolicy,
            "NoAutorun",
            onValue: "1",
            offValue: "0"),

        new RegistryTweak(
            "security.defender-realtime",
            TweakCategory.Security,
            "Defender 实时保护",
            "关闭 Microsoft Defender 的实时监控。该键位于策略分支，若系统启用了篡改防护（Tamper Protection），写入会被直接拒绝并在回读时报不一致；不要在生产机器上关闭。需重启生效。",
            RiskLevel.High,
            RegScope.LocalMachine,
            DefenderPolicy,
            "DisableRealtimeMonitoring",
            onValue: "1",
            offValue: "0"),

        // ---- 账户与登录 ------------------------------------------------------
        new ChoiceTweak(
            "security.uac-consent",
            TweakCategory.Security,
            "UAC 提权提示行为",
            "控制管理员账户在触发提权时的提示方式。选择\"从不提示\"等于静默提权，任何程序都能无感知获得管理员权限，属于典型的高风险配置；修改后需注销或重启。",
            RiskLevel.High,
            RegScope.LocalMachine,
            SystemPolicy,
            "ConsentPromptBehaviorAdmin",
            new TweakOption("从不提示（0）", "0", "静默提权，风险最高"),
            new TweakOption("提示凭据（1）", "1"),
            new TweakOption("安全桌面提示同意（2）", "2"),
            new TweakOption("提示同意（5）", "5", "系统默认")).AsDword(),

        new RegistryTweak(
            "security.lsa-protection",
            TweakCategory.Security,
            "LSA 进程保护（RunAsPPL）",
            "让 lsass.exe 以受保护进程轻量级（PPL）方式运行，可阻断大量凭据窃取工具。开启后部分老式安全软件与调试工具会失效，且需要重启。",
            RiskLevel.High,
            RegScope.LocalMachine,
            LsaKey,
            "RunAsPPL",
            onValue: "1",
            offValue: "0"),

        new RegistryTweak(
            "security.wdigest-plaintext",
            TweakCategory.Security,
            "WDigest 明文凭据缓存",
            "开启后 lsass 会在内存中保存可逆的明文口令，供 WDigest 认证使用——这正是 mimikatz 抓明文密码的前提。现代系统默认关闭，仅在对接老式认证服务时才需要开启。",
            RiskLevel.High,
            RegScope.LocalMachine,
            WDigestKey,
            "UseLogonCredential",
            onValue: "1",
            offValue: "0"),

        // ---- 远程与网络 ------------------------------------------------------
        new RegistryTweak(
            "security.remote-desktop",
            TweakCategory.Security,
            "允许远程桌面连接",
            "控制是否接受 RDP 连入（fDenyTSConnections：1 拒绝 / 0 允许）。开启等于在网络上暴露 3389 端口，请确保账户口令强度与防火墙规则。",
            RiskLevel.Medium,
            RegScope.LocalMachine,
            TerminalServer,
            "fDenyTSConnections",
            onValue: "0",
            offValue: "1"),

        new RegistryTweak(
            "security.llmnr",
            TweakCategory.Security,
            "LLMNR 名称解析",
            "LLMNR 是局域网内的多播名称解析协议，可被 Responder 一类工具投毒以截获 NTLM 哈希。域环境由 DNS 承担解析时建议关闭。",
            RiskLevel.Medium,
            RegScope.LocalMachine,
            DnsClientPolicy,
            "EnableMulticast",
            onValue: "1",
            offValue: "0"),
    };
}
