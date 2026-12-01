# Win11EasyConfig Code Wiki

> 文档日期：2026-11-22  
> 分析范围：当前工作区源码、项目文件、发布脚本与既有文档；不包含 `bin/`、`obj/` 等生成物。  
> 文档依据：以源码为最高优先级，既有文档用于交叉说明。源码行号链接对应当前版本，后续修改后可能漂移。

## 目录

1. [项目概述](#1-项目概述)
2. [仓库结构与阅读入口](#2-仓库结构与阅读入口)
3. [整体架构](#3-整体架构)
4. [核心数据模型与抽象](#4-核心数据模型与抽象)
5. [调整项体系：ITweak 与六种实现](#5-调整项体系itweak-与六种实现)
6. [执行引擎与快照机制](#6-执行引擎与快照机制)
7. [Windows 系统服务实现](#7-windows-系统服务实现)
8. [调整项目录与完整功能清单](#8-调整项目录与完整功能清单)
9. [WinForms 表现层](#9-winforms-表现层)
10. [关键运行流程](#10-关键运行流程)
11. [依赖关系与外部系统边界](#11-依赖关系与外部系统边界)
12. [构建、发布与运行](#12-构建发布与运行)
13. [扩展开发指南](#13-扩展开发指南)
14. [错误处理、安全与状态约定](#14-错误处理安全与状态约定)
15. [测试现状与实现边界](#15-测试现状与实现边界)
16. [相关文档索引](#16-相关文档索引)

---

## 1. 项目概述

Win11EasyConfig（界面名“Windows11 轻松设置”）是一个面向 Windows 11 的桌面系统设置工具。它将任务栏、资源管理器、隐私、性能、安全、应用管理等操作建模为统一的“调整项”（Tweak），通过 WinForms 卡片界面提供开关、多选、数值和一次性动作四种交互。

项目不是简单地把系统命令包进按钮，而是将以下职责分开：

- **声明**：每个设置项的 ID、说明、风险、注册表位置或命令在 Catalog 中集中定义。
- **执行**：`TweakEngine` 统一负责快照、应用、回读和异常转换。
- **系统访问**：注册表、进程和服务分别通过接口访问，避免调整项直接依赖具体实现。
- **展示**：WinForms 只负责渲染和转发用户操作，不直接写注册表。

### 1.1 当前规模

| 指标 | 当前值 |
| --- | --- |
| 解决方案项目 | 2 个：`Win11EasyConfig.App`、`Win11EasyConfig.Core` |
| 调整项分类 | 8 个 |
| 调整项总数 | 66 个 |
| 调整项实现 | 6 种，其中 `CompositeTweak` 当前未被内置目录使用 |
| UI 交互形态 | 4 种：Toggle、Choice、Number、Action |
| 风险分布 | Low 40 / Medium 19 / High 7 |
| 第三方 NuGet 包 | 未声明 |
| 独立测试项目 | 解决方案中未包含 |

### 1.2 技术栈

| 方面 | 实现 |
| --- | --- |
| 语言 | C#，`LangVersion=latest`，启用 Nullable 和 Implicit Usings |
| 运行时 | `.NET 10`，目标框架 `net10.0-windows` |
| UI | Windows Forms，代码方式构建界面，无 Designer 文件、无 MVVM 框架 |
| 目标架构 | 发布目标固定为 `win-x64` |
| 部署 | 自包含、单文件、压缩、不裁剪、非 Native AOT |
| 权限 | `requireAdministrator`，启动时需要 UAC 提权 |
| DI | 手工组合根，通过 `TweakContext` 传递三个系统服务 |
| 数据持久化 | 仅调整前快照 `.snap`；无数据库、无应用设置文件、无遥测模块 |

共享编译属性见 [Directory.Build.props](../Directory.Build.props)，项目级发布属性见 [Win11EasyConfig.App.csproj](../src/Win11EasyConfig.App/Win11EasyConfig.App.csproj)。

> **AOT 说明**：共享属性启用了 AOT/裁剪分析器，但 App 明确设置 `PublishAot=false`、`PublishTrimmed=false`。当前交付物不是 Native AOT 程序；这是 WinForms 与裁剪/AOT 限制下的发布选择。

---

## 2. 仓库结构与阅读入口

### 2.1 源码目录树

```text
Win11EasyConfig/
├─ Win11EasyConfig.slnx                 # XML 解决方案，引用 App 与 Core
├─ Directory.Build.props                # 两项目共享的编译与程序集属性
├─ build.ps1                            # 自包含单文件发布脚本
├─ README.md                            # 项目总览与使用说明
├─ docs/
│  ├─ CODE_WIKI.md                      # 本文：源码导向的项目 Wiki
│  ├─ 重构技术方案.md                    # 架构决策、逆向背景与技术方案
│  ├─ 值类型核查表.md                    # 注册表值类型核查资料
│  └─ 分类说明/                         # 66 个调整项的逐项说明
└─ src/
   ├─ Win11EasyConfig.Core/
   │  ├─ Win11EasyConfig.Core.csproj
   │  ├─ Models.cs                      # 枚举与不可变数据模型
   │  ├─ Abstractions.cs                # 系统服务接口与 TweakContext
   │  ├─ Tweaks.cs                      # ITweak、基类与 6 种实现
   │  ├─ Engine/
   │  │  └─ TweakEngine.cs              # 执行引擎与 SnapshotStore
   │  ├─ Services/
   │  │  └─ Win32Services.cs            # 注册表、进程、sc.exe 服务管理
   │  └─ Catalog/
   │     ├─ CatalogRegistry.cs          # 目录总装配与分类元数据
   │     ├─ SystemTweaks.cs             # 系统与任务栏，8 项
   │     ├─ ExplorerTweaks.cs           # 文件资源管理器，10 项
   │     ├─ PrivacyTweaks.cs            # 隐私与数据，8 项
   │     ├─ PerformanceTweaks.cs        # 性能与内核，8 项
   │     ├─ SecurityTweaks.cs           # 安全组件，8 项
   │     ├─ AppTweaks.cs                # 应用管理，8 项
   │     ├─ ToolsTweaks.cs              # 工具集，9 项
   │     └─ InfoTweaks.cs               # 只读系统信息，7 项
   └─ Win11EasyConfig.App/
      ├─ Win11EasyConfig.App.csproj
      ├─ Program.cs                     # STA 入口、单实例、WinForms 启动
      ├─ MainForm.cs                    # 组合根、导航、页面与事件编排
      ├─ app.manifest                   # 管理员权限、DPI、长路径声明
      └─ Controls/
         ├─ TweakCard.cs                # 通用调整项卡片
         └─ ToggleSwitch.cs             # 自绘开关控件
```

### 2.2 推荐阅读顺序

| 阅读目标 | 建议顺序 |
| --- | --- |
| 快速理解项目 | 本文第 1～3 章 → `Program.cs` → `MainForm.cs` |
| 修改某项设置 | 对应 `Catalog/XxxTweaks.cs` → `docs/分类说明/` 中同分类文档 |
| 修改执行逻辑 | `Tweaks.cs` → `TweakEngine.cs` → `Win32Services.cs` |
| 修改 UI | `MainForm.cs` → `TweakCard.cs` → `ToggleSwitch.cs` |
| 新增分类 | `Models.cs` 的枚举 → 新 Catalog 文件 → `CatalogRegistry.cs` → `MainForm.HintFor` |
| 排查构建发布 | App/Core 项目文件 → `Directory.Build.props` → `build.ps1` |

---

## 3. 整体架构

### 3.1 分层结构

```text
┌──────────────────────────────────────────────────────────────┐
│ Win11EasyConfig.App（表现层 / 组合根）                        │
│ Program → MainForm → TweakCard → ToggleSwitch                 │
│ 导航、卡片渲染、风险确认、状态栏、信息弹窗、依赖构造           │
└────────────────────────────┬─────────────────────────────────┘
                             │ 唯一项目引用：App → Core
┌────────────────────────────▼─────────────────────────────────┐
│ Win11EasyConfig.Core（领域逻辑与系统访问）                     │
│ Catalog → ITweak → TweakEngine → TweakContext                  │
│ Models / Abstractions / Tweaks / Engine / Services             │
└────────────────────────────┬─────────────────────────────────┘
                             │ 接口实现与 BCL / Win32
┌────────────────────────────▼─────────────────────────────────┐
│ Windows                                                      │
│ HKCU / HKLM、cmd.exe、sc.exe、winget.exe、kernel32.dll 等      │
└──────────────────────────────────────────────────────────────┘
```

### 3.2 依赖规则

1. **App 依赖 Core，Core 不依赖 App**。项目引用只存在于 [Win11EasyConfig.App.csproj](../src/Win11EasyConfig.App/Win11EasyConfig.App.csproj#L30-L32)。
2. **Core 不引用 WinForms**。[Win11EasyConfig.Core.csproj](../src/Win11EasyConfig.Core/Win11EasyConfig.Core.csproj#L3-L9) 明确设置 `UseWindowsForms=false`。
3. **Catalog 只声明调整项**。具体系统副作用由 Tweak 实现和 Services 完成。
4. **Tweak 通过 `TweakContext` 使用系统能力**，不直接实例化 `Win32RegistryService`、`ShellProcessRunner` 或 `ScServiceManager`。
5. **MainForm 是组合根**。它在构造函数中创建服务、上下文、快照库和引擎，见 [MainForm.cs](../src/Win11EasyConfig.App/MainForm.cs#L25-L39)。

### 3.3 核心设计收益

- 新增已有分类的调整项通常只需修改一个 Catalog 文件。
- UI 控件与设置项执行逻辑相互独立。
- 注册表和进程服务可用内存 Fake 替换，具备单元测试隔离基础。
- 开关项写入后可回读校验，界面再次读取真实系统状态。
- 写入前保存首个快照，为人工恢复提供依据。

---

## 4. 核心数据模型与抽象

源码：[Models.cs](../src/Win11EasyConfig.Core/Models.cs)、[Abstractions.cs](../src/Win11EasyConfig.Core/Abstractions.cs)。

### 4.1 枚举

| 类型 | 成员 | 用途 |
| --- | --- | --- |
| `TweakCategory` | `System`、`Explorer`、`Privacy`、`Performance`、`Security`、`Apps`、`Tools`、`Info` | 调整项分类与导航顺序基础 |
| `TweakKind` | `Toggle`、`Choice`、`Number`、`Action` | 决定 UI 控件和引擎回读分支 |
| `RiskLevel` | `Low`、`Medium`、`High` | 决定风险标识；High 触发二次确认 |
| `RegScope` | `CurrentUser`、`LocalMachine` | 限定为 HKCU 或 HKLM，避免根键混用 |
| `ServiceStartup` | `Boot`、`System`、`Automatic`、`Manual`、`Disabled` | 映射到 `sc.exe config` 的启动方式 |

### 4.2 数据模型

| 类型 | 结构 / 关键成员 | 语义 |
| --- | --- | --- |
| `TweakOption` | `Label`、`Value`、`Description?` | Choice 的候选项；`Value` 是实际写入值，不是显示索引 |
| `TweakState` | `IsOn`、`Display`、`IsIndeterminate`、`Error?` | 后端状态投影；提供 `On`、`Off`、`Unknown` 工厂 |
| `TweakValue` | `Flag`、`Text` | UI 提交值；提供 `On`、`Off`、`Of(text)`、`None` |
| `ApplyResult` | `Success`、`Message`、`Verified` | 应用结果；`Verified=true` 仅表示引擎完成了开关回读一致性校验 |
| `RegistryTarget` | `Scope`、`KeyPath`、`ValueName` | 一个可快照的注册表值定位 |
| `TweakContext` | `Registry`、`Runner`、`Services` | Tweak 可用系统能力的不可变依赖包 |

### 4.3 值与状态的对应关系

| 场景 | 使用模型 |
| --- | --- |
| Toggle 用户提交 | `TweakValue.On` / `TweakValue.Off`，即 `Flag=true/false` |
| Choice 用户提交 | `TweakValue.Of(option.Value)` |
| Number 用户提交 | `TweakValue.Of(整数字符串)` |
| Command / Info 用户提交 | `TweakValue.None` |
| 已确定开或关 | `TweakState.On()` / `TweakState.Off()` |
| 未设置、未识别或只读动作 | `TweakState.Unknown(...)`，通常 `IsOn=null` |
| 读取异常 | `TweakState.Unknown(ex.Message)`，错误文本由卡片显示 |

### 4.4 系统抽象接口

| 接口 | 成员 | 责任 |
| --- | --- | --- |
| `IRegistryService` | `ReadString`、`ReadInt`、`KeyExists`、`ValueExists`、`WriteInt`、`WriteString`、`DeleteValue` | 屏蔽注册表 API；读取与写入分离 |
| `IProcessRunner` | `RunAsync(fileName, arguments, timeout, cancellationToken)` | 统一子进程执行、输出、退出码、超时和取消 |
| `IServiceManager` | `Exists`、`QueryState`、`SetStartup`、`Start`、`Stop` | 屏蔽 Windows 服务控制细节 |

`IServiceManager` 已在组合根中注册，但当前内置 Catalog 没有直接调用它；现有 SysMain 操作通过 `CommandTweak` 调用 `sc.exe`。它是为后续服务类调整项保留的扩展点。

---

## 5. 调整项体系：`ITweak` 与六种实现

源码：[Tweaks.cs](../src/Win11EasyConfig.Core/Tweaks.cs)。

### 5.1 统一契约

`ITweak` 定义所有调整项的公共元数据和执行入口：

| 成员 | 说明 |
| --- | --- |
| `Id` | 全局标识，采用 `分类.语义名`；同时用作 `.snap` 文件名 |
| `Title` / `Description` | 卡片标题与说明 |
| `Category` / `Kind` / `Risk` | 分类、交互形态、风险等级 |
| `Options` | Choice 候选项；其他类型默认为空数组 |
| `Targets` | 写入前需要快照的注册表目标；动作和 Info 通常为空 |
| `ReadAsync` | 读取当前系统状态，返回 `TweakState` |
| `ApplyAsync` | 应用 `TweakValue`，返回 `ApplyResult` |

`TweakBase` 保存公共只读属性，并提供空 `Options`、空 `Targets` 的默认实现。六种具体类型均继承该基类。

### 5.2 实现总览

| 类型 | `Kind` | 读取行为 | 应用行为 | 快照目标 |
| --- | --- | --- | --- | --- |
| `RegistryTweak` | Toggle | 按 DWORD 或字符串读取，与 `onValue` 比较 | 写入 `onValue` / `offValue` | 单个注册表值 |
| `ChoiceTweak` | Choice | 读取原始值并匹配选项标签 | 仅接受候选项中的值，按 REG_SZ 或 REG_DWORD 写入 | 单个注册表值 |
| `NumberTweak` | Number | 读取整数并显示 | 验证整数与 `[Min, Max]` 范围后写 REG_DWORD | 单个注册表值 |
| `CommandTweak` | Action | 固定返回“按需执行” | 调用外部进程，90 秒超时；退出码 0 为成功 | 无 |
| `CompositeTweak` | Toggle | 读取第一个子项 | 顺序执行全部子项，失败即停止 | 聚合所有子项目标 |
| `InfoTweak` | Action | 固定返回“只读信息，点击查看” | 执行异步文本采集器，文本放入 `ApplyResult.Message` | 无 |

### 5.3 `RegistryTweak`

位置：[Tweaks.cs](../src/Win11EasyConfig.Core/Tweaks.cs#L72-L146)。

- 构造时接收作用域、键路径、值名、开值、关值以及可选 `stringMode`。
- 默认通过 `ReadInt` / `WriteInt` 按 REG_DWORD 处理。
- `stringMode=true` 时通过 `ReadString` / `WriteString` 按 REG_SZ 处理。
- 值不存在时返回 `Unknown("该项未写入，当前为系统默认")`，不直接等同于关闭。
- 非字符串模式下，配置的开关值不能解析为整数时返回配置错误。
- 开/关语义允许反向映射，例如“显示文件扩展名”的开值是 `HideFileExt=0`。

### 5.4 `ChoiceTweak`

位置：[Tweaks.cs](../src/Win11EasyConfig.Core/Tweaks.cs#L148-L234)。

- 默认按 REG_SZ 读写。
- 调用 `AsDword()` 后切换为 REG_DWORD；链式返回当前实例，便于声明式配置。
- 读取到不在候选列表中的值时显示“未识别：原始值”。
- 应用时按 `TweakValue.Text` 精确匹配候选 `Value`，不是按显示标签或索引匹配。
- `Options` 的顺序同时决定 ComboBox 的选项顺序。

### 5.5 `NumberTweak`

位置：[Tweaks.cs](../src/Win11EasyConfig.Core/Tweaks.cs#L317-L384)。

- 公开 `Min`、`Max`、`DefaultValue`，供 `NumericUpDown` 初始化。
- 未显式提供默认值时使用最小值。
- 写入前同时验证整数格式和闭区间范围。
- 当前只写 REG_DWORD。

### 5.6 `CommandTweak`

位置：[Tweaks.cs](../src/Win11EasyConfig.Core/Tweaks.cs#L236-L275)。

- 通过 `context.Runner.RunAsync` 执行指定程序与参数。
- 固定向 Runner 传入 90 秒超时，并继续传递取消令牌。
- 退出码为 0 时返回声明的成功消息。
- 非零退出码或取消返回的 `-1` 会被转为失败结果；输出最多保留 300 字符。
- 动作项没有持久状态，引擎不会对其回读。

### 5.7 `CompositeTweak`

位置：[Tweaks.cs](../src/Win11EasyConfig.Core/Tweaks.cs#L277-L315)。

- 用于“一次操作包含多个子项”的场景。
- 子项按声明顺序执行，任一失败立即返回，不继续后续子项。
- 读取状态只取第一个子项，因此第一个子项应能代表整体状态。
- 快照目标来自全部子项的扁平化集合。
- 当前 66 个内置项未使用该类型。

### 5.8 `InfoTweak`

位置：[Tweaks.cs](../src/Win11EasyConfig.Core/Tweaks.cs#L386-L413)。

- 构造时注入 `Func<TweakContext, CancellationToken, Task<string>>` 采集器。
- 风险固定为 Low，交互固定为 Action。
- 采集结果通过 `ApplyResult.Message` 返回，由 MainForm 弹窗展示。
- 不声明注册表目标，因此不会创建快照。

---

## 6. 执行引擎与快照机制

源码：[TweakEngine.cs](../src/Win11EasyConfig.Core/Engine/TweakEngine.cs)。

### 6.1 `TweakEngine`

| 成员 | 职责 |
| --- | --- |
| 构造函数 `TweakEngine(context, snapshots)` | 保存系统服务上下文和快照库 |
| `Context` | 暴露当前 `TweakContext`，主要用于需要系统能力的调用方 |
| `ReadAsync(tweak, ct)` | 调用调整项读取方法；同步抛出的异常转换为 `TweakState.Unknown` |
| `ApplyAsync(tweak, value, ct)` | 执行快照、应用、按类型回读、异常分类 |

### 6.2 应用管线

```text
MainForm.OnCardValueChanged
          │
          ▼
TweakEngine.ApplyAsync(tweak, value)
          │
          ├─ 1. SnapshotStore.Capture
          │      └─ Targets 为空：直接跳过
          │      └─ 已有同名 .snap：保留首份，不覆盖
          │
          ├─ 2. tweak.ApplyAsync(value, context, ct)
          │      └─ Success=false：直接返回失败
          │
          ├─ 3. Kind=Action：直接返回执行结果，不回读
          │
          ├─ 4. 非 Action：调用 tweak.ReadAsync
          │      ├─ Toggle 且提交值含 Flag：
          │      │   ├─ 回读 IsOn 与 Flag 相同 → Verified=true
          │      │   └─ 不同 → 返回“写入成功但回读不一致”
          │      └─ Choice / Number：读取后返回原 ApplyResult，不比较新值
          │
          └─ 5. 将权限、安全、IO 或其他异常转换为 ApplyResult.Fail
```

MainForm 在应用结束后还会调用一次 `RefreshCardAsync`，让卡片重新显示后端状态。

### 6.3 回读语义

| 调整项 | 引擎是否回读 | 是否比较提交值 | `Verified=true` 条件 |
| --- | --- | --- | --- |
| Toggle | 是 | 是，比较 `IsOn` 与 `Flag` | 回读一致 |
| Choice | 是 | 否 | 当前不会由引擎设置 |
| Number | 是 | 否 | 当前不会由引擎设置 |
| Action / Info | 否 | 不适用 | 当前不会由引擎设置 |

因此，`ApplyResult.Success` 表示执行管线未报告失败，不应一律解释为“系统消费者已接受配置”。

### 6.4 异常转换

| 异常 | 返回消息方向 |
| --- | --- |
| `UnauthorizedAccessException` | 提示权限不足并要求管理员运行 |
| `System.Security.SecurityException` | 提示被安全策略拒绝 |
| `IOException` | 提示写入失败 |
| 其他 `Exception` | 返回异常类型名和消息 |

`ApplyAsync` 是主要异常边界。`ReadAsync` 没有 `await` 调整项返回值，因此其 `try/catch` 直接覆盖调用阶段同步异常；自定义异步读取实现仍需注意异步异常传播。

### 6.5 `SnapshotStore`

位置：[TweakEngine.cs](../src/Win11EasyConfig.Core/Engine/TweakEngine.cs#L8-L49)。

- 构造时创建快照目录。
- 默认路径由 MainForm 设置为：

```text
%LOCALAPPDATA%\Win11EasyConfig\snapshots
```

- 每个调整项最多保存一个文件：`<tweak.Id>.snap`。
- 已存在同名文件时直接跳过，保留第一次应用前的值。
- 多目标调整项按 `Targets` 顺序写入同一文件。
- 原值统一通过 `ReadString` 取得，再以 UTF-8 Base64 编码。
- 快照是**人工恢复资料**，当前没有自动恢复 UI 或 `Restore` API，也不会自动清理。

文件结构：

```text
# <tweak.Id>
# scope|key|name|base64(value)
CurrentUser|Software\Example|ValueName|MA==
```

---

## 7. Windows 系统服务实现

源码：[Win32Services.cs](../src/Win11EasyConfig.Core/Services/Win32Services.cs)。

### 7.1 `Win32RegistryService`

| 方法 | 实际行为 |
| --- | --- |
| `BaseKey` | `CurrentUser` 映射 `Registry.CurrentUser`；其他枚举值映射 `Registry.LocalMachine` |
| `ReadString` | 只读打开子键；将 `null`、整数、长整数、字符串、字节数组、字符串数组转换为统一字符串 |
| `ReadInt` | 复用 `ReadString`，使用不变文化尝试解析整数，失败返回 `null` |
| `KeyExists` | 判断子键是否可打开 |
| `ValueExists` | 在键的值名列表中精确查找 |
| `WriteInt` | 创建/打开可写子键，以 `RegistryValueKind.DWord` 写入 |
| `WriteString` | 创建/打开可写子键，以 `RegistryValueKind.String` 写入 |
| `DeleteValue` | 值不存在时不抛异常 |

补充约定：

- 字节数组读取为 Base64，字符串数组以分号连接。
- 读取时键或值不存在通常返回 `null` / `false`。
- 写入异常不在 Service 内吞掉，而是交给引擎分类。
- 当前实现未显式调用 `RegistryView.Registry64`；应用发布目标为 x64。

### 7.2 `ShellProcessRunner`

位置：[Win32Services.cs](../src/Win32Services.cs#L77-L126)。

执行配置：

- `UseShellExecute=false`。
- `CreateNoWindow=true`。
- 同时重定向标准输出和标准错误，均按 UTF-8 解码。
- 默认超时 60 秒；`CommandTweak` 显式覆盖为 90 秒。
- 同时启动 stdout/stderr 读取，避免仅顺序读取导致管道阻塞。
- 使用链接取消令牌协调外部取消和超时。
- 超时或取消时终止整个进程树，返回 `(-1, "命令执行超时或已取消")`。
- 正常退出后合并 stdout 与 stderr，去除首尾空白并返回真实退出码。

由于不使用 Shell Execute，需要 Shell 能力的 URI 跳转通过 `cmd.exe /c start ...` 显式实现。

### 7.3 `ScServiceManager`

位置：[Win32Services.cs](../src/Win32Services.cs#L128-L174)。

- 基于注入的 `IProcessRunner` 调用 `sc.exe`。
- `Exists` 与 `QueryState` 使用 `sc.exe query`。
- `SetStartup` 将枚举映射为 `boot`、`system`、`auto`、`demand`、`disabled`。
- `Start` / `Stop` 分别调用 `sc.exe start` / `stop`。
- 方法通过 `.GetAwaiter().GetResult()` 同步等待异步进程执行；当前未被内置 Catalog 直接调用。
- `SetStartup`、`Start`、`Stop` 不检查退出码，调用方若需要可靠结果应扩展契约或实现。

---

## 8. 调整项目录与完整功能清单

### 8.1 `CatalogRegistry`

源码：[CatalogRegistry.cs](../src/Win11EasyConfig.Core/Catalog/CatalogRegistry.cs)。

| 成员 | 说明 |
| --- | --- |
| `All` | 按 System → Explorer → Privacy → Performance → Security → Apps → Tools → Info 顺序拼接全部静态数组 |
| `Categories` | 固定分类顺序，并过滤掉没有任何调整项的分类 |
| `InCategory(category)` | 从 `All` 筛选分类并返回新数组 |
| `DisplayName(category)` | 将分类枚举映射为界面中文名 |

目录采用显式静态注册，不使用程序集反射扫描。UI 不自行发现类型，而是只读取 `CatalogRegistry`。

### 8.2 分类总览

| 分类 | 中文名 | 数量 | Low / Medium / High | 源文件 |
| --- | --- | ---: | --- | --- |
| System | 系统与任务栏 | 8 | 8 / 0 / 0 | [SystemTweaks.cs](../src/Win11EasyConfig.Core/Catalog/SystemTweaks.cs) |
| Explorer | 文件资源管理器 | 10 | 7 / 3 / 0 | [ExplorerTweaks.cs](../src/Win11EasyConfig.Core/Catalog/ExplorerTweaks.cs) |
| Privacy | 隐私与数据 | 8 | 5 / 3 / 0 | [PrivacyTweaks.cs](../src/Win11EasyConfig.Core/Catalog/PrivacyTweaks.cs) |
| Performance | 性能与内核 | 8 | 2 / 5 / 1 | [PerformanceTweaks.cs](../src/Win11EasyConfig.Core/Catalog/PerformanceTweaks.cs) |
| Security | 安全组件 | 8 | 0 / 4 / 4 | [SecurityTweaks.cs](../src/Win11EasyConfig.Core/Catalog/SecurityTweaks.cs) |
| Apps | 应用管理 | 8 | 5 / 2 / 1 | [AppTweaks.cs](../src/Win11EasyConfig.Core/Catalog/AppTweaks.cs) |
| Tools | 工具集 | 9 | 6 / 2 / 1 | [ToolsTweaks.cs](../src/Win11EasyConfig.Core/Catalog/ToolsTweaks.cs) |
| Info | 系统信息 | 7 | 7 / 0 / 0 | [InfoTweaks.cs](../src/Win11EasyConfig.Core/Catalog/InfoTweaks.cs) |
| **合计** | — | **66** | **40 / 19 / 7** | — |

以下“类型”指具体 Tweak 实现；注册表精确键路径、值含义与还原说明见第 16 章的分类文档。

### 8.3 System：系统与任务栏

| ID | 类型 | 风险 | 作用对象 / 动作 |
| --- | --- | --- | --- |
| `system.taskbar-align` | Choice | Low | HKCU `TaskbarAl`：居中或靠左 |
| `system.taskbar-combine` | Choice | Low | HKCU `TaskbarGlomLevel`：任务栏按钮合并策略 |
| `system.clock-seconds` | Registry | Low | HKCU `ShowSecondsInSystemClock` |
| `system.widgets-button` | Registry | Low | HKCU `TaskbarDa` |
| `system.chat-button` | Registry | Low | HKCU `TaskbarMn` |
| `system.taskview-button` | Registry | Low | HKCU `ShowTaskViewButton` |
| `system.start-recommendations` | Registry | Low | HKCU `Start_IrisRecommendations` |
| `system.restart-explorer` | Command | Low | `taskkill.exe /f /im explorer.exe` |

### 8.4 Explorer：文件资源管理器

| ID | 类型 | 风险 | 作用对象 / 动作 |
| --- | --- | --- | --- |
| `explorer.file-ext` | Registry | Low | HKCU `HideFileExt`，开值反向映射为 0 |
| `explorer.hidden-files` | Registry | Low | HKCU `Hidden` |
| `explorer.system-files` | Registry | Medium | HKCU `ShowSuperHidden` |
| `explorer.full-path` | Registry | Low | HKCU `FullPath` |
| `explorer.thumbnails` | Registry | Low | HKCU `IconsOnly`，开值反向映射为 0 |
| `explorer.recent-files` | Registry | Low | HKCU `Start_TrackDocs` |
| `explorer.frequent-folders` | Registry | Low | HKCU `Start_TrackProgs` |
| `explorer.launch-to-this-pc` | Registry | Low | HKCU `LaunchTo` |
| `explorer.onedrive-policy` | Registry | Medium | HKLM OneDrive 策略 `DisableFileSyncNGSC` |
| `explorer.refresh-icons` | Command | Medium | `ie4uinit.exe -show` |

### 8.5 Privacy：隐私与数据

| ID | 类型 | 风险 | 作用对象 / 动作 |
| --- | --- | --- | --- |
| `privacy.advertising-id` | Registry | Low | HKCU AdvertisingInfo `Enabled` |
| `privacy.suggestions` | Registry | Low | HKCU ContentDeliveryManager 建议内容值 |
| `privacy.app-launch-tracking` | Registry | Low | HKCU ContentDeliveryManager 启动跟踪值 |
| `privacy.search-history` | Registry（字符串模式） | Low | HKCU SearchSettings `IsDeviceSearchHistoryEnabled` |
| `privacy.bing-search` | Registry | Medium | HKCU Search `BingSearchEnabled` |
| `privacy.cloud-search` | Registry | Medium | HKCU Windows Search 策略 `AllowCloudSearch` |
| `privacy.delivery-optimization` | Registry | Medium | HKLM DeliveryOptimization `DODownloadMode` |
| `privacy.flush-dns` | Command | Low | `ipconfig.exe /flushdns` |

### 8.6 Performance：性能与内核

| ID | 类型 | 风险 | 作用对象 / 动作 |
| --- | --- | --- | --- |
| `performance.menu-delay` | Number | Low | HKCU `MenuShowDelay`，0～4000，默认显示 400 |
| `performance.mouse-hover-time` | Number | Low | HKCU `MouseHoverTime`，0～4000，默认显示 400 |
| `performance.priority-separation` | Choice（DWORD） | Medium | HKLM `Win32PrioritySeparation`，26 / 2 / 38 |
| `performance.prefetcher` | Choice（DWORD） | Medium | HKLM `EnablePrefetcher`，0～3 档位 |
| `performance.memory-compression` | Registry | Medium | HKLM `EnableMemCompression` |
| `performance.ntfs-last-access` | Registry | Medium | HKLM `NtfsDisableLastAccessUpdate` |
| `performance.sysmain-stop` | Command | Medium | `sc.exe config SysMain start= disabled` |
| `performance.hibernation-off` | Command | High | `powercfg.exe /h off` |

### 8.7 Security：安全组件

| ID | 类型 | 风险 | 作用对象 / 动作 |
| --- | --- | --- | --- |
| `security.smartscreen` | Choice（字符串） | Medium | HKCU `SmartScreenEnabled`，Warn / Off |
| `security.autorun` | Registry | Medium | HKLM Explorer 策略 `NoAutorun` |
| `security.defender-realtime` | Registry | High | HKLM Defender 策略 `DisableRealtimeMonitoring` |
| `security.uac-consent` | Choice（DWORD） | High | HKLM `ConsentPromptBehaviorAdmin`，0 / 1 / 2 / 5 |
| `security.lsa-protection` | Registry | High | HKLM LSA `RunAsPPL` |
| `security.wdigest-plaintext` | Registry | High | HKLM WDigest `UseLogonCredential` |
| `security.remote-desktop` | Registry | Medium | HKLM `fDenyTSConnections`，允许时写 0 |
| `security.llmnr` | Registry | Medium | HKLM DNSClient 策略 `EnableMulticast` |

### 8.8 Apps：应用管理

| ID | 类型 | 风险 | 作用对象 / 动作 |
| --- | --- | --- | --- |
| `apps.copilot` | Registry | Medium | HKCU WindowsCopilot 策略 `TurnOffWindowsCopilot` |
| `apps.teams-auto-install` | Registry | Low | HKLM `ConfigureChatAutoInstall`，禁止时写 0 |
| `apps.game-dvr` | Registry | Low | HKCU GameDVR `AppCaptureEnabled` |
| `apps.game-mode` | Registry | Low | HKCU GameBar `AutoGameModeEnabled` |
| `apps.store-auto-update` | Registry | Low | HKLM WindowsStore `AutoDownload`，4 / 2 |
| `apps.background-apps` | Choice（DWORD） | Medium | HKLM AppPrivacy `LetAppsRunInBackground`，0 / 1 / 2 |
| `apps.uninstall-onedrive` | Command | High | `winget.exe uninstall Microsoft.OneDrive ...` |
| `apps.open-installed` | Command | Low | `cmd.exe /c start "" ms-settings:appsfeatures` |

### 8.9 Tools：工具集

| ID | 类型 | 风险 | 作用对象 / 动作 |
| --- | --- | --- | --- |
| `tools.open-windows-update` | Command | Low | 打开 `ms-settings:windowsupdate` |
| `tools.open-storage-sense` | Command | Low | 打开 `ms-settings:storagesense` |
| `tools.open-device-manager` | Command | Low | 启动 `devmgmt.msc` |
| `tools.dism-checkhealth` | Command | Low | `dism.exe /Online /Cleanup-Image /CheckHealth` |
| `tools.sfc-verifyonly` | Command | Medium | `sfc.exe /verifyonly` |
| `tools.winsock-reset` | Command | High | `netsh.exe winsock reset` |
| `tools.disk-cleanup` | Command | Low | `cleanmgr.exe /d C:` |
| `tools.battery-report` | Command | Low | 通过 cmd 调用 powercfg，输出 `%TEMP%\battery-report.html` |
| `tools.winget-upgrade` | Command | Medium | `winget.exe upgrade --all --silent ...` |

### 8.10 Info：只读系统信息

| ID | 采集函数 | 主要数据源 |
| --- | --- | --- |
| `info.os` | `BuildOsInfo` | HKLM Windows NT CurrentVersion 注册表分支 |
| `info.cpu-memory` | `BuildCpuMemoryInfo` | 环境变量、逻辑处理器数、`GlobalMemoryStatusEx` |
| `info.disks` | `BuildDiskInfo` | `DriveInfo.GetDrives()`；已用空间达到 90% 时告警 |
| `info.runtime` | `BuildRuntimeInfo` | `RuntimeInformation`、`Environment`、`AppContext` |
| `info.host` | `BuildHostInfo` | 主机、用户、域、本地时间与时区 |
| `info.network` | `BuildNetworkInfo` | 活动非 Loopback 网卡、IPv4、网关和 DNS |
| `info.uptime` | `BuildUptimeInfo` | `Environment.TickCount64`，推算开机时间 |

Info 的辅助成员还包括 `FormatBytes`、`TryQueryMemory`、`MemoryStatusEx` 和 P/Invoke 声明 `GlobalMemoryStatusEx`。这些实现集中在 [InfoTweaks.cs](../src/Win11EasyConfig.Core/Catalog/InfoTweaks.cs#L73-L281)。

---

## 9. WinForms 表现层

### 9.1 启动入口：`Program`

源码：[Program.cs](../src/Win11EasyConfig.App/Program.cs)。

- `Main` 标记 `[STAThread]`，满足 WinForms 单元线程要求。
- 使用命名 Mutex `Win11EasyConfig.SingleInstance` 实施单实例。
- 已存在实例时显示提示并以退出码 0 结束。
- 调用 `ApplicationConfiguration.Initialize()` 应用项目文件中的视觉样式、DPI 和默认字体设置。
- 通过 `Application.Run(new MainForm())` 启动消息循环。

Mutex 名称未使用 `Global\` 前缀，因此其范围遵循 Windows 当前会话的命名对象规则，而不是显式跨全部会话的全局互斥。

### 9.2 主窗体：`MainForm`

源码：[MainForm.cs](../src/Win11EasyConfig.App/MainForm.cs)。

| 成员 | 职责 |
| --- | --- |
| 构造函数 | 创建系统服务、上下文、快照目录和引擎；构建布局并加载导航 |
| `BuildLayout` | 创建左右分栏、品牌区、分类标题/提示、滚动卡片区和底部状态栏 |
| `LoadNavigation` | 从 `CatalogRegistry.Categories` 生成带项目数量的导航项 |
| `OnNavDrawItem` | 自绘导航背景、选中强调条和省略文本 |
| `OnNavSelectionChanged` | 将选中的 `NavItem` 转为分类渲染 |
| `RenderCategory` | 释放旧卡片，按目录创建新卡片并独立异步读取状态 |
| `RelayoutCards` | 根据滚动区宽度计算卡片位置与总高度；`_relayouting` 防止重入 |
| `RefreshCardAsync` | 调用引擎读取并执行 `card.ShowState` |
| `OnCardValueChanged` | 高风险确认、设置 Busy、调用应用、状态反馈、Info 弹窗和最终回读 |
| `ShowInfoDialog` | 用只读多行 TextBox 显示信息，支持复制和关闭 |
| `ConfirmHighRisk` | 高风险 Yes/No 对话框，默认按钮为“否” |
| `SetStatus` | 更新状态栏文本；失败使用红色 |
| `HintFor` | 提供分类级说明文字 |
| `NavItem` | 私有记录，保存分类与导航标签并重写 `ToString` |

布局特征：

- 初始客户区 `1000×680`，最小尺寸 `880×560`。
- 左侧固定约 210 像素导航，右侧垂直卡片流。
- 卡片切换采用销毁并重建，不是长期保留八个页面。
- 分类中每张卡片独立异步回读，避免串行等待所有读取完成后才显示页面。

### 9.3 调整项卡片：`TweakCard`

源码：[TweakCard.cs](../src/Win11EasyConfig.App/Controls/TweakCard.cs)。

| 成员 | 说明 |
| --- | --- |
| 构造函数 | 根据 `ITweak` 创建标题、描述、状态标签及一种操作控件 |
| `ValueChanged` | 将用户操作统一转换为 `TweakValue` 并上交给 MainForm |
| `Tweak` | 暴露卡片对应的调整项 |
| `SetBusy` | 禁用 Toggle、ComboBox、Action Button；当前未禁用 NumericUpDown |
| `ShowState` | 显示后端状态并同步控件值；`_suppress` 防止回显再次触发应用 |
| `LayoutContent` | 根据卡片宽度和控件类型计算文本及操作控件位置 |
| `OnPaint` | 绘制浅色边框 |
| `OnToggleChanged` | 提交 `TweakValue.On/Off` |
| `OnChoiceChanged` | 将选中索引映射回 `Options[i].Value` |
| `OnNumberChanged` | 将数值以不变文化转换为字符串提交 |
| `OnActionClick` | 提交 `TweakValue.None` |

控件映射：

| `TweakKind` | 控件 | 附加行为 |
| --- | --- | --- |
| Toggle | `ToggleSwitch` | 52×28 自绘开关 |
| Choice | `ComboBox` | `DropDownList`，宽 180 |
| Number | `NumericUpDown` | 从 `NumberTweak` 读取范围和默认值 |
| Action | `Button` | `InfoTweak` 显示“查看”，其他显示“执行” |

风险展示：High 添加红色“[高风险]”，Medium 添加棕色“[谨慎]”，Low 不添加标记。

### 9.4 自绘开关：`ToggleSwitch`

源码：[ToggleSwitch.cs](../src/Win11EasyConfig.App/Controls/ToggleSwitch.cs)。

- 继承 `Control`，启用双缓冲和自绘。
- `Checked` 属性变更时重绘并触发 `CheckedChanged`。
- 支持鼠标点击、空格键、悬停颜色和焦点虚线框。
- `OnPaint` 使用 `GraphicsPath` 绘制圆角轨道及圆形滑块。
- 禁用状态使用灰色，开启状态使用蓝色。
- `RoundRect` 通过四段圆弧构建圆角矩形路径。

---

## 10. 关键运行流程

### 10.1 应用启动

```text
Program.Main
  ├─ 创建命名 Mutex
  │   └─ 非首个实例 → 提示并退出
  ├─ ApplicationConfiguration.Initialize
  └─ Application.Run(MainForm)
       ├─ new ShellProcessRunner
       ├─ new Win32RegistryService
       ├─ new ScServiceManager(runner)
       ├─ new TweakContext(...)
       ├─ new SnapshotStore(%LOCALAPPDATA%\Win11EasyConfig\snapshots)
       ├─ new TweakEngine(...)
       ├─ BuildLayout
       └─ LoadNavigation → 默认选择第一个分类
```

### 10.2 分类切换

```text
ListBox.SelectedIndexChanged
  → OnNavSelectionChanged
  → RenderCategory(category)
       ├─ 更新分类标题和 HintFor 文本
       ├─ Dispose 旧卡片
       ├─ CatalogRegistry.InCategory(category)
       ├─ 为每个 ITweak new TweakCard
       ├─ 绑定 card.ValueChanged → OnCardValueChanged
       ├─ 异步 RefreshCardAsync(card)
       └─ RelayoutCards
```

### 10.3 普通设置应用

```text
用户改变开关 / 下拉 / 数值
  → TweakCard.ValueChanged(TweakValue)
  → MainForm.OnCardValueChanged
       ├─ High 风险：ConfirmHighRisk；取消则重新回读
       ├─ card.SetBusy(true)
       ├─ TweakEngine.ApplyAsync
       │    ├─ Capture 快照
       │    ├─ 具体 Tweak 写注册表或执行命令
       │    └─ 按 Kind 回读 / 校验
       ├─ SetStatus 显示结果
       ├─ finally: card.SetBusy(false)
       └─ RefreshCardAsync 再次显示真实状态
```

### 10.4 信息查看

```text
点击“查看”
  → InfoTweak.ApplyAsync
  → 对应 BuildXxxInfo 采集器
  → ApplyResult.Ok(完整文本)
  → MainForm.ShowInfoDialog
       ├─ 只读多行文本展示
       └─ 可复制到剪贴板
```

---

## 11. 依赖关系与外部系统边界

### 11.1 项目与包依赖

| 来源 | 依赖 | 说明 |
| --- | --- | --- |
| `Win11EasyConfig.App` | `Win11EasyConfig.Core` | 唯一 ProjectReference |
| App | `System.Windows.Forms`、`System.Drawing` | WinForms 与绘图 API，由 .NET Windows Desktop 提供 |
| Core | `Microsoft.Win32.Registry` | Windows 注册表 API |
| Core | `System.Diagnostics.Process` | 外部命令执行 |
| Core | `System.Net.NetworkInformation` | 网卡、IPv4、网关和 DNS 采集 |
| Core | `System.Runtime.InteropServices` | `kernel32.dll` P/Invoke 与结构封送 |
| 两项目 | 其他 BCL | IO、Text、Globalization、Runtime 等 |

两个 `.csproj` 均未声明 `PackageReference`，因此没有独立第三方 NuGet 运行时依赖。发布目录中的大量 DLL 属于 .NET 自包含运行时和 Windows Desktop 组件，不应据此误判为手工引入的第三方包。

### 11.2 外部命令依赖

| 程序 | 使用位置 | 用途 |
| --- | --- | --- |
| `taskkill.exe` | System | 终止 explorer.exe |
| `ie4uinit.exe` | Explorer | 刷新图标缓存 |
| `ipconfig.exe` | Privacy | 刷新 DNS 缓存 |
| `sc.exe` | Performance、`ScServiceManager` | 服务配置、查询和启停 |
| `powercfg.exe` | Performance、Tools | 关闭休眠、生成电池报告 |
| `winget.exe` | Apps、Tools | 卸载 OneDrive、批量升级应用 |
| `cmd.exe` | Apps、Tools | Shell 跳转及组合命令 |
| `devmgmt.msc` | Tools | 设备管理器 |
| `dism.exe` | Tools | 组件存储健康检查 |
| `sfc.exe` | Tools | 系统文件只读校验 |
| `netsh.exe` | Tools | Winsock 重置 |
| `cleanmgr.exe` | Tools | 磁盘清理界面 |

这些程序依赖目标 Windows 环境可用。`winget.exe` 尤其可能因系统版本、App Installer 安装状态或组织策略而不可用；此类失败通过进程启动异常或非零退出码反馈。

### 11.3 外部状态与数据落点

| 边界 | 读取 | 写入 |
| --- | --- | --- |
| HKCU / HKLM 注册表 | 调整项状态、OS 信息 | Registry / Choice / Number 调整项 |
| 文件系统 | 磁盘信息、既有快照判断 | 首份 `.snap`、电池报告由 powercfg 生成 |
| 网络配置 | 网卡、IPv4、网关、DNS | Winsock 重置由 netsh 执行 |
| 外部进程 | stdout、stderr、退出码 | 启动或终止命令 |
| Windows 服务 | `ScServiceManager` 查询能力 | SysMain 禁用；通用服务启停能力 |
| 剪贴板 | 无 | 用户点击“复制”时写入信息文本 |

项目自身没有 HTTP 客户端、云端配置、账户系统或遥测上传代码；某些被调用的 Windows/winget 命令可能自行联网。

---

## 12. 构建、发布与运行

### 12.1 环境要求

| 场景 | 要求 |
| --- | --- |
| 源码构建 | Windows、支持 `.slnx` 的 .NET 10 SDK |
| 发布架构 | x64；项目固定 `RuntimeIdentifier=win-x64` |
| 开发运行 | .NET 10 Desktop 构建环境，管理员权限 |
| 单文件成品运行 | 无需另装 .NET 运行时；仍需满足 .NET 10 支持的操作系统要求 |
| 实际使用 | 建议 Windows 11 x64；大量 HKLM 和系统命令要求管理员权限 |

[app.manifest](../src/Win11EasyConfig.App/app.manifest) 声明了 Windows 10/11 与 Windows 8.1 兼容 ID，但这只是 manifest 声明，不等于项目已验证所有系统版本。项目目标与功能主要面向 Windows 11。

### 12.2 还原与构建

在仓库根目录执行：

```powershell
# 还原项目依赖
dotnet restore .\Win11EasyConfig.slnx

# Debug 构建
dotnet build .\Win11EasyConfig.slnx -c Debug

# Release 构建
dotnet build .\Win11EasyConfig.slnx -c Release
```

`build.ps1` 会优先使用 `C:\CodePath\dotnet\dotnet.exe`，不存在时回退到 PATH 中的 `dotnet`。日常命令也可按本机 SDK 位置临时设置：

```powershell
$env:DOTNET_ROOT = 'C:\CodePath\dotnet'
$env:PATH = "C:\CodePath\dotnet;$env:PATH"
```

### 12.3 从源码运行

```powershell
dotnet run --project .\src\Win11EasyConfig.App\Win11EasyConfig.App.csproj -c Debug
```

应用清单要求管理员权限，运行时会出现 UAC 提示。也可在 IDE 中以管理员身份启动 App 项目。

### 12.4 一键发布

```powershell
# 默认 Release，自包含单文件
.\build.ps1

# 发布后启动
.\build.ps1 -Run

# 显式指定配置
.\build.ps1 -Configuration Release
```

脚本实际执行的核心命令为：

```powershell
dotnet publish .\src\Win11EasyConfig.App\Win11EasyConfig.App.csproj -c Release
```

RID、自包含、单文件、压缩和不裁剪等属性已经写入 App 项目文件，无需在命令行重复指定。

默认产物：

```text
src\Win11EasyConfig.App\bin\Release\net10.0-windows\win-x64\publish\Win11EasyConfig.exe
```

发布属性来源：

- `SelfContained=true`：目标机无需预装 .NET。
- `PublishSingleFile=true`：打包为单文件。
- `IncludeNativeLibrariesForSelfExtract=true`：原生库随包自解压。
- `EnableCompressionInSingleFile=true`：压缩单文件内容。
- `PublishTrimmed=false`、`PublishAot=false`：不裁剪、不生成 Native AOT。
- `StripSymbols=true`：发布时移除符号。

### 12.5 用户操作方式

1. 以管理员权限启动 `Win11EasyConfig.exe`。
2. 从左侧选择分类。
3. 等待卡片显示当前状态。
4. 修改开关、选择档位、调整数值，或点击“执行”/“查看”。
5. 高风险项先阅读确认框；默认选择“否”。
6. 在底部状态栏查看结果。
7. 需要恢复时查看 `%LOCALAPPDATA%\Win11EasyConfig\snapshots`；当前须人工解释和恢复快照。

---

## 13. 扩展开发指南

### 13.1 在已有分类中新增调整项

通常只需编辑对应 `Catalog/XxxTweaks.cs`，在 `All` 数组中按期望显示顺序加入一个实例。`CatalogRegistry.All` 已引用该数组，无需另改 UI 或引擎。

注册表开关示例：

```csharp
new RegistryTweak(
    "explorer.example-toggle",       // 全局唯一 ID，同时用于快照文件名
    TweakCategory.Explorer,
    "示例开关",
    "说明修改内容、生效条件与可能代价。",
    RiskLevel.Low,
    RegScope.CurrentUser,
    @"Software\Example\Path",
    "ExampleValue",
    onValue: "1",
    offValue: "0")
```

多选 DWORD 示例：

```csharp
new ChoiceTweak(
    "performance.example-choice",
    TweakCategory.Performance,
    "示例档位",
    "说明每个档位的实际影响。",
    RiskLevel.Medium,
    RegScope.LocalMachine,
    @"SYSTEM\Example\Path",
    "ExampleMode",
    new TweakOption("关闭（0）", "0"),
    new TweakOption("开启（1）", "1"))
    .AsDword()
```

新增前应确认：

- ID 在 `CatalogRegistry.All` 中唯一。
- 分类、风险和交互类型正确。
- 注册表根键、完整路径、值名、真实值类型及开关语义已经核实。
- 需要管理员写入的项目已在说明中标注影响。
- 新命令有明确退出码语义，并考虑 90 秒超时是否足够。
- 新增高风险项会自动获得二次确认，不需要增加 UI 特判。

### 13.2 新增分类

需要同步修改以下位置：

1. 在 `TweakCategory` 中增加枚举成员。
2. 新建 `Catalog/XxxTweaks.cs`，暴露 `IReadOnlyList<ITweak> All`。
3. 在 `CatalogRegistry.All` 的 Concat 链中注册。
4. 在 `CatalogRegistry.Categories` 中按期望导航顺序加入枚举。
5. 在 `CatalogRegistry.DisplayName` 中提供中文名。
6. 在 `MainForm.HintFor` 中提供分类提示；未提供时会落入默认“系统信息”文案。
7. 增加对应分类说明文档并更新数量统计。

仅完成 Catalog 文件和 Concat 不足以让新分类完整出现在导航中，因为 `Categories` 使用显式数组而非反射或枚举自动遍历。

### 13.3 新增一种 Tweak 类型

1. 在 `Tweaks.cs` 中继承 `TweakBase` 或实现 `ITweak`。
2. 明确 `Kind`、`Options`、`Targets` 和读写语义。
3. 通过 `TweakContext` 访问系统服务，不直接实例化具体 Service。
4. 若需要新的 UI 交互，扩展 `TweakKind`、`TweakCard` 和 `SetBusy` / `ShowState`。
5. 若需要快照，准确声明所有 `RegistryTarget`。
6. 核对 `TweakEngine.ApplyAsync` 是否需要新增回读比较规则。
7. 为成功、失败、未设置、无法识别、权限不足和取消分别定义状态。

### 13.4 单元测试替换点

由于系统能力通过接口注入，可构造：

```csharp
var context = new TweakContext(
    fakeRegistry,
    fakeProcessRunner,
    fakeServiceManager);

var engine = new TweakEngine(context, new SnapshotStore(tempDirectory));
```

建议优先测试：

- 开值/关值反向映射和字符串/DWORD 分支。
- Choice 未识别值、非法提交值与 `AsDword`。
- Number 边界值、非整数和越界。
- Composite 中途失败是否停止后续子项。
- 快照只创建一次且不被第二次应用覆盖。
- Toggle 回读一致、不一致与异常分类。
- Command 的退出码、输出截断、取消和超时。
- UI 层以外的 Catalog ID 唯一性、分类归属和风险数量。

---

## 14. 错误处理、安全与状态约定

### 14.1 风险等级行为

| 等级 | UI 表现 | 执行前确认 |
| --- | --- | --- |
| Low | 普通标题 | 无 |
| Medium | “[谨慎]”及棕色标题 | 无独立确认框 |
| High | “[高风险]”及红色标题 | 必须 Yes/No 确认，默认“否” |

高风险取消后不会调用引擎，而是重新读取卡片状态并显示“已取消”。

### 14.2 管理员与系统策略

- App 清单强制 `requireAdministrator`，即使某些 HKCU 项本身不需要提权，整个进程仍以管理员身份运行。
- 写 HKLM、修改 Defender/UAC/LSA、执行服务与网络命令都可能受权限和策略影响。
- 写入 API 成功不代表系统消费者一定接受配置；组策略、篡改防护、UCPD 或安全软件可能造成回读不一致。
- 引擎对 Toggle 提供明确回读不一致消息，其他类型仍应结合最终界面状态与实际系统行为判断。

### 14.3 状态回显与重复事件

- `TweakCard.ShowState` 使用 `_suppress`，防止程序设置控件值时再次触发 `ValueChanged`。
- `MainForm` 每次应用完成后重新读取状态，不只显示用户刚提交的值。
- `TweakState.Unknown` 用于未写入、未识别、动作项和读取失败等场景；调用方需结合 `Display` 与 `Error` 区分。
- `ApplyResult.Verified` 不应被当作通用“所有类型均已验证”标志。

### 14.4 取消、超时与线程

- Tweak 和引擎 API 均接收 `CancellationToken`。
- MainForm 当前调用没有传入显式取消令牌，页面切换也没有取消正在进行的读取。
- Command 固定 90 秒超时，Runner 默认 60 秒。
- 超时或取消会尝试终止整个子进程树。
- Core 使用 `ConfigureAwait(false)`，MainForm 使用 `ConfigureAwait(true)` 回到 WinForms UI 上下文更新控件。
- `OnCardValueChanged` 是典型 WinForms `async void` 事件入口；引擎负责应用阶段的主要异常转换。

### 14.5 快照安全边界

- 快照只覆盖声明在 `Targets` 中的注册表值。
- 命令造成的文件、服务、网络或应用变化不会自动快照。
- 快照文件只写一次，不代表每次操作前的最新值。
- 当前没有自动回滚、快照导入或还原确认流程。
- 对 OneDrive 卸载、Winsock 重置、关闭休眠等动作，应按对应系统命令另行准备恢复方法。

---

## 15. 测试现状与实现边界

### 15.1 当前测试与交付状态

- 解决方案仅包含 App 和 Core，未包含独立测试项目。
- 本文基于静态源码分析，不代表已执行全部 66 个调整项，也不代表已在所有 Windows 版本上验证。
- 对注册表、Defender、服务、网络、应用卸载等操作的验证应使用可恢复测试环境。
- 既有 README 中的编译结果是历史说明；当前变更后应重新执行 Release 构建和必要的人工验证。

### 15.2 阅读源码时需注意的实际行为

| 主题 | 当前实现边界 |
| --- | --- |
| Choice / Number 校验 | 引擎会回读，但不比较回读值与提交值，`Verified` 保持 false |
| Number Busy | `TweakCard.SetBusy` 未禁用 `NumericUpDown` |
| Action 状态 | 不保存持久状态，不做回读；成功主要依据退出码或采集器是否完成 |
| 快照恢复 | 只有保存能力，没有自动恢复能力 |
| 服务管理 | 通用 `IServiceManager` 已注册但内置目录未直接使用；其同步方法会等待进程 |
| SysMain 停止 | 当前命令只设置启动类型为 disabled，成功消息也说明重启后彻底不再加载；并未额外执行 `sc stop` |
| 重启资源管理器 | 当前命令是 `taskkill /f /im explorer.exe`，未显式执行第二条 `start explorer.exe` |
| 外部命令输出 | 成功结果通常只显示声明的成功消息；完整 stdout/stderr 主要在失败消息中截取前 300 字符 |
| 页面异步读取 | 没有分类切换取消机制，自定义扩展时应避免让已完成读取操作访问已释放卡片 |
| Registry 视图 | 未显式指定 `RegistryView.Registry64`，当前依靠 x64 发布进程使用对应视图 |

这些条目用于准确描述当前代码，不是对已执行测试的结论，也不应替代后续缺陷修复评审。

### 15.3 建议验证顺序

```powershell
# 1. 编译检查
dotnet build .\Win11EasyConfig.slnx -c Release

# 2. 发布检查
.\build.ps1

# 3. 启动检查
.\build.ps1 -Run
```

人工验证优先级建议：

1. 单实例、UAC、分类导航和卡片回读。
2. 低风险 HKCU Toggle、Choice、Number。
3. 快照文件生成及第二次应用不覆盖。
4. Action 的成功、非零退出码、超时和取消。
5. High 风险确认与取消路径。
6. 在隔离测试环境中验证 HKLM、服务、安全和网络项目。

---

## 16. 相关文档索引

| 文档 | 与本文的关系 |
| --- | --- |
| [README.md](../README.md) | 项目入口、快速开始、架构概览和排错说明 |
| [重构技术方案.md](重构技术方案.md) | 逆向背景、架构决策、契约与发布方案 |
| [值类型核查表.md](值类型核查表.md) | REG_SZ / REG_DWORD 类型核查 |
| [分类说明索引](分类说明/README.md) | 八类调整项的阅读入口 |
| [01-System.md](分类说明/01-System.md) | 系统与任务栏逐项键值说明 |
| [02-Explorer.md](分类说明/02-Explorer.md) | 文件资源管理器逐项键值说明 |
| [03-Privacy.md](分类说明/03-Privacy.md) | 隐私与数据逐项键值说明 |
| [04-Performance.md](分类说明/04-Performance.md) | 性能与内核逐项键值说明 |
| [05-Security.md](分类说明/05-Security.md) | 安全组件逐项键值说明 |
| [06-Apps.md](分类说明/06-Apps.md) | 应用管理逐项键值说明 |
| [07-Tools.md](分类说明/07-Tools.md) | 工具集命令与恢复说明 |
| [08-Info.md](分类说明/08-Info.md) | 系统信息采集说明 |

本文负责回答“**代码如何组织、如何运行、如何扩展**”；分类说明负责回答“**某个具体按钮修改哪个键、写入什么值、如何恢复**”。两者应结合使用。
