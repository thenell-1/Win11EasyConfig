# 07 · Tools（维护工具与系统入口）分类调整项说明

> 源文件：`src/Win11EasyConfig.Core/Catalog/ToolsTweaks.cs`  
> 项数：**9**  
> 风险分布：Low 6 / Medium 2 / High 1  
> 上位文档：[README](../../README.md) · [重构技术方案](../重构技术方案.md) · [分类索引](README.md)

## 一、分类定位

这一组不是「设置项」，而是**系统工具入口与检查动作**：打开更新 / 存储感知 / 设备管理器、DISM / SFC 检查、Winsock 重置、磁盘清理、电池报告、winget 批量升级。

设计原则：凡是会删除数据或改变系统状态的操作，工具**不替用户做决定**——磁盘清理只拉起 `cleanmgr` 由用户勾选，OneDrive 卸载调用官方卸载器，winget 升级显式接受协议。

动作型卡片状态显示为「点击执行」，不参与回读校验（`Kind=Action`）。

## 二、速查表

| # | ID | 名称 | 类型 | 风险 | 生效时机 |
| --- | --- | --- | --- | --- | --- |
| 1 | `tools.open-windows-update` | 打开 Windows 更新 | 动作（Action） | Low | 点击即执行 |
| 2 | `tools.open-storage-sense` | 打开存储感知 | 动作（Action） | Low | 点击即执行 |
| 3 | `tools.open-device-manager` | 打开设备管理器 | 动作（Action） | Low | 点击即执行 |
| 4 | `tools.dism-checkhealth` | 检查系统映像健康 | 动作（Action） | Low | 点击即执行 |
| 5 | `tools.sfc-verifyonly` | 校验系统文件完整性 | 动作（Action） | Medium | 点击即执行 |
| 6 | `tools.winsock-reset` | 重置 Winsock 目录 | 动作（Action） | High | 点击即执行 |
| 7 | `tools.disk-cleanup` | 打开磁盘清理 | 动作（Action） | Low | 点击即执行 |
| 8 | `tools.battery-report` | 生成电池健康报告 | 动作（Action） | Low | 点击即执行 |
| 9 | `tools.winget-upgrade` | 升级全部 winget 应用 | 动作（Action） | Medium | 点击即执行 |

## 三、逐项详解

### 07.1 `tools.open-windows-update` · 打开 Windows 更新

| 字段 | 值 |
| --- | --- |
| 交互类型 | 动作（Action） |
| 实现类 | `CommandTweak` |
| 风险级别 | Low |
| 程序 | `cmd.exe` |
| 参数 | `/c start "" ms-settings:windowsupdate` |
| 成功提示 | 已打开 Windows 更新页面 |

**说明**：跳转 ms-settings:windowsupdate。检查更新、暂停更新、查看更新历史都在该页面完成。

**可逆性**：一次性动作，不产生持久配置；若动作改变系统状态（如重置网络栈），按技术方案 13.3 处理。

### 07.2 `tools.open-storage-sense` · 打开存储感知

| 字段 | 值 |
| --- | --- |
| 交互类型 | 动作（Action） |
| 实现类 | `CommandTweak` |
| 风险级别 | Low |
| 程序 | `cmd.exe` |
| 参数 | `/c start "" ms-settings:storagesense` |
| 成功提示 | 已打开存储感知设置 |

**说明**：跳转 ms-settings:storagesense。可配置自动清理临时文件、回收站与下载目录的保留天数。

**可逆性**：一次性动作，不产生持久配置；若动作改变系统状态（如重置网络栈），按技术方案 13.3 处理。

### 07.3 `tools.open-device-manager` · 打开设备管理器

| 字段 | 值 |
| --- | --- |
| 交互类型 | 动作（Action） |
| 实现类 | `CommandTweak` |
| 风险级别 | Low |
| 程序 | `devmgmt.msc` |
| 参数 | `` |
| 成功提示 | 已打开设备管理器 |

**说明**：启动 devmgmt.msc，用于排查驱动异常（黄色感叹号）、禁用设备、回滚驱动。

**可逆性**：一次性动作，不产生持久配置；若动作改变系统状态（如重置网络栈），按技术方案 13.3 处理。

### 07.4 `tools.dism-checkhealth` · 检查系统映像健康

| 字段 | 值 |
| --- | --- |
| 交互类型 | 动作（Action） |
| 实现类 | `CommandTweak` |
| 风险级别 | Low |
| 程序 | `dism.exe` |
| 参数 | `/Online /Cleanup-Image /CheckHealth` |
| 成功提示 | 组件存储检查完成（详细结论见输出） |

**说明**：执行 DISM /Online /Cleanup-Image /CheckHealth：只读取组件存储状态，不修改任何文件，通常 10~30 秒完成。若报告可修复损坏，再执行 ScanHealth 与 RestoreHealth。

**可逆性**：一次性动作，不产生持久配置；若动作改变系统状态（如重置网络栈），按技术方案 13.3 处理。

### 07.5 `tools.sfc-verifyonly` · 校验系统文件完整性

| 字段 | 值 |
| --- | --- |
| 交互类型 | 动作（Action） |
| 实现类 | `CommandTweak` |
| 风险级别 | Medium |
| 程序 | `sfc.exe` |
| 参数 | `/verifyonly` |
| 成功提示 | 系统文件校验完成（详细结论见输出） |

**说明**：执行 sfc /verifyonly：只校验受保护的系统文件哈希，不自动修复。完整校验在机械盘或低配机器上可能超过 90 秒，超时会返回退出码 -1，属预期行为，可改用命令提示符手动执行。

**可逆性**：一次性动作，不产生持久配置；若动作改变系统状态（如重置网络栈），按技术方案 13.3 处理。

### 07.6 `tools.winsock-reset` · 重置 Winsock 目录

| 字段 | 值 |
| --- | --- |
| 交互类型 | 动作（Action） |
| 实现类 | `CommandTweak` |
| 风险级别 | High |
| 程序 | `netsh.exe` |
| 参数 | `winsock reset` |
| 成功提示 | Winsock 已重置，请重启电脑后生效 |

**说明**：执行 netsh winsock reset：清空 Winsock 目录并恢复默认 LSP 链。用于代理软件卸载后无法上网、DNS 解析异常等问题；执行后必须重启，否则网络可能暂时不可用。

**可逆性**：一次性动作，不产生持久配置；若动作改变系统状态（如重置网络栈），按技术方案 13.3 处理。

### 07.7 `tools.disk-cleanup` · 打开磁盘清理

| 字段 | 值 |
| --- | --- |
| 交互类型 | 动作（Action） |
| 实现类 | `CommandTweak` |
| 风险级别 | Low |
| 程序 | `cleanmgr.exe` |
| 参数 | `/d C:` |
| 成功提示 | 已启动磁盘清理扫描 |

**说明**：启动 cleanmgr 并指定系统盘：先扫描可清理项，由用户在界面上勾选后才执行删除，本工具不会代替用户确认删除。

**可逆性**：一次性动作，不产生持久配置；若动作改变系统状态（如重置网络栈），按技术方案 13.3 处理。

### 07.8 `tools.battery-report` · 生成电池健康报告

| 字段 | 值 |
| --- | --- |
| 交互类型 | 动作（Action） |
| 实现类 | `CommandTweak` |
| 风险级别 | Low |
| 程序 | `cmd.exe` |
| 参数 | `/c powercfg /batteryreport /output "%TEMP%\battery-report.html"` |
| 成功提示 | 报告已生成：%TEMP%\battery-report.html |

**说明**：执行 powercfg /batteryreport，HTML 报告输出到当前用户临时目录下的 battery-report.html。报告含设计容量、实际满充容量与近三日耗电曲线，用于判断电池衰减。

**可逆性**：一次性动作，不产生持久配置；若动作改变系统状态（如重置网络栈），按技术方案 13.3 处理。

### 07.9 `tools.winget-upgrade` · 升级全部 winget 应用

| 字段 | 值 |
| --- | --- |
| 交互类型 | 动作（Action） |
| 实现类 | `CommandTweak` |
| 风险级别 | Medium |
| 程序 | `winget.exe` |
| 参数 | `upgrade --all --silent --accept-source-agreements --accept-package-agreements` |
| 成功提示 | 已提交批量升级任务 |

**说明**：执行 winget upgrade --all --silent：按清单批量升级已安装的第三方应用。静默升级可能跳过需要交互的安装器；首次执行需接受源协议，耗时会超过 90 秒的机器请改用命令行。

**可逆性**：一次性动作，不产生持久配置；若动作改变系统状态（如重置网络栈），按技术方案 13.3 处理。

## 四、分类注意事项

- `tools.winsock-reset` 为高风险项：重置网络栈后立即断开当前连接，需重启恢复，远程协助时严禁执行。
- `tools.sfc-scan` 与 `tools.dism-check` 会运行数分钟，期间卡片保持执行中，请勿重复点击。
- `tools.winget-upgrade` 需要系统已安装 App Installer；缺失时命令返回非零码，卡片显示失败原因而不是静默成功。
- 电池报告输出到 `%TEMP%`，仅在本机生成 HTML，不上传任何数据。
- 本分类高风险项（重置 Winsock 目录）执行前会弹出二次确认，默认按钮为否。

---

返回：[分类索引](README.md) · [README](../../README.md)

## 五、手工验收清单

改完这一组后按下表逐条走一遍。工具自身的回读只证明「值写进去了」，下面的步骤证明「系统真的按新值行为」。

| # | 步骤 | 观察点 | 通过标准 |
| --- | --- | --- | --- |
| 1 | 在卡片上切换一个开关 | 卡片状态、说明栏 | 状态翻转无异常，说明栏无报错文案 |
| 2 | 关闭工具并重开 | 卡片回读状态 | 与刚才切换后的状态一致（说明值已落地） |
| 3 | 用注册表编辑器或命令行核对 | 键值是否存在、类型是否与文档一致 | 与本文「值类型」列一致 |
| 4 | 按分类要求重启对应组件 | 系统实际行为 | 动作类点一次即可，观察弹窗或命令窗口输出，不要连点。 |
| 5 | 切回原状态 | 系统行为是否恢复 | 恢复原行为，且快照文件可查 |

### 5.2 动作类命令核对

| ID | 命令 | 预期 |
| --- | --- | --- |
| `tools.open-windows-update` | `cmd.exe /c start \"\" ms-settings:windowsupdate` | 已打开 Windows 更新页面 |
| `tools.open-storage-sense` | `cmd.exe /c start \"\" ms-settings:storagesense` | 已打开存储感知设置 |
| `tools.open-device-manager` | `devmgmt.msc ` | 已打开设备管理器 |
| `tools.dism-checkhealth` | `dism.exe /Online /Cleanup-Image /CheckHealth` | 组件存储检查完成（详细结论见输出） |
| `tools.sfc-verifyonly` | `sfc.exe /verifyonly` | 系统文件校验完成（详细结论见输出） |
| `tools.winsock-reset` | `netsh.exe winsock reset` | Winsock 已重置，请重启电脑后生效 |
| `tools.disk-cleanup` | `cleanmgr.exe /d C:` | 已启动磁盘清理扫描 |
| `tools.battery-report` | `cmd.exe /c powercfg /batteryreport /output \"%TEMP%\\battery-report.html\"` | 报告已生成：%TEMP%\\battery-report.html |
| `tools.winget-upgrade` | `winget.exe upgrade --all --silent --accept-source-agreements --accept-package-agreements` | 已提交批量升级任务 |

动作类没有「回读一致」概念，验收看的是**退出码与输出**：命令返回 0 且提示与上表一致才算通过。

### 5.4 回滚验收

1. 关闭工具，打开 `%LOCALAPPDATA%\Win11EasyConfig\snapshots\`，确认存在本次会话的快照文件。
2. 用快照中的原值手工写回任意一项，重启对应组件，确认行为恢复。
3. 若出现「关不掉、改不回」，按 [README 第 14 章](../../README.md) 排错手册处理，不要反复试。

---

返回：[分类索引](README.md) · [README](../../README.md)
