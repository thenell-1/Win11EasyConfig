# 05 · Security（安全）分类调整项说明

> 源文件：`src/Win11EasyConfig.Core/Catalog/SecurityTweaks.cs`  
> 项数：**8**  
> 风险分布：Low 0 / Medium 4 / High 4  
> 上位文档：[README](../../README.md) · [重构技术方案](../重构技术方案.md) · [分类索引](README.md)

## 一、分类定位

覆盖系统防护与攻击面开关：SmartScreen、自动运行、Defender 实时保护、UAC 提示行为、LSA 保护、WDigest 明文凭据缓存、远程桌面、LLMNR 名称解析。

这是全工程风险最高的分类：8 项里 4 项为 `High`，全部需要二次确认并把原值写入快照。

判定原则是「削弱防护即 High」：即便某些改动在个人机器上很常见，只要降低默认安全基线，就不做静默执行。刻意未迁移的项见技术方案 13.2。

## 二、速查表

| # | ID | 名称 | 类型 | 风险 | 生效时机 |
| --- | --- | --- | --- | --- | --- |
| 1 | `security.smartscreen` | SmartScreen 应用检查 | 档位（Choice） | Medium | 立即生效（部分需重连） |
| 2 | `security.autorun` | 禁用介质自动运行 | 开关（Toggle） | Medium | 立即生效（部分需重连） |
| 3 | `security.defender-realtime` | Defender 实时保护 | 开关（Toggle） | High | 立即生效（部分需重连） |
| 4 | `security.uac-consent` | UAC 提权提示行为 | 档位（Choice） | High | 立即生效（部分需重连） |
| 5 | `security.lsa-protection` | LSA 进程保护（RunAsPPL） | 开关（Toggle） | High | 立即生效（部分需重连） |
| 6 | `security.wdigest-plaintext` | WDigest 明文凭据缓存 | 开关（Toggle） | High | 立即生效（部分需重连） |
| 7 | `security.remote-desktop` | 允许远程桌面连接 | 开关（Toggle） | Medium | 立即生效（部分需重连） |
| 8 | `security.llmnr` | LLMNR 名称解析 | 开关（Toggle） | Medium | 立即生效（部分需重连） |

## 三、逐项详解

### 05.1 `security.smartscreen` · SmartScreen 应用检查

| 字段 | 值 |
| --- | --- |
| 交互类型 | 档位（Choice） |
| 实现类 | `ChoiceTweak` |
| 风险级别 | Medium |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Microsoft\Windows\CurrentVersion\Explorer` |
| 值名 | `SmartScreenEnabled` |
| 值类型 | `REG_SZ`（枚举字符串） |

**说明**：下载文件与运行未知程序时的云端信誉检查。选择"关闭"后不再拦截未签名程序，也不再提示下载风险。该项为字符串值（Warn/Off），写错类型不会生效。

| 档位 | 写入值 | 备注 |
| --- | --- | --- |
| 开启（Warn） | `Warn` | 拦截并提示，系统默认 |
| 关闭（Off） | `Off` | 不再检查下载与应用信誉 |

**还原**：在卡片上选回原始档位即可；最初值已记录在快照文件（见技术方案 9.3）。

### 05.2 `security.autorun` · 禁用介质自动运行

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Medium |
| 作用域 | `HKLM`（LocalMachine） |
| 键路径 | `SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer` |
| 值名 | `NoAutorun` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：阻止 U 盘、移动硬盘、光盘插入后自动执行 autorun.inf。这是 U 盘传播型病毒最常见的入口，建议保持开启（即禁用自动运行）。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 05.3 `security.defender-realtime` · Defender 实时保护

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | High |
| 作用域 | `HKLM`（LocalMachine） |
| 键路径 | `SOFTWARE\Policies\Microsoft\Windows Defender\Real-Time Protection` |
| 值名 | `DisableRealtimeMonitoring` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：关闭 Microsoft Defender 的实时监控。该键位于策略分支，若系统启用了篡改防护（Tamper Protection），写入会被直接拒绝并在回读时报不一致；不要在生产机器上关闭。需重启生效。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 05.4 `security.uac-consent` · UAC 提权提示行为

| 字段 | 值 |
| --- | --- |
| 交互类型 | 档位（Choice） |
| 实现类 | `ChoiceTweak` |
| 风险级别 | High |
| 作用域 | `HKLM`（LocalMachine） |
| 键路径 | `SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System` |
| 值名 | `ConsentPromptBehaviorAdmin` |
| 值类型 | `REG_SZ`（枚举字符串） |

**说明**：控制管理员账户在触发提权时的提示方式。选择"从不提示"等于静默提权，任何程序都能无感知获得管理员权限，属于典型的高风险配置；修改后需注销或重启。

| 档位 | 写入值 | 备注 |
| --- | --- | --- |
| 从不提示（0） | `0` | 静默提权，风险最高 |
| 提示凭据（1） | `1` | — |
| 安全桌面提示同意（2） | `2` | — |
| 提示同意（5） | `5` | 系统默认 |

**还原**：在卡片上选回原始档位即可；最初值已记录在快照文件（见技术方案 9.3）。

### 05.5 `security.lsa-protection` · LSA 进程保护（RunAsPPL）

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | High |
| 作用域 | `HKLM`（LocalMachine） |
| 键路径 | `SYSTEM\CurrentControlSet\Control\Lsa` |
| 值名 | `RunAsPPL` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：让 lsass.exe 以受保护进程轻量级（PPL）方式运行，可阻断大量凭据窃取工具。开启后部分老式安全软件与调试工具会失效，且需要重启。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 05.6 `security.wdigest-plaintext` · WDigest 明文凭据缓存

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | High |
| 作用域 | `HKLM`（LocalMachine） |
| 键路径 | `SYSTEM\CurrentControlSet\Control\SecurityProviders\WDigest` |
| 值名 | `UseLogonCredential` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：开启后 lsass 会在内存中保存可逆的明文口令，供 WDigest 认证使用——这正是 mimikatz 抓明文密码的前提。现代系统默认关闭，仅在对接老式认证服务时才需要开启。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 05.7 `security.remote-desktop` · 允许远程桌面连接

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Medium |
| 作用域 | `HKLM`（LocalMachine） |
| 键路径 | `SYSTEM\CurrentControlSet\Control\Terminal Server` |
| 值名 | `fDenyTSConnections` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `0` |
| 关闭时写入 | `1` |

**说明**：控制是否接受 RDP 连入（fDenyTSConnections：1 拒绝 / 0 允许）。开启等于在网络上暴露 3389 端口，请确保账户口令强度与防火墙规则。

**还原**：开关切回关闭即写入 `1`；若原始状态为值不存在，按快照手工删除该值（删除与写 `1` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 05.8 `security.llmnr` · LLMNR 名称解析

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Medium |
| 作用域 | `HKLM`（LocalMachine） |
| 键路径 | `SOFTWARE\Policies\Microsoft\Windows NT\DNSClient` |
| 值名 | `EnableMulticast` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：LLMNR 是局域网内的多播名称解析协议，可被 Responder 一类工具投毒以截获 NTLM 哈希。域环境由 DNS 承担解析时建议关闭。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

## 四、分类注意事项

- `security.defender-realtime`：篡改防护开启时，系统会在重启或一段时间后自动恢复实时保护，「关闭成功」不代表永久有效。
- `security.wdigest-plaintext` 关闭后，依赖旧式认证的内网服务可能要求重新输入凭据，确认无老系统依赖后再改。
- `security.rdp-disable` 会断开已建立的远程会话，远程操作时请勿在本机执行。
- `security.uac-consent` 只调整提示行为档位，不改变是否启用 UAC；任何等价于关闭 UAC 的值都不在可选项内。
- 本分类高风险项（Defender 实时保护、UAC 提权提示行为、LSA 进程保护（RunAsPPL）、WDigest 明文凭据缓存）执行前会弹出二次确认，默认按钮为否。

---

返回：[分类索引](README.md) · [README](../../README.md)

## 五、手工验收清单

改完这一组后按下表逐条走一遍。工具自身的回读只证明「值写进去了」，下面的步骤证明「系统真的按新值行为」。

| # | 步骤 | 观察点 | 通过标准 |
| --- | --- | --- | --- |
| 1 | 在卡片上切换一个开关 | 卡片状态、说明栏 | 状态翻转无异常，说明栏无报错文案 |
| 2 | 关闭工具并重开 | 卡片回读状态 | 与刚才切换后的状态一致（说明值已落地） |
| 3 | 用注册表编辑器或命令行核对 | 键值是否存在、类型是否与文档一致 | 与本文「值类型」列一致 |
| 4 | 按分类要求重启对应组件 | 系统实际行为 | UAC 与 RDP 类需注销或重启；Defender 类需打开「Windows 安全中心」确认状态。 |
| 5 | 切回原状态 | 系统行为是否恢复 | 恢复原行为，且快照文件可查 |

### 5.1 注册表核对示例（以 `security.smartscreen` 为例）

```powershell
Get-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer' -Name 'SmartScreenEnabled' | Format-List
reg query "HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer" /v SmartScreenEnabled
```

判读要点：`reg query` 输出行尾的类型必须与本文该 ID 的「值类型」一致。若显示 `REG_SZ` 而该项实际为整数开关，系统会忽略该值——详见[值类型核查表](../值类型核查表.md)。

### 5.4 回滚验收

1. 关闭工具，打开 `%LOCALAPPDATA%\Win11EasyConfig\snapshots\`，确认存在本次会话的快照文件。
2. 用快照中的原值手工写回任意一项，重启对应组件，确认行为恢复。
3. 若出现「关不掉、改不回」，按 [README 第 14 章](../../README.md) 排错手册处理，不要反复试。

---

返回：[分类索引](README.md) · [README](../../README.md)
