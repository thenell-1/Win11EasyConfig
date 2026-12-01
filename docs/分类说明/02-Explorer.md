# 02 · Explorer（资源管理器）分类调整项说明

> 源文件：`src/Win11EasyConfig.Core/Catalog/ExplorerTweaks.cs`  
> 项数：**10**  
> 风险分布：Low 7 / Medium 3 / High 0  
> 上位文档：[README](../../README.md) · [重构技术方案](../重构技术方案.md) · [分类索引](README.md)

## 一、分类定位

覆盖文件浏览行为：扩展名与隐藏文件可见性、受保护的系统文件、打开位置、缩略图、最近使用记录、OneDrive 集成与图标缓存。

这一组风险分布最均衡：多数项只改一个 `DWORD`，但 `system-files`、`onedrive-policy`、`refresh-icons` 三项会改动系统可见性或重建缓存，标为「谨慎」。

选型上刻意把「显示扩展名」与「显示隐藏文件」拆成两项，而不是一个「高级视图」总开关——原版把二者合并成一个按钮，用户无法只开扩展名而保留隐藏文件隐藏。

## 二、速查表

| # | ID | 名称 | 类型 | 风险 | 生效时机 |
| --- | --- | --- | --- | --- | --- |
| 1 | `explorer.file-ext` | 显示文件扩展名 | 开关（Toggle） | Low | 重开资源管理器或注销生效 |
| 2 | `explorer.hidden-files` | 显示隐藏文件 | 开关（Toggle） | Low | 重开资源管理器或注销生效 |
| 3 | `explorer.system-files` | 显示受保护的系统文件 | 开关（Toggle） | Medium | 重开资源管理器或注销生效 |
| 4 | `explorer.full-path` | 标题栏显示完整路径 | 开关（Toggle） | Low | 重开资源管理器或注销生效 |
| 5 | `explorer.thumbnails` | 显示缩略图 | 开关（Toggle） | Low | 重开资源管理器或注销生效 |
| 6 | `explorer.recent-files` | 记录最近使用的文件 | 开关（Toggle） | Low | 重开资源管理器或注销生效 |
| 7 | `explorer.frequent-folders` | 记录常用文件夹 | 开关（Toggle） | Low | 重开资源管理器或注销生效 |
| 8 | `explorer.launch-to-this-pc` | 打开位置为此电脑 | 开关（Toggle） | Low | 重开资源管理器或注销生效 |
| 9 | `explorer.onedrive-policy` | 禁用 OneDrive 集成 | 开关（Toggle） | Medium | 重开资源管理器或注销生效 |
| 10 | `explorer.refresh-icons` | 重建图标缓存 | 动作（Action） | Medium | 重开资源管理器或注销生效 |

## 三、逐项详解

### 02.1 `explorer.file-ext` · 显示文件扩展名

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Low |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced` |
| 值名 | `HideFileExt` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `0` |
| 关闭时写入 | `1` |

**说明**：显示已知文件类型的扩展名（如 .txt、.exe），避免伪装文件误点。

**还原**：开关切回关闭即写入 `1`；若原始状态为值不存在，按快照手工删除该值（删除与写 `1` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 02.2 `explorer.hidden-files` · 显示隐藏文件

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Low |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced` |
| 值名 | `Hidden` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `2` |

**说明**：显示属性为"隐藏"的文件与文件夹。

**还原**：开关切回关闭即写入 `2`；若原始状态为值不存在，按快照手工删除该值（删除与写 `2` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 02.3 `explorer.system-files` · 显示受保护的系统文件

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Medium |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced` |
| 值名 | `ShowSuperHidden` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：同时需开启"显示隐藏文件"。误删系统文件可能导致系统异常。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 02.4 `explorer.full-path` · 标题栏显示完整路径

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Low |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced` |
| 值名 | `FullPath` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：资源管理器标题栏显示目录的完整路径而非仅文件夹名。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 02.5 `explorer.thumbnails` · 显示缩略图

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Low |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced` |
| 值名 | `IconsOnly` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `0` |
| 关闭时写入 | `1` |

**说明**：关闭后仅显示图标，可提升大目录的打开速度。

**还原**：开关切回关闭即写入 `1`；若原始状态为值不存在，按快照手工删除该值（删除与写 `1` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 02.6 `explorer.recent-files` · 记录最近使用的文件

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Low |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced` |
| 值名 | `Start_TrackDocs` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：关闭后"快速访问"不再记录最近打开的文件。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 02.7 `explorer.frequent-folders` · 记录常用文件夹

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Low |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced` |
| 值名 | `Start_TrackProgs` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：关闭后"快速访问"不再显示高频使用的目录。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 02.8 `explorer.launch-to-this-pc` · 打开位置为此电脑

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Low |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced` |
| 值名 | `LaunchTo` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `2` |

**说明**：资源管理器默认打开"此电脑"而非"主文件夹/快速访问"。

**还原**：开关切回关闭即写入 `2`；若原始状态为值不存在，按快照手工删除该值（删除与写 `2` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 02.9 `explorer.onedrive-policy` · 禁用 OneDrive 集成

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Medium |
| 作用域 | `HKLM`（LocalMachine） |
| 键路径 | `SOFTWARE\Policies\Microsoft\Windows\OneDrive` |
| 值名 | `DisableFileSyncNGSC` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：通过策略键关闭 OneDrive 在资源管理器中的集成入口。企业策略环境下可能被覆盖。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 02.10 `explorer.refresh-icons` · 重建图标缓存

| 字段 | 值 |
| --- | --- |
| 交互类型 | 动作（Action） |
| 实现类 | `CommandTweak` |
| 风险级别 | Medium |
| 程序 | `ie4uinit.exe` |
| 参数 | `-show` |

**说明**：图标显示异常或白块时执行：结束后资源管理器会短暂重启。

**可逆性**：一次性动作，不产生持久配置；若动作改变系统状态（如重置网络栈），按技术方案 13.3 处理。

## 四、分类注意事项

- `explorer.refresh-icons` 会重建图标缓存，执行期间桌面与任务栏图标短暂闪烁属预期行为。
- `explorer.system-files` 打开后可以看到系统保护文件，误删会破坏系统，用完建议立刻关闭。
- 最近使用/常用文件夹记录关闭后，开始菜单与快速访问的推荐区会变空，这是功能效果而非故障。

---

返回：[分类索引](README.md) · [README](../../README.md)

## 五、手工验收清单

改完这一组后按下表逐条走一遍。工具自身的回读只证明「值写进去了」，下面的步骤证明「系统真的按新值行为」。

| # | 步骤 | 观察点 | 通过标准 |
| --- | --- | --- | --- |
| 1 | 在卡片上切换一个开关 | 卡片状态、说明栏 | 状态翻转无异常，说明栏无报错文案 |
| 2 | 关闭工具并重开 | 卡片回读状态 | 与刚才切换后的状态一致（说明值已落地） |
| 3 | 用注册表编辑器或命令行核对 | 键值是否存在、类型是否与文档一致 | 与本文「值类型」列一致 |
| 4 | 按分类要求重启对应组件 | 系统实际行为 | 改完后打开一个新的资源管理器窗口确认；扩展名类改动通常新窗口即生效。 |
| 5 | 切回原状态 | 系统行为是否恢复 | 恢复原行为，且快照文件可查 |

### 5.1 注册表核对示例（以 `explorer.file-ext` 为例）

```powershell
Get-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' -Name 'HideFileExt' | Format-List
reg query "HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced" /v HideFileExt
```

判读要点：`reg query` 输出行尾的类型必须与本文该 ID 的「值类型」一致。若显示 `REG_SZ` 而该项实际为整数开关，系统会忽略该值——详见[值类型核查表](../值类型核查表.md)。

### 5.2 动作类命令核对

| ID | 命令 | 预期 |
| --- | --- | --- |
| `explorer.refresh-icons` | `ie4uinit.exe -show` | 执行完成、无异常报错 |

动作类没有「回读一致」概念，验收看的是**退出码与输出**：命令返回 0 且提示与上表一致才算通过。

### 5.4 回滚验收

1. 关闭工具，打开 `%LOCALAPPDATA%\Win11EasyConfig\snapshots\`，确认存在本次会话的快照文件。
2. 用快照中的原值手工写回任意一项，重启对应组件，确认行为恢复。
3. 若出现「关不掉、改不回」，按 [README 第 14 章](../../README.md) 排错手册处理，不要反复试。

---

返回：[分类索引](README.md) · [README](../../README.md)
