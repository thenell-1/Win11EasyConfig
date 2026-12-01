# 04 · Performance（性能）分类调整项说明

> 源文件：`src/Win11EasyConfig.Core/Catalog/PerformanceTweaks.cs`  
> 项数：**8**  
> 风险分布：Low 2 / Medium 5 / High 1  
> 上位文档：[README](../../README.md) · [重构技术方案](../重构技术方案.md) · [分类索引](README.md)

## 一、分类定位

覆盖响应速度与资源占用的取舍：菜单延迟、悬停展开时间、前台调度偏好、预读、内存压缩、NTFS 时间戳、SysMain、休眠文件。

这一组最容易「改完感觉没变」：多数项属微调，收益取决于硬件——机械盘受益于预读，SSD 上关闭预读收益有限。

`performance.priority-separation` 写入的是十六进制形式的调度偏好值，`AsDword` 标记决定它按 `REG_DWORD` 写；写成字符串会静默无效。

## 二、速查表

| # | ID | 名称 | 类型 | 风险 | 生效时机 |
| --- | --- | --- | --- | --- | --- |
| 1 | `performance.menu-delay` | 菜单展开延迟 | 数值（Number） | Low | 重启或注销后生效 |
| 2 | `performance.mouse-hover-time` | 鼠标悬停展开延迟 | 数值（Number） | Low | 重启或注销后生效 |
| 3 | `performance.priority-separation` | 处理器调度偏好 | 档位（Choice） | Medium | 重启或注销后生效 |
| 4 | `performance.prefetcher` | 预读取策略 | 档位（Choice） | Medium | 重启或注销后生效 |
| 5 | `performance.memory-compression` | 内存压缩 | 开关（Toggle） | Medium | 重启或注销后生效 |
| 6 | `performance.ntfs-last-access` | 禁用 NTFS 最后访问时间戳 | 开关（Toggle） | Medium | 重启或注销后生效 |
| 7 | `performance.sysmain-stop` | 停用 SysMain（原 SuperFetch） | 动作（Action） | Medium | 重启或注销后生效 |
| 8 | `performance.hibernation-off` | 关闭休眠（删除 hiberfil.sys） | 动作（Action） | High | 重启或注销后生效 |

## 三、逐项详解

### 04.1 `performance.menu-delay` · 菜单展开延迟

| 字段 | 值 |
| --- | --- |
| 交互类型 | 数值（Number） |
| 实现类 | `NumberTweak` |
| 风险级别 | Low |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Control Panel\Desktop` |
| 值名 | `MenuShowDelay` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 取值范围 | 0 ~ 4000 |
| 默认值 | 400 |

**说明**：菜单弹出前的等待毫秒数，系统默认 400。调到 0~100 可明显加快右键菜单弹出；数值过大（>1000）会显得卡顿。写入后注销或重启资源管理器生效。

**还原**：改回默认 400，或从快照取原始数值手工写回。

### 04.2 `performance.mouse-hover-time` · 鼠标悬停展开延迟

| 字段 | 值 |
| --- | --- |
| 交互类型 | 数值（Number） |
| 实现类 | `NumberTweak` |
| 风险级别 | Low |
| 作用域 | `HKCU`（CurrentUser） |
| 键路径 | `Control Panel\Mouse` |
| 值名 | `MouseHoverTime` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 取值范围 | 0 ~ 4000 |
| 默认值 | 400 |

**说明**：鼠标停留在菜单项上自动展开子菜单的等待毫秒数，系统默认 400。调低可减少等待，过低会导致误触展开。

**还原**：改回默认 400，或从快照取原始数值手工写回。

### 04.3 `performance.priority-separation` · 处理器调度偏好

| 字段 | 值 |
| --- | --- |
| 交互类型 | 档位（Choice） |
| 实现类 | `ChoiceTweak` |
| 风险级别 | Medium |
| 作用域 | `HKLM`（LocalMachine） |
| 键路径 | `SYSTEM\CurrentControlSet\Control\PriorityControl` |
| 值名 | `Win32PrioritySeparation` |
| 值类型 | `REG_SZ`（枚举字符串） |

**说明**：决定前台程序与后台服务的时间片分配。前台优先会让交互更跟手，但后台任务（压缩、编译、下载）会更慢。该项直接改写内核调度参数，属于 Medium 风险。

| 档位 | 写入值 | 备注 |
| --- | --- | --- |
| 前台程序优先（26） | `26` | 游戏与桌面交互最跟手 |
| 均衡（2） | `2` | Windows 默认，长短时间片各半 |
| 后台服务优先（38） | `38` | 适合长期跑后台任务的工作站 |

**还原**：在卡片上选回原始档位即可；最初值已记录在快照文件（见技术方案 9.3）。

### 04.4 `performance.prefetcher` · 预读取策略

| 字段 | 值 |
| --- | --- |
| 交互类型 | 档位（Choice） |
| 实现类 | `ChoiceTweak` |
| 风险级别 | Medium |
| 作用域 | `HKLM`（LocalMachine） |
| 键路径 | `SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters` |
| 值名 | `EnablePrefetcher` |
| 值类型 | `REG_SZ`（枚举字符串） |

**说明**：Prefetcher 通过提前读入常用程序文件缩短启动时间。SSD 上收益有限，机械盘上收益明显；禁用会让常用程序首次打开变慢。需重启生效。

| 档位 | 写入值 | 备注 |
| --- | --- | --- |
| 禁用（0） | `0` | 不再预读，Prefetch 目录停止增长 |
| 仅应用预读（1） | `1` | — |
| 仅启动预读（2） | `2` | — |
| 全部启用（3） | `3` | 系统默认 |

**还原**：在卡片上选回原始档位即可；最初值已记录在快照文件（见技术方案 9.3）。

### 04.5 `performance.memory-compression` · 内存压缩

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Medium |
| 作用域 | `HKLM`（LocalMachine） |
| 键路径 | `SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management` |
| 值名 | `EnableMemCompression` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：让系统把冷页压缩后留在内存中，减少换页到磁盘的次数。8GB 内存机器建议保持开启；关闭后内存占用更直观，但低内存时更容易卡顿。需重启生效。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 04.6 `performance.ntfs-last-access` · 禁用 NTFS 最后访问时间戳

| 字段 | 值 |
| --- | --- |
| 交互类型 | 开关（Toggle） |
| 实现类 | `RegistryTweak` |
| 风险级别 | Medium |
| 作用域 | `HKLM`（LocalMachine） |
| 键路径 | `SYSTEM\CurrentControlSet\Control\FileSystem` |
| 值名 | `NtfsDisableLastAccessUpdate` |
| 值类型 | `REG_SZ（未声明 AsDword）` |
| 开启时写入 | `1` |
| 关闭时写入 | `0` |

**说明**：每次读取文件都更新"最后访问时间"会带来额外写入。关闭后减少小文件密集读写的磁盘压力，代价是取证类时间信息失真。需重启生效。

**还原**：开关切回关闭即写入 `0`；若原始状态为值不存在，按快照手工删除该值（删除与写 `0` 在多数项等价，策略类键不等价）。

> 值类型待核查：源码当前按 `REG_SZ` 写入。若该项在系统中实际为 `REG_DWORD`，写入后回读会显示不一致，需改用 `.AsDword()`。核查结果见[值类型核查表](../值类型核查表.md)。

### 04.7 `performance.sysmain-stop` · 停用 SysMain（原 SuperFetch）

| 字段 | 值 |
| --- | --- |
| 交互类型 | 动作（Action） |
| 实现类 | `CommandTweak` |
| 风险级别 | Medium |
| 程序 | `sc.exe` |
| 参数 | `config SysMain start= disabled` |
| 成功提示 | 已把 SysMain 设为禁用（服务将在下次重启后彻底不再加载） |

**说明**：把 SysMain 启动类型改为禁用并立即停止服务。机械盘上该服务负责预读加速，禁用后开机与常用程序启动可能变慢；SSD 上影响较小。

**可逆性**：一次性动作，不产生持久配置；若动作改变系统状态（如重置网络栈），按技术方案 13.3 处理。

### 04.8 `performance.hibernation-off` · 关闭休眠（删除 hiberfil.sys）

| 字段 | 值 |
| --- | --- |
| 交互类型 | 动作（Action） |
| 实现类 | `CommandTweak` |
| 风险级别 | High |
| 程序 | `powercfg.exe` |
| 参数 | `/h off` |
| 成功提示 | 已关闭休眠，hiberfil.sys 已释放 |

**说明**：执行 powercfg /h off：删除与物理内存等大的 hiberfil.sys，回收数 GB 磁盘空间，同时关闭快速启动与休眠。恢复需执行 powercfg /h on。

**可逆性**：一次性动作，不产生持久配置；若动作改变系统状态（如重置网络栈），按技术方案 13.3 处理。

## 四、分类注意事项

- `performance.hibernation-off` 为高风险项：关闭休眠会同时失去快速启动，并删除 `hiberfil.sys`，重新开启需管理员权限并重新生成该文件。
- 内存压缩关闭后，内存压力大时会更早使用页面文件，机械盘机器会明显变卡。
- SysMain 与预读两项对 8 GB 内存机器影响明显，建议按实际卡顿点逐项调整，不要一次全关。
- 本分类高风险项（关闭休眠（删除 hiberfil.sys））执行前会弹出二次确认，默认按钮为否。

---

返回：[分类索引](README.md) · [README](../../README.md)

## 五、手工验收清单

改完这一组后按下表逐条走一遍。工具自身的回读只证明「值写进去了」，下面的步骤证明「系统真的按新值行为」。

| # | 步骤 | 观察点 | 通过标准 |
| --- | --- | --- | --- |
| 1 | 在卡片上切换一个开关 | 卡片状态、说明栏 | 状态翻转无异常，说明栏无报错文案 |
| 2 | 关闭工具并重开 | 卡片回读状态 | 与刚才切换后的状态一致（说明值已落地） |
| 3 | 用注册表编辑器或命令行核对 | 键值是否存在、类型是否与文档一致 | 与本文「值类型」列一致 |
| 4 | 按分类要求重启对应组件 | 系统实际行为 | 菜单延迟类需重启资源管理器；内存压缩与休眠类需重启才体现。 |
| 5 | 切回原状态 | 系统行为是否恢复 | 恢复原行为，且快照文件可查 |

### 5.1 注册表核对示例（以 `performance.menu-delay` 为例）

```powershell
Get-ItemProperty -Path 'HKCU:\Control Panel\Desktop' -Name 'MenuShowDelay' | Format-List
reg query "HKCU:\Control Panel\Desktop" /v MenuShowDelay
```

判读要点：`reg query` 输出行尾的类型必须与本文该 ID 的「值类型」一致。若显示 `REG_SZ` 而该项实际为整数开关，系统会忽略该值——详见[值类型核查表](../值类型核查表.md)。

### 5.2 动作类命令核对

| ID | 命令 | 预期 |
| --- | --- | --- |
| `performance.sysmain-stop` | `sc.exe config SysMain start= disabled` | 已把 SysMain 设为禁用（服务将在下次重启后彻底不再加载） |
| `performance.hibernation-off` | `powercfg.exe /h off` | 已关闭休眠，hiberfil.sys 已释放 |

动作类没有「回读一致」概念，验收看的是**退出码与输出**：命令返回 0 且提示与上表一致才算通过。

### 5.4 回滚验收

1. 关闭工具，打开 `%LOCALAPPDATA%\Win11EasyConfig\snapshots\`，确认存在本次会话的快照文件。
2. 用快照中的原值手工写回任意一项，重启对应组件，确认行为恢复。
3. 若出现「关不掉、改不回」，按 [README 第 14 章](../../README.md) 排错手册处理，不要反复试。

---

返回：[分类索引](README.md) · [README](../../README.md)
