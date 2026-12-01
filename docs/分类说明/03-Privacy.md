# 03 · Privacy（隐私）分类调整项说明

> 源文件：`src/Win11EasyConfig.Core/Catalog/PrivacyTweaks.cs`  
> 项数：**8**  
> 风险分布：Low 5 / Medium 3 / High 0  
> 上位文档：[README](../../README.md) · [重构技术方案](../重构技术方案.md) · [分类索引](README.md)

## 一、分类定位

覆盖系统回传与个性化推荐相关的开关：广告 ID、开始菜单建议、应用启动跟踪、搜索历史、联网搜索、云端内容、更新分发 P2P、DNS 缓存。

分组原则是「能落到具体注册表键的才迁移」：原版若干「关闭遥测」按钮实际调用服务或计划任务，键位不可靠、回读不可验证，已移除（见技术方案 13.2）。

本分类大多数项写入即生效，无需重启；广告 ID 关闭后，已安装应用可能需重开才停止读取。

## 二、速查表

| # | ID | 名称 | 类型 | 风险 | 生效时机 |
| --- | --- | --- | --- | --- | --- |
| 1 | `privacy.advertising-id` | 允许广告 ID | 开关（Toggle） | Low | 写入即生效（部分需重开应用） |
| 2 | `privacy.suggestions` | 开始菜单建议内容 | 开关（Toggle） | Low | 写入即生效（部分需重开应用） |
| 3 | `privacy.app-launch-tracking` | 跟踪应用启动 | 开关（Toggle） | Low | 写入即生效（部分需重开应用） |
| 4 | `privacy.search-history` | 记录设备搜索历史 | 开关（Toggle） | Low | 写入即生效（部分需重开应用） |
| 5 | `privacy.bing-search` | 搜索框联网（Bing） | 开关（Toggle） | Medium | 写入即生效（部分需重开应用） |
| 6 | `privacy.cloud-search` | 云端内容搜索 | 开关（Toggle） | Medium | 写入即生效（部分需重开应用） |
| 7 | `privacy.delivery-optimization` | 传递优化 P2P 上传 | 开关（Toggle） | Medium | 写入即生效（部分需重开应用） |
| 8 | `privacy.flush-dns` | 刷新 DNS 缓存 | 动作（Action） | Low | 写入即生效（部分需重开应用） |

## 三、逐项详解

### 03.1 `privacy.advertising-id` · 允许广告 ID

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Low |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo` |
| 值名 | `Enabled` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：关闭后应用无法读取本机广告标识符用于个性化推荐。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 03.2 `privacy.suggestions` · 开始菜单建议内容

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Low |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager` |
| 值名 | `SubscribedContent-338388Enabled` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：关闭"获取建议、技巧、应用"类推广内容推送。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 03.3 `privacy.app-launch-tracking` · 跟踪应用启动

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Low |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager` |
| 值名 | `SubscribedContent-338389Enabled` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：关闭后系统不再为个性化结果记录应用启动行为。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 03.4 `privacy.search-history` · 记录设备搜索历史

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Low |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Microsoft\Windows\CurrentVersion\SearchSettings` |
| 值名 | `IsDeviceSearchHistoryEnabled` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：关闭后本地搜索不再保存历史记录。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 03.5 `privacy.bing-search` · 搜索框联网（Bing）

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Medium |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Microsoft\Windows\CurrentVersion\Search` |
| 值名 | `BingSearchEnabled` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：关闭后开始菜单搜索仅检索本地内容，不再回传关键词。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 03.6 `privacy.cloud-search` · 云端内容搜索

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Medium |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `SOFTWARE\Policies\Microsoft\Windows\Windows Search` |
| 值名 | `AllowCloudSearch` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：关闭后搜索不读取 OneDrive/SharePoint 的云端索引。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 03.7 `privacy.delivery-optimization` · 传递优化 P2P 上传

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Medium |
| 作用域 | `HKLM`（LocalMachine） |
| 键路径 | `SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization` |
| 值名 | `DODownloadMode` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：关闭后更新与商店应用不再向局域网/互联网上传分片（DODownloadMode=0 仅 HTTP）。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 03.8 `privacy.flush-dns` · 刷新 DNS 缓存

| 字段 | 值 |
| --- | --- |
| 交互类型 | 动作（Action） |
| 实现类 | `CommandTweak` |
| 风险级别 | Low |
| 程序 | `ipconfig.exe` |
| 参数 | `/flushdns` |

**说明**：清除本机 DNS 解析缓存，用于域名解析异常、HOSTS 修改后立即生效。

**可逆性**：一次性动作，不产生持久配置；若动作改变系统状态（如重置网络栈），按技术方案 13.3 处理。

## 四、分类注意事项

- `privacy.bing-search` 关闭后，开始菜单搜索只查本地索引，搜不到网页结果，属预期。
- 更新分发 P2P 关闭可省上行带宽，但同一网段多台设备同时更新时下载会变慢。
- `privacy.flush-dns` 是一次性动作，不改变持久值；执行后浏览器与应用 DNS 缓存被清空，首次访问略慢。

---

返回：[分类索引](README.md) · [README](../../README.md)

## 五、手工验收清单

改完这一组后按下表逐条走一遍。工具自身的回读只证明「值写进去了」，下面的步骤证明「系统真的按新值行为」。

| # | 步骤 | 观察点 | 通过标准 |
| --- | --- | --- | --- |
| 1 | 在卡片上切换一个开关 | 卡片状态、说明栏 | 状态翻转无异常，说明栏无报错文案 |
| 2 | 关闭工具并重开 | 卡片回读状态 | 与刚才切换后的状态一致（说明值已落地） |
| 3 | 用注册表编辑器或命令行核对 | 键值是否存在、类型是否与文档一致 | 与本文「值类型」列一致 |
| 4 | 按分类要求重启对应组件 | 系统实际行为 | 多数项写入即生效，无需重启；推荐区相关项需重新打开开始菜单观察。 |
| 5 | 切回原状态 | 系统行为是否恢复 | 恢复原行为，且快照文件可查 |

### 5.1 注册表核对示例（以 `privacy.advertising-id` 为例）

```powershell
Get-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo' -Name 'Enabled' | Format-List
reg query "HKCU:\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo" /v Enabled
```

判读要点：`reg query` 输出行尾的类型必须与本文该 ID 的「值类型」一致。若显示 `REG_SZ` 而该项实际为整数开关，系统会忽略该值——详见[值类型核查表](../值类型核查表.md)。

### 5.2 动作类命令核对

| ID | 命令 | 预期 |
| --- | --- | --- |
| `privacy.flush-dns` | `ipconfig.exe /flushdns` | 执行完成、无异常报错 |

动作类没有「回读一致」概念，验收看的是**退出码与输出**：命令返回 0 且提示与上表一致才算通过。

### 5.4 回滚验收

1. 关闭工具，打开 `%LOCALAPPDATA%\Win11EasyConfig\snapshots\`，确认存在本次会话的快照文件。
2. 用快照中的原值手工写回任意一项，重启对应组件，确认行为恢复。
3. 若出现「关不掉、改不回」，按 [README 第 14 章](../../README.md) 排错手册处理，不要反复试。

---

返回：[分类索引](README.md) · [README](../../README.md)
