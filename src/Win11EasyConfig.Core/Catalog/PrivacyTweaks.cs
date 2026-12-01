using Win11EasyConfig.Core.Models;
using Win11EasyConfig.Core.Tweaks;

namespace Win11EasyConfig.Core.Catalog;

/// <summary>隐私与数据外发类调整项。默认策略：一切外发开关默认关闭。</summary>
public static class PrivacyTweaks
{
    private const string Advertising = @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo";
    private const string ContentDelivery = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
    private const string SearchSettings = @"Software\Microsoft\Windows\CurrentVersion\SearchSettings";
    private const string SearchKey = @"Software\Microsoft\Windows\CurrentVersion\Search";
    private const string SearchPolicy = @"SOFTWARE\Policies\Microsoft\Windows\Windows Search";
    private const string DeliveryOptimization = @"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization";

    public static IReadOnlyList<ITweak> All { get; } = new ITweak[]
    {
        new RegistryTweak(
            "privacy.advertising-id",
            TweakCategory.Privacy,
            "允许广告 ID",
            "关闭后应用无法读取本机广告标识符用于个性化推荐。",
            RiskLevel.Low,
            RegScope.CurrentUser,
            Advertising,
            "Enabled",
            onValue: "1",
            offValue: "0"),

        new RegistryTweak(
            "privacy.suggestions",
            TweakCategory.Privacy,
            "开始菜单建议内容",
            "关闭\"获取建议、技巧、应用\"类推广内容推送。",
            RiskLevel.Low,
            RegScope.CurrentUser,
            ContentDelivery,
            "SubscribedContent-338388Enabled",
            onValue: "1",
            offValue: "0"),

        new RegistryTweak(
            "privacy.app-launch-tracking",
            TweakCategory.Privacy,
            "跟踪应用启动",
            "关闭后系统不再为个性化结果记录应用启动行为。",
            RiskLevel.Low,
            RegScope.CurrentUser,
            ContentDelivery,
            "SubscribedContent-338389Enabled",
            onValue: "1",
            offValue: "0"),

        new RegistryTweak(
            "privacy.search-history",
            TweakCategory.Privacy,
            "记录设备搜索历史",
            "关闭后本地搜索不再保存历史记录。",
            RiskLevel.Low,
            RegScope.CurrentUser,
            SearchSettings,
            "IsDeviceSearchHistoryEnabled",
            onValue: "1",
            offValue: "0", stringMode: true),

        new RegistryTweak(
            "privacy.bing-search",
            TweakCategory.Privacy,
            "搜索框联网（Bing）",
            "关闭后开始菜单搜索仅检索本地内容，不再回传关键词。",
            RiskLevel.Medium,
            RegScope.CurrentUser,
            SearchKey,
            "BingSearchEnabled",
            onValue: "1",
            offValue: "0"),

        new RegistryTweak(
            "privacy.cloud-search",
            TweakCategory.Privacy,
            "云端内容搜索",
            "关闭后搜索不读取 OneDrive/SharePoint 的云端索引。",
            RiskLevel.Medium,
            RegScope.CurrentUser,
            SearchPolicy,
            "AllowCloudSearch",
            onValue: "1",
            offValue: "0"),

        new RegistryTweak(
            "privacy.delivery-optimization",
            TweakCategory.Privacy,
            "传递优化 P2P 上传",
            "关闭后更新与商店应用不再向局域网/互联网上传分片（DODownloadMode=0 仅 HTTP）。",
            RiskLevel.Medium,
            RegScope.LocalMachine,
            DeliveryOptimization,
            "DODownloadMode",
            onValue: "1",
            offValue: "0"),

        new CommandTweak(
            "privacy.flush-dns",
            TweakCategory.Privacy,
            "刷新 DNS 缓存",
            "清除本机 DNS 解析缓存，用于域名解析异常、HOSTS 修改后立即生效。",
            RiskLevel.Low,
            "ipconfig.exe",
            "/flushdns"),
    };
}
