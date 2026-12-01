# 01 · System（系统与任务栏）分类调整项说明

> 源文件：`src/Win11EasyConfig.Core/Catalog/SystemTweaks.cs`  
> 项数：**8**  
> 风险分布：Low 8 / Medium 0 / High 0  
> 上位文档：[README](../../README.md) · [重构技术方案](../重构技术方案.md) · [分类索引](README.md)

## 一、分类定位

覆盖任务栏与开始菜单的外观、按钮显隐、对齐与组合方式。

这一组几乎全是 `HKCU` 下的界面偏好，写入后需要**重启资源管理器**或注销才完全生效，但不会影响系统稳定性，因此整体风险偏低。

本分类还包含全工程唯一的「重启资源管理器」动作项：它是大量任务栏项的前置动作，集中放在这里而不是每个卡片各配一个按钮。

## 二、速查表

| # | ID | 名称 | 类型 | 风险 | 生效时机 |
| --- | --- | --- | --- | --- | --- |
| 1 | `system.taskbar-align` | 任务栏对齐方式 | 档位（Choice） | Low | 重启资源管理器后生效 |
| 2 | `system.taskbar-combine` | 任务栏按钮合并 | 档位（Choice） | Low | 重启资源管理器后生效 |
| 3 | `system.clock-seconds` | 时钟显示秒 | 开关（Toggle） | Low | 重启资源管理器后生效 |
| 4 | `system.widgets-button` | 显示小组件按钮 | 开关（Toggle） | Low | 重启资源管理器后生效 |
| 5 | `system.chat-button` | 显示聊天按钮 | 开关（Toggle） | Low | 重启资源管理器后生效 |
| 6 | `system.taskview-button` | 显示任务视图按钮 | 开关（Toggle） | Low | 重启资源管理器后生效 |
| 7 | `system.start-recommendations` | 开始菜单推荐项 | 开关（Toggle） | Low | 重启资源管理器后生效 |
| 8 | `system.restart-explorer` | 重启资源管理器 | 动作（Action） | Low | 重启资源管理器后生效 |

## 三、逐项详解

### 01.1 `system.taskbar-align` · 任务栏对齐方式

| 字段 | 值 |
| --- | --- |
| 交互类型 | 档位（Choice） |
| 实现类 | `ChoiceTweak` |
| 风险级别 | Low |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced` |
| 值名 | `TaskbarAl` |
| 值类型 | `REG_SZ`（枚举字符串） |

**说明**：居中为 Windows 11 默认；靠左沿用 Windows 10 的操作习惯。

| 档位 | 写入值 | 备注 |
| --- | --- | --- |
| 居中对齐 | `1` | — |
| 靠左对齐 | `0` | — |

**还原**：在卡片上选回原始档位即可；最初值已记录在快照文件（见技术方案 9.3）。

### 01.2 `system.taskbar-combine` · 任务栏按钮合并

| 字段 | 值 |
| --- | --- |
| 交互类型 | 档位（Choice） |
| 实现类 | `ChoiceTweak` |
| 风险级别 | Low |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced` |
| 值名 | `TaskbarGlomLevel` |
| 值类型 | `REG_SZ`（枚举字符串） |

**说明**：控制同一程序的多个窗口是否合并为一个按钮。

| 档位 | 写入值 | 备注 |
| --- | --- | --- |
| 始终合并 | `0` | — |
| 任务栏已满时合并 | `1` | — |
| 从不合并 | `2` | — |

**还原**：在卡片上选回原始档位即可；最初值已记录在快照文件（见技术方案 9.3）。

### 01.3 `system.clock-seconds` · 时钟显示秒

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Low |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced` |
| 值名 | `ShowSecondsInSystemClock` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：在任务栏右下角时钟中显示秒数。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 01.4 `system.widgets-button` · 显示小组件按钮

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Low |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced` |
| 值名 | `TaskbarDa` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：关闭后任务栏左侧不再显示天气/资讯卡片入口。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 01.5 `system.chat-button` · 显示聊天按钮

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Low |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced` |
| 值名 | `TaskbarMn` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：任务栏聊天入口（Microsoft Teams 消费者版）。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 01.6 `system.taskview-button` · 显示任务视图按钮

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Low |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced` |
| 值名 | `ShowTaskViewButton` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：任务栏上的任务视图 / 虚拟桌面入口。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 01.7 `system.start-recommendations` · 开始菜单推荐项

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Low |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced` |
| 值名 | `Start_IrisRecommendations` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：关闭后开始菜单不再显示"建议"区域的应用与文件推荐。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 01.8 `system.restart-explorer` · 重启资源管理器

| 字段 | 值 |
| --- | --- |
| 交互类型 | 动作（Action） |
| 实现类 | `CommandTweak` |
| 风险级别 | Low |
| 程序 | `taskkill.exe` |
| 参数 | `/f /im explorer.exe` |

**说明**：多数任务栏与资源管理器设置需要重启 explorer.exe 才能立即生效。

**可逆性**：一次性动作，不产生持久配置；若动作改变系统状态（如重置网络栈），按技术方案 13.3 处理。

## 四、分类注意事项

- 任务栏改动后，资源管理器的缓存可能仍显示旧值，建议改完后点一次「重启资源管理器」。
- 任务栏按钮显隐相关策略在专业版/企业版可能由组策略下发，写入会被覆盖，卡片回读会显示不一致。
- 对齐、组合方式这类项在原值缺失时走系统默认，卡片显示「未设置」属正常，不代表读取失败。

---

返回：[分类索引](README.md) · [README](../../README.md)

## 五、手工验收清单

改完这一组后按下表逐条走一遍。工具自身的回读只证明「值写进去了」，下面的步骤证明「系统真的按新值行为」。

| # | 步骤 | 观察点 | 通过标准 |
| --- | --- | --- | --- |
| 1 | 在卡片上切换一个开关 | 卡片状态、说明栏 | 状态翻转无异常，说明栏无报错文案 |
| 2 | 关闭工具并重开 | 卡片回读状态 | 与刚才切换后的状态一致（说明值已落地） |
| 3 | 用注册表编辑器或命令行核对 | 键值是否存在、类型是否与文档一致 | 与本文「值类型」列一致 |
| 4 | 按分类要求重启对应组件 | 系统实际行为 | 改完后点击「重启资源管理器」，再确认任务栏变化；对齐与合并方式需注销才完全应用。 |
| 5 | 切回原状态 | 系统行为是否恢复 | 恢复原行为，且快照文件可查 |

### 5.1 注册表核对示例（以 `system.taskbar-align` 为例）

```powershell
Get-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' -Name 'TaskbarAl' | Format-List
reg query "HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced" /v TaskbarAl
```

判读要点：`reg query` 输出行尾的类型必须与本文该 ID 的「值类型」一致。若显示 `REG_SZ` 而该项实际为整数开关，系统会忽略该值——详见[值类型核查表](../值类型核查表.md)。

### 5.2 动作类命令核对

| ID | 命令 | 预期 |
| --- | --- | --- |
| `system.restart-explorer` | `taskkill.exe /f /im explorer.exe` | 执行完成、无异常报错 |

动作类没有「回读一致」概念，验收看的是**退出码与输出**：命令返回 0 且提示与上表一致才算通过。

### 5.4 回滚验收

1. 关闭工具，打开 `%LOCALAPPDATA%\Win11EasyConfig\snapshots\`，确认存在本次会话的快照文件。
2. 用快照中的原值手工写回任意一项，重启对应组件，确认行为恢复。
3. 若出现「关不掉、改不回」，按 [README 第 14 章](../../README.md) 排错手册处理，不要反复试。

---

返回：[分类索引](README.md) · [README](../../README.md)
