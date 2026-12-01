# 06 · Apps（应用与系统组件）分类调整项说明

> 源文件：`src/Win11EasyConfig.Core/Catalog/AppTweaks.cs`  
> 项数：**8**  
> 风险分布：Low 5 / Medium 2 / High 1  
> 上位文档：[README](../../README.md) · [重构技术方案](../重构技术方案.md) · [分类索引](README.md)

## 一、分类定位

覆盖预装与内置应用的开关及后台行为：Copilot、Teams 自动安装、游戏录制、游戏模式、商店自动更新、后台应用权限、OneDrive 卸载、已安装应用列表。

这一组区分三种形态：**策略键开关**（Copilot / Teams / 商店更新）、**功能开关**（游戏录制 / 游戏模式）、**动作**（卸载 OneDrive / 打开已安装应用列表）。

OneDrive 卸载走官方卸载程序而不是删目录，避免留下无法卸载的残留；该操作移除同步，本地已同步文件保留但停止同步。

## 二、速查表

| # | ID | 名称 | 类型 | 风险 | 生效时机 |
| --- | --- | --- | --- | --- | --- |
| 1 | `apps.copilot` | 禁用 Windows Copilot | 开关（Toggle） | Medium | 注销或重启后生效 |
| 2 | `apps.teams-auto-install` | 禁止聊天组件自动安装 | 开关（Toggle） | Low | 注销或重启后生效 |
| 3 | `apps.game-dvr` | 后台录制（Game DVR） | 开关（Toggle） | Low | 注销或重启后生效 |
| 4 | `apps.game-mode` | 游戏模式 | 开关（Toggle） | Low | 注销或重启后生效 |
| 5 | `apps.store-auto-update` | 商店应用自动更新 | 开关（Toggle） | Low | 注销或重启后生效 |
| 6 | `apps.background-apps` | UWP 后台运行权限 | 档位（Choice） | Medium | 注销或重启后生效 |
| 7 | `apps.uninstall-onedrive` | 卸载 OneDrive 客户端 | 动作（Action） | High | 注销或重启后生效 |
| 8 | `apps.open-installed` | 打开"已安装的应用" | 动作（Action） | Low | 注销或重启后生效 |

## 三、逐项详解

### 06.1 `apps.copilot` · 禁用 Windows Copilot

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Medium |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Policies\Microsoft\Windows\WindowsCopilot` |
| 值名 | `TurnOffWindowsCopilot` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：通过用户策略键关闭任务栏 Copilot 入口。企业版可用组策略强制覆盖此键；家庭版写入后注销生效。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 06.2 `apps.teams-auto-install` · 禁止聊天组件自动安装

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Low |
| 作用域 | `HKLM`（LocalMachine） |
| 键路径 | `SOFTWARE\Microsoft\Windows\CurrentVersion\Communications` |
| 值名 | `ConfigureChatAutoInstall` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `0` |
| 关闭时写入 | `1` |

**说明**：阻止系统在登录后自动拉取 Microsoft Teams（消费者版）并添加聊天入口。已有安装不受影响。

**还原**：开关切回关闭即写入 `1`；若原始状态为值不存在，按快照手工删除该值（删除与写 `1` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 06.3 `apps.game-dvr` · 后台录制（Game DVR）

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Low |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Microsoft\Windows\CurrentVersion\GameDVR` |
| 值名 | `AppCaptureEnabled` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：关闭 Xbox Game Bar 的后台录制。开启时即使不录制也会常驻占用一部分 GPU 与磁盘写入，竞技类游戏建议关闭。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 06.4 `apps.game-mode` · 游戏模式

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Low |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Microsoft\GameBar` |
| 值名 | `AutoGameModeEnabled` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：游戏模式下系统会抑制后台更新与通知，把 CPU/GPU 资源优先给前台游戏。少数老游戏与录屏软件在开启后会出现掉帧。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 06.5 `apps.store-auto-update` · 商店应用自动更新

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Low |
| 作用域 | `HKLM`（LocalMachine） |
| 键路径 | `SOFTWARE\Policies\Microsoft\WindowsStore` |
| 值名 | `AutoDownload` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `4` |
| 关闭时写入 | `2` |

**说明**：AutoDownload：4 允许自动下载更新，2 关闭。关闭后仍需手动在商店点"获取更新"，可避免带宽被突发占用。

**还原**：开关切回关闭即写入 `2`；若原始状态为值不存在，按快照手工删除该值（删除与写 `2` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 06.6 `apps.background-apps` · UWP 后台运行权限

| 字段 | 值 |
| --- | --- |
| 交互类型 | 档位（Choice） |
| 实现类 | `ChoiceTweak` |
| 风险级别 | Medium |
| 作用域 | `HKLM`（LocalMachine） |
| 键路径 | `SOFTWARE\Policies\Microsoft\Windows\AppPrivacy` |
| 值名 | `LetAppsRunInBackground` |
| 值类型 | `REG_SZ`（枚举字符串） |

**说明**：LetAppsRunInBackground：1 允许、2 强制拒绝、0 由用户决定。强制拒绝后邮件、日历、微信等依赖后台唤醒的应用将收不到实时通知。

| 档位 | 写入值 | 备注 |
| --- | --- | --- |
| 由用户决定（0） | `0` | 系统默认 |
| 允许后台（1） | `1` | — |
| 拒绝后台（2） | `2` | 所有 UWP 应用均不得后台运行 |

**还原**：在卡片上选回原始档位即可；最初值已记录在快照文件（见技术方案 9.3）。

### 06.7 `apps.uninstall-onedrive` · 卸载 OneDrive 客户端

| 字段 | 值 |
| --- | --- |
| 交互类型 | 动作（Action） |
| 实现类 | `CommandTweak` |
| 风险级别 | High |
| 程序 | `winget.exe` |
| 参数 | `uninstall Microsoft.OneDrive --silent --accept-source-agreements` |
| 成功提示 | 已提交 OneDrive 卸载请求 |

**说明**：执行 winget 卸载 Microsoft.OneDrive。卸载不会删除云端文件，但本机已同步的文件夹会保留为普通目录；重新安装需从官网下载。

**可逆性**：一次性动作，不产生持久配置；若动作改变系统状态（如重置网络栈），按技术方案 13.3 处理。

### 06.8 `apps.open-installed` · 打开"已安装的应用"

| 字段 | 值 |
| --- | --- |
| 交互类型 | 动作（Action） |
| 实现类 | `CommandTweak` |
| 风险级别 | Low |
| 程序 | `cmd.exe` |
| 参数 | `/c start "" ms-settings:appsfeatures` |
| 成功提示 | 已打开已安装应用列表 |

**说明**：跳转到系统设置的应用列表（ms-settings:appsfeatures），用于手动卸载、修改或移动应用。

**可逆性**：一次性动作，不产生持久配置；若动作改变系统状态（如重置网络栈），按技术方案 13.3 处理。

## 四、分类注意事项

- `apps.copilot` 在部分版本由服务端或组策略开关控制，写入后入口可能仍在，卡片回读会如实反映。
- `apps.teams-auto-install` 只阻止新用户会话自动安装，已安装的 Teams 需另行卸载。
- 后台应用权限影响所有 UWP 应用，关闭后部分应用的实时通知会延迟。
- 本分类高风险项（卸载 OneDrive 客户端）执行前会弹出二次确认，默认按钮为否。

---

返回：[分类索引](README.md) · [README](../../README.md)

## 五、手工验收清单

改完这一组后按下表逐条走一遍。工具自身的回读只证明「值写进去了」，下面的步骤证明「系统真的按新值行为」。

| # | 步骤 | 观察点 | 通过标准 |
| --- | --- | --- | --- |
| 1 | 在卡片上切换一个开关 | 卡片状态、说明栏 | 状态翻转无异常，说明栏无报错文案 |
| 2 | 关闭工具并重开 | 卡片回读状态 | 与刚才切换后的状态一致（说明值已落地） |
| 3 | 用注册表编辑器或命令行核对 | 键值是否存在、类型是否与文档一致 | 与本文「值类型」列一致 |
| 4 | 按分类要求重启对应组件 | 系统实际行为 | Copilot / Teams 类需注销或重启；商店更新类到商店「获取更新」页观察。 |
| 5 | 切回原状态 | 系统行为是否恢复 | 恢复原行为，且快照文件可查 |

### 5.1 注册表核对示例（以 `apps.copilot` 为例）

```powershell
Get-ItemProperty -Path 'HKCU:\Software\Policies\Microsoft\Windows\WindowsCopilot' -Name 'TurnOffWindowsCopilot' | Format-List
reg query "HKCU:\Software\Policies\Microsoft\Windows\WindowsCopilot" /v TurnOffWindowsCopilot
```

判读要点：`reg query` 输出行尾的类型必须与本文该 ID 的「值类型」一致。若显示 `REG_SZ` 而该项实际为整数开关，系统会忽略该值——详见[值类型核查表](../值类型核查表.md)。

### 5.2 动作类命令核对

| ID | 命令 | 预期 |
| --- | --- | --- |
| `apps.uninstall-onedrive` | `winget.exe uninstall Microsoft.OneDrive --silent --accept-source-agreements` | 已提交 OneDrive 卸载请求 |
| `apps.open-installed` | `cmd.exe /c start \"\" ms-settings:appsfeatures` | 已打开已安装应用列表 |

动作类没有「回读一致」概念，验收看的是**退出码与输出**：命令返回 0 且提示与上表一致才算通过。

### 5.4 回滚验收

1. 关闭工具，打开 `%LOCALAPPDATA%\Win11EasyConfig\snapshots\`，确认存在本次会话的快照文件。
2. 用快照中的原值手工写回任意一项，重启对应组件，确认行为恢复。
3. 若出现「关不掉、改不回」，按 [README 第 14 章](../../README.md) 排错手册处理，不要反复试。

---

返回：[分类索引](README.md) · [README](../../README.md)
