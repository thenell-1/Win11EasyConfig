# Win11EasyConfig（Windows 11 轻松设置 · 重构版）

> 对 `Windows11轻松设置.exe`（原版为 64 位 .NET Framework WinForms、单文件、事件处理器里直接写注册表与命令行）
> 的完整重构。工程按 **.NET 10 + WinForms + 自包含单文件** 落地，UI 与调整项数据彻底分离，
> 新增一个按钮 = 新增一段声明式数据，不改界面、不改引擎。
>
> **当前规模：8 个分类 / 8 个独立分类文件 / 66 个调整项 / 编译 0 错误。**

---

## 目录

- [文档地图（docs/ 导航）](#文档地图)
- [1. 这个工程解决什么问题](#1-这个工程解决什么问题)
- [2. 快速开始](#2-快速开始)
- [3. 目录结构](#3-目录结构)
- [4. 架构设计](#4-架构设计)
- [5. 按钮分类分文件规范（核心约定）](#5-按钮分类分文件规范核心约定)
- [6. 调整项全量清单](#6-调整项全量清单)
- [7. 六种 Tweak 类型](#7-六种-tweak-类型)
- [8. 引擎执行流程](#8-引擎执行流程)
- [9. 界面层说明](#9-界面层说明)
- [10. 构建与发布](#10-构建与发布)
- [11. 关于 WinForms + Native AOT](#11-关于-winforms--native-aot)
- [12. 风险分级与安全边界](#12-风险分级与安全边界)
- [13. 扩展指南](#13-扩展指南)
- [14. 排错手册](#14-排错手册)
- [15. 进度与路线图](#15-进度与路线图)
- [16. 附录](#16-附录)

---

## 文档地图

工程文档按「总览 / 方案 / 逐项说明 / 核查」四层拆分，避免单文件无限膨胀。**按钮与调整项按分类各占一个文件**，与本仓库 `Catalog/XxxTweaks.cs` 一一对应。

| 层 | 文档 | 内容 | 什么时候读 |
| --- | --- | --- | --- |
| 总览 | [README.md](README.md)（本文） | 定位、构建、架构、分类规范、全量清单、排错 | 第一次接触这个工程 |
| 方案 | [docs/重构技术方案.md](docs/重构技术方案.md) | 逆向方法、ADR、数据契约、引擎、AOT 核查、测试与风险 | 要改架构、要交接 |
| 索引 | [docs/分类说明/README.md](docs/分类说明/README.md) | 8 个分类文档的总入口与阅读顺序 | 想找某一类 |
| 逐项 | [docs/分类说明/01-System.md](docs/分类说明/01-System.md) | 系统与任务栏，8 项 | 改任务栏 |
| 逐项 | [docs/分类说明/02-Explorer.md](docs/分类说明/02-Explorer.md) | 资源管理器，10 项 | 改文件浏览行为 |
| 逐项 | [docs/分类说明/03-Privacy.md](docs/分类说明/03-Privacy.md) | 隐私，8 项 | 关回传/推荐 |
| 逐项 | [docs/分类说明/04-Performance.md](docs/分类说明/04-Performance.md) | 性能，8 项 | 调响应速度 |
| 逐项 | [docs/分类说明/05-Security.md](docs/分类说明/05-Security.md) | 安全，8 项（高风险最多） | 动防护项前必读 |
| 逐项 | [docs/分类说明/06-Apps.md](docs/分类说明/06-Apps.md) | 应用与系统组件，8 项 | 处理预装应用 |
| 逐项 | [docs/分类说明/07-Tools.md](docs/分类说明/07-Tools.md) | 维护工具与入口，9 项 | 要跑 DISM/SFC/清理 |
| 逐项 | [docs/分类说明/08-Info.md](docs/分类说明/08-Info.md) | 系统信息（只读），7 项 | 采集排障信息 |
| 核查 | [docs/值类型核查表.md](docs/值类型核查表.md) | `REG_SZ` / `REG_DWORD` 待核查项与批量修复建议 | 出现「改了没反应」 |

每个分类文档统一四段结构：**分类定位 → 速查表 → 逐项详解 → 分类注意事项**。逐项详解里每项给出交互类型、风险级别、作用域、完整键路径、值名、值类型、开/关写入值（或档位-值对照表）与还原方法。

---

## 1. 这个工程解决什么问题

### 1.1 原版的结构性问题

原版 exe（产品名 `Win11EasyConfig`）功能覆盖任务栏、资源管理器、隐私、性能、安全、应用、工具、信息共 10 个页签，
但代码组织方式让任何维护都极其昂贵：

| 问题 | 具体表现 | 后果 |
| --- | --- | --- |
| 逻辑与界面耦合 | 每个按钮的 `Click` 事件里直接拼注册表路径与命令行字符串 | 想改一项设置必须先在几千行里找到那个事件处理器 |
| 无法回读状态 | 界面勾选状态只存在控件的 `Checked` 里，重启后一律显示默认值 | 用户无法知道某项到底有没有生效 |
| 无风险分级 | 一键关闭 Defender、关闭 DEP 与"显示文件扩展名"用同一种交互 | 高危操作没有任何阻力 |
| 无法复用 | 同一段注册表写入被复制到多个按钮里，写法各不相同 | 修一处 bug 要修 N 处 |
| 无法测试 | 所有副作用都发生在 UI 线程的事件里 | 只能靠人工点 |

### 1.2 重构后的形态

把"一项设置是什么"与"怎么显示、怎么写"拆成两层：

```
声明（数据）  Catalog/SystemTweaks.cs 等 8 个文件
      ↓  编译期确定的静态数组
装配（注册）  CatalogRegistry.All
      ↓
执行（引擎）  TweakEngine.ApplyAsync → ITweak → Win32Services
      ↓
投影（界面）  MainForm 左侧导航 + 右侧卡片流
```

由此得到的直接收益：

- **新增一项设置**：只在对应分类文件里加一个对象，不动 UI、不动引擎。
- **状态真实**：界面显示的永远是注册表/系统的回读值，不是"我以为写进去了"。
- **失败可见**：写入后回读不一致会明确报"写入成功但返回不一致（当前: xxx）"，而不是静默无效。
- **可回滚**：写入前把原值落到快照文件，出问题能人工还原。
- **可替换 UI**：Core 层零 WinForms 依赖，将来换 WinUI 3 只替换 App 工程。

### 1.3 一句话定位

> 这不是"把原版按钮换个皮肤"，而是把原版的点击事件逆向成**可回读、可分风险、可声明式扩展的设置项模型**。

---

## 2. 快速开始

### 2.1 前置条件

| 项 | 要求 | 说明 |
| --- | --- | --- |
| 操作系统 | Windows 10 1809+ / Windows 11 | `app.manifest` 声明了 `longPathAware`，Win8.1 亦在兼容列表 |
| SDK | .NET 10 SDK | 本机装在 `C:\CodePath\dotnet`，**不改系统 dotnet**，用绝对路径或临时 PATH 调用 |
| 权限 | 管理员 | 清单要求 `requireAdministrator`，因为大量项写 `HKLM` |
| 架构 | win-x64 | 自包含发布绑定 RID，不做 AnyCPU |

### 2.2 构建

```powershell
# 方式一：临时把本地 SDK 放进当前会话 PATH（推荐）
$env:DOTNET_ROOT = 'C:\CodePath\dotnet'
$env:PATH = "C:\CodePath\dotnet;$env:PATH"
cd C:\CodePath\Win11EasyConfig

# 日常编译（Debug，快速验证语法与类型）
dotnet build -c Debug

# Release 编译（等价于发布前检查）
dotnet build -c Release -v q
```

当前状态：`Release` 编译 **0 错误**，仅 1 条与功能无关的警告 `WFO0003`（见 [14. 排错手册](#14-排错手册)）。

### 2.3 发布单文件 exe

```powershell
.\build.ps1
```

`build.ps1` 做的事：切到 Release、指定 `-r win-x64`、`--self-contained true`、
`-p:PublishSingleFile=true`、关闭裁剪，最后把产物路径打印出来。

产物：`src\Win11EasyConfig.App\bin\Release\net10.0-windows\win-x64\publish\Win11EasyConfig.exe`
实测体积 **约 47 MB**（自包含 + 单文件压缩，目标机无需安装 .NET 运行时）。

### 2.4 运行

双击产物即可。首次启动会被 UAC 拦一下（提权是必需，不是可选项）。
启动后左侧导航切换分类，右侧是该分类的卡片流，底部状态栏显示每次操作的结果。

---

## 3. 目录结构

```
Win11EasyConfig/
├─ Win11EasyConfig.slnx                  解决方案（.NET 10 新 slnx 格式，纯 XML）
├─ Directory.Build.props                 所有项目共享的编译属性（语言版本/Nullable/全局化/AOT 分析器）
├─ build.ps1                             一键自包含单文件发布
├─ README.md                             本文档
├─ docs/
│  └─ 重构技术方案.md                    逆向结论、架构决策记录、接口契约、AOT 核查表
└─ src/
   ├─ Win11EasyConfig.Core/              ★ 纯逻辑层：不引用 WinForms，可单测、可换 UI
   │  ├─ Win11EasyConfig.Core.csproj     net10.0-windows，无 UI 依赖
   │  ├─ Models.cs                       8 个枚举与 6 个数据模型（见 7.1）
   │  ├─ Abstractions.cs                 4 个接口 + TweakContext（依赖注入容器）
   │  ├─ Tweaks.cs                       基类 Tweak + 6 种实现
   │  ├─ Engine/
   │  │  └─ TweakEngine.cs               TweakEngine + SnapshotStore
   │  ├─ Services/
   │  │  └─ Win32Services.cs             Win32RegistryService / ShellProcessRunner / ScServiceManager
   │  └─ Catalog/                        ★ 按钮目录：一个分类一个文件（第 5 章的核心）
   │     ├─ CatalogRegistry.cs           显式注册总表（All / Categories / DisplayName）
   │     ├─ SystemTweaks.cs              系统与任务栏        8 项
   │     ├─ ExplorerTweaks.cs            文件资源管理器     10 项
   │     ├─ PrivacyTweaks.cs             隐私与数据          8 项
   │     ├─ PerformanceTweaks.cs         性能与内核          8 项
   │     ├─ SecurityTweaks.cs            安全组件            8 项
   │     ├─ AppTweaks.cs                 应用管理            8 项
   │     ├─ ToolsTweaks.cs               工具集              9 项
   │     └─ InfoTweaks.cs                系统信息（只读）     7 项
   └─ Win11EasyConfig.App/               仅 UI 层：WinForms 宿主
      ├─ Win11EasyConfig.App.csproj      UseWindowsForms，自包含单文件
      ├─ Program.cs                      单实例互斥 + ApplicationConfiguration.Initialize()
      ├─ app.manifest                    requireAdministrator + PerMonitorV2 + longPathAware
      ├─ MainForm.cs                     左侧导航 + 右侧卡片流 + 底部状态栏 + 信息弹窗
      └─ Controls/
         ├─ ToggleSwitch.cs              自绘开关（键盘可达，[DefaultValue] 消除 WFO1000）
         └─ TweakCard.cs                 单项卡片：标题 / 说明 / 状态 / 控件（按 Kind 分支）
```

### 3.1 各文件职责一览

| 文件 | 只做一件事 | 不该做的事 |
| --- | --- | --- |
| `Models.cs` | 定义枚举与不可变数据模型 | 不含任何逻辑、不引用 `Microsoft.Win32` |
| `Abstractions.cs` | 定义 4 个能力接口与 `TweakContext` | 不含具体实现 |
| `Tweaks.cs` | 定义 `ITweak` 契约与 6 种实现 | 不决定"界面上长什么样" |
| `Catalog/*.cs` | 纯声明：每项设置的 id、标题、说明、键位、选项、风险 | **不含分支逻辑、不写循环、不调用服务** |
| `CatalogRegistry.cs` | 把 8 个分类文件拼成一张表 | 不重复声明具体项 |
| `TweakEngine.cs` | 读 → 快照 → 写 → 回读校验 | 不关心界面控件类型 |
| `Win32Services.cs` | 注册表 / 子进程 / 服务三件套的唯一落地实现 | 不包含业务判断 |
| `MainForm.cs` | 导航、装配卡片、确认、状态栏、信息弹窗 | 不直接写注册表 |
| `TweakCard.cs` | 按 `TweakKind` 生成对应控件并回传值 | 不执行任何设置 |

---

## 4. 架构设计

### 4.1 分层与依赖方向

```
+------------------------------+
|  Win11EasyConfig.App         |  WinForms：Form / Panel / 自绘控件
|  MainForm, TweakCard,        |  只依赖 Core 的公共类型
|  ToggleSwitch                |
+--------------+---------------+
               | 单向依赖（App → Core，Core 永不反向引用）
+--------------v---------------+
|  Win11EasyConfig.Core        |  无 UI 引用
|  Models / Abstractions       |
|  Tweaks / Engine / Services  |
|  Catalog（声明式数据）        |
+--------------+---------------+
               | 通过接口落到 Win32
+--------------v---------------+
|  HKLM / HKCU / sc.exe /      |
|  cmd.exe / winget.exe ...    |
+------------------------------+
```

**关键约束：Core 不引用 `System.Windows.Forms`。** 这不是洁癖，而是把"将来换 UI 框架"的成本从
"重写整个工程"降为"重写 App 工程"，因为调整项声明、执行管线、快照机制全在 Core 里，一行不用改。

### 4.2 一条单向管线

```
用户点卡片
   │
   ├─ 高风险？ → ConfirmHighRisk 二次确认（取消则回读原值，界面不变）
   │
   ▼
TweakEngine.ApplyAsync(tweak, value)
   │
   ├─ 1. SnapshotStore.Capture   写入前把原值落盘（同名只写一次，永远保留最初值）
   ├─ 2. tweak.ApplyAsync        真正写注册表 / 起子进程
   ├─ 3. Kind == Action ?        直接返回结果，不做回读（一次性动作没有"当前值"）
   └─ 4. tweak.ReadAsync         回读并与期望值比对
            ├─ 一致   → ApplyResult(Success=true, Verified=true, "已生效（返回一致）")
            └─ 不一致 → ApplyResult(Success=false, "写入成功但返回不一致（当前: xxx）")
   │
   ▼
MainForm 刷新：卡片 ShowState(回读值) + 状态栏显示结果
```

**为什么显示回读值而不是用户点击的值**：注册表被组策略、UCPD、驱动的"值类型不匹配"覆盖时，
写入会返回成功但系统不认。以回读值为准，才能把"点了没反应"从玄学变成可读的错误。

### 4.3 四个关键设计

| 设计 | 解决的问题 | 落点 |
| --- | --- | --- |
| 声明式 Tweak | 加一项设置 = 加一个对象，不碰 UI | `Catalog/*.cs` |
| 回读校验 | "点了没反应"变成可见失败原因 | `TweakEngine.ApplyAsync` 第 4 步 |
| 写入前快照 | 出问题可人工还原，不必凭记忆猜原值 | `SnapshotStore.Capture` |
| 风险分级 | High 强制二次确认，Medium 在卡片上标注 | `RiskLevel` + `MainForm.ConfirmHighRisk` |

### 4.4 依赖注入方式：手写容器，不用 DI 框架

`TweakContext` 把三样能力打包：

```csharp
public sealed class TweakContext
{
    public IRegistryService Registry { get; }
    public IProcessRunner Process { get; }
    public IServiceManager Services { get; }
}
```

`MainForm` 启动时构造一份：

```csharp
var context = new TweakContext(
    new Win32RegistryService(),
    new ShellProcessRunner(),
    new ScServiceManager());
_engine = new TweakEngine(context, new SnapshotStore(snapshotDirectory));
```

**为什么不用 `Microsoft.Extensions.DependencyInjection`**：
1. 只有 3 个服务、1 个引擎，手写可读性更高；
2. DI 框架依赖反射构造，将来真上 AOT 需要额外源生成器配置，多一层不必要风险；
3. 单测时直接 `new TweakContext(fakeRegistry, fakeProcess, fakeServices)`，比配置容器更快。

---

## 5. 按钮分类分文件规范（核心约定）

这一章是全程硬约定：**一个界面分类 = 一个 `.cs` 文件 = 一个静态类 = 一个 `All` 列表**。
不允许出现"某分类的项散落在两个文件"或"一个文件塞两个分类"。

### 5.1 映射表（文件 ↔ 枚举 ↔ 界面页签）

| 界面页签 | `TweakCategory` 枚举值 | 文件 | 项数 | 该分类的操作对象 |
| --- | --- | --- | --- | --- |
| 系统 | `System` | `Catalog/SystemTweaks.cs` | 8 | 任务栏、开始菜单的外观与按钮 |
| 资源管理器 | `Explorer` | `Catalog/ExplorerTweaks.cs` | 10 | 文件浏览行为、图标缓存 |
| 隐私 | `Privacy` | `Catalog/PrivacyTweaks.cs` | 8 | 数据外发、搜索联网、P2P 上传 |
| 性能 | `Performance` | `Catalog/PerformanceTweaks.cs` | 8 | 内核调度、内存、预读、休眠 |
| 安全 | `Security` | `Catalog/SecurityTweaks.cs` | 8 | 组件防护、UAC、凭据、远程访问 |
| 应用 | `Apps` | `Catalog/AppTweaks.cs` | 8 | 内置组件、商店应用、winget 动作 |
| 工具 | `Tools` | `Catalog/ToolsTweaks.cs` | 9 | 一次性维护动作（检查/重置/清理） |
| 信息 | `Info` | `Catalog/InfoTweaks.cs` | 7 | 硬件与系统的只读采集 |
| **合计** | — | **8 个文件** | **66** | — |

### 5.2 文件骨架（所有分类文件必须长这样）

```csharp
using Win11EasyConfig.Core.Models;
using Win11EasyConfig.Core.Tweaks;

namespace Win11EasyConfig.Core.Catalog;

/// <summary>
/// XXX 分类的调整项（按钮分文件：一个分类一个文件）。
/// 本分类的操作对象是：<一句话说清这个分类管什么>。
/// </summary>
public static class XxxTweaks
{
    // 注册表路径集中用 private const 声明，避免同一路径在文件里散落多次
    private const string SomeKey = @"Software\Some\Path";

    public static IReadOnlyList<ITweak> All { get; } = new ITweak[]
    {
        new RegistryTweak(...),
        new ChoiceTweak(...),
        new CommandTweak(...),
    };
}
```

硬性约束：

1. 类名 = 文件名，`XxxTweaks`，`public static`；
2. 只有一个公开成员 `All`，类型固定 `IReadOnlyList<ITweak>`；
3. 数组元素顺序 = 界面上的展示顺序（同一个分类内，用户会按顺序从上往下看，把常用项放前）；
4. 路径常量写在文件顶部，注释里注明用途；
5. 分类内部用 `// ---- 子分组标题 ----` 划分逻辑段落（如"账户与登录""网络"），提升可读性。

### 5.3 注册规范：两行式接入

新建分类文件后，`CatalogRegistry.cs` 只改两处：

```csharp
public static IReadOnlyList<ITweak> All { get; } = SystemTweaks.All
    .Concat(ExplorerTweaks.All)
    .Concat(PrivacyTweaks.All)
    .Concat(PerformanceTweaks.All)
    .Concat(SecurityTweaks.All)
    .Concat(AppTweaks.All)
    .Concat(ToolsTweaks.All)
    .Concat(InfoTweaks.All)          // ← 新增分类在这里加一行
    .ToArray();
```

界面导航的显示名在 `CatalogRegistry.DisplayName`（switch 表达式）里加一行。
**不新增分类、只新增项时，注册这一步完全不需要改**——这正是分文件的核心收益。

### 5.4 ID 命名规范

| 规则 | 示例 | 说明 |
| --- | --- | --- |
| `分类前缀.短横线名` | `explorer.file-ext` | 前缀必须与分类一致 |
| 全小写、单词用 `-` 分隔 | `performance.memory-compression` | 不允许驼峰、下划线、中文 |
| 全局唯一 | — | id 同时是快照文件名，重复会互相覆盖 |
| 语义化、可读 | `security.wdigest-plaintext` | 不允许 `item1`、`test`、`new` |
| 不用数字后缀 | ❌ `privacy.telemetry2` | 语义变了就换名字，不要加数字 |

### 5.5 注册表值类型约定（极易踩坑）

`ChoiceTweak` 默认按 `REG_SZ` 读写；系统策略类键多为 `REG_DWORD`，必须显式声明：

```csharp
new ChoiceTweak(
    "performance.prefetcher",
    TweakCategory.Performance,
    "预读取策略",
    "...",
    RiskLevel.Medium,
    RegScope.LocalMachine,
    PrefetchParameters,
    "EnablePrefetcher",
    new TweakOption("禁用（0）", "0"),
    new TweakOption("仅应用预读（1）", "1"),
    new TweakOption("仅启动预读（2）", "2")).AsDword()      // ← 关键：链式声明 DWORD
```

**为什么是链式方法而不是构造参数**：构造参数一旦插在 `params TweakOption[] options` 之前，
所有只传选项列表的既有调用点都会把首个 `TweakOption` 误解为 `bool`，整片编译失败。
`AsDword()` 只影响该项自身，零迁移成本。

判断该不该加 `AsDword()` 的依据：写错类型的表现是"写入成功但系统不认"（回读能读到，但功能不生效）。
已知需要 DWORD 的项：`Win32PrioritySeparation`、`EnablePrefetcher`、`LetAppsRunInBackground`、
`ConsentPromptBehaviorAdmin`。

### 5.6 风险分级规范

| 级别 | 判定标准 | 界面行为 |
| --- | --- | --- |
| `Low` | 纯外观/纯读；最坏结果是显示不对，可手改回来 | 直接执行，无确认 |
| `Medium` | 会改变系统行为或资源占用；可恢复但需知道怎么恢复 | 卡片标注"谨慎"，仍直接执行 |
| `High` | 削弱安全防护、删除文件、改动网络栈或账户边界 | **强制二次确认**（默认按钮为"否"） |

判定口诀：**能不看文档就改回来 → Low；知道路径能改回来 → Medium；改回来可能要重装/重配 → High**。

### 5.7 描述文案规范（说明栏是给用户看的唯一解释）

每条 `description` 必须回答三个问题，缺一不可：

1. **改的是什么**（键名/命令 + 作用对象）；
2. **什么时候生效**（立即 / 重启资源管理器 / 重启系统 / 注销）；
3. **代价是什么**（关闭后失去什么、开启后占用什么）。

反面示例（禁止）：

- ❌ "优化系统性能"——没说是哪个键、没说起效条件、没说代价；
- ❌ "建议关闭"——没有理由的建议等于噪声。

正面示例（可照抄句式）：

> "关闭 Xbox Game Bar 的后台录制。开启时即使不录制也会常驻占用一部分 GPU 与磁盘写入，竞技类游戏建议关闭。"

### 5.8 分文件的收益量化

| 场景 | 单文件（原版风格） | 按分类分文件（本工程） |
| --- | --- | --- |
| 找"显示扩展名"在哪实现 | 在几千行事件处理器里搜索 | 打开 `ExplorerTweaks.cs`，看 `id` 就定位 |
| 新增一项隐私设置 | 改 UI、加事件、复制注册表写法 | 在 `PrivacyTweaks.cs` 末尾加一个对象 |
| 两个分类都想加"重启资源管理器" | 复制两遍代码 | 只放 `SystemTweaks.cs` 一次，其余分类引用同一 id |
| Code Review 看风险 | 需逐段读事件 | 只看 `RiskLevel.High` 出现的位置 |
| 删除某分类 | 在一堆事件里挑着删 | 删文件 + 删一行 Concat |

### 5.9 禁止事项（违反即视为破坏架构）

| 禁止 | 原因 |
| --- | --- |
| 在 `Catalog/*.cs` 里写 `if` / 循环 / `try-catch` | 声明文件必须可直接肉眼核对，逻辑一律进 Engine 或 Tweak 实现 |
| 在 `Catalog/*.cs` 里直接 `Registry.SetValue` | 绕过快照与回读，等于放弃本工程的全部保障 |
| 一个文件放两个 `TweakCategory` | 破坏"页签 ↔ 文件"的一一对应，导航会错位 |
| 用 `Assembly.GetTypes()` 扫描目录 | AOT 裁剪后返回空集，全部设置项消失 |
| 在 `MainForm` 里判断具体 `id` | UI 只认 `Kind` 与 `Risk`，不认具体项；一旦按 id 特判就再也换不了 UI |
| 把中文写进 `id` | id 是快照文件名与日志键，中文会导致跨机器/编码问题 |

---

## 6. 调整项全量清单

> 下表由源文件直接核对生成，共 **66 项**。`键位` 列中 `HKCU` = `RegScope.CurrentUser`，`HKLM` = `RegScope.LocalMachine`。

### 6.1 系统（`System` / `SystemTweaks.cs`，8 项）

> 逐项详解（键路径、写入值、还原方式、分类注意事项）：[docs/分类说明/01-System.md](docs/分类说明/01-System.md)
任务栏/开始菜单外观与按钮，多数即时生效。

| # | ID | 名称 | 类型 | 风险 | 键位 / 命令 |
| --- | --- | --- | --- | --- | --- |
| 1 | `system.taskbar-align` | 任务栏对齐方式 | Choice | Low | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`<br>`TaskbarAl` |
| 2 | `system.taskbar-combine` | 任务栏按钮合并 | Choice | Low | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`<br>`TaskbarGlomLevel` |
| 3 | `system.clock-seconds` | 时钟显示秒 | Registry | Low | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`<br>`ShowSecondsInSystemClock` |
| 4 | `system.widgets-button` | 显示小组件按钮 | Registry | Low | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`<br>`TaskbarDa` |
| 5 | `system.chat-button` | 显示聊天按钮 | Registry | Low | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`<br>`TaskbarMn` |
| 6 | `system.taskview-button` | 显示任务视图按钮 | Registry | Low | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`<br>`ShowTaskViewButton` |
| 7 | `system.start-recommendations` | 开始菜单推荐项 | Registry | Low | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`<br>`Start_IrisRecommendations` |
| 8 | `system.restart-explorer` | 重启资源管理器 | Command | Low | `taskkill.exe`<br>`/f /im explorer.exe` |

### 6.2 资源管理器（`Explorer` / `ExplorerTweaks.cs`，10 项）

> 逐项详解（键路径、写入值、还原方式、分类注意事项）：[docs/分类说明/02-Explorer.md](docs/分类说明/02-Explorer.md)
文件浏览行为，写键后需重开窗口或重启资源管理器。

| # | ID | 名称 | 类型 | 风险 | 键位 / 命令 |
| --- | --- | --- | --- | --- | --- |
| 1 | `explorer.file-ext` | 显示文件扩展名 | Registry | Low | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`<br>`HideFileExt` |
| 2 | `explorer.hidden-files` | 显示隐藏文件 | Registry | Low | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`<br>`Hidden` |
| 3 | `explorer.system-files` | 显示受保护的系统文件 | Registry | Medium | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`<br>`ShowSuperHidden` |
| 4 | `explorer.full-path` | 标题栏显示完整路径 | Registry | Low | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`<br>`FullPath` |
| 5 | `explorer.thumbnails` | 显示缩略图 | Registry | Low | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`<br>`IconsOnly` |
| 6 | `explorer.recent-files` | 记录最近使用的文件 | Registry | Low | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`<br>`Start_TrackDocs` |
| 7 | `explorer.frequent-folders` | 记录常用文件夹 | Registry | Low | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`<br>`Start_TrackProgs` |
| 8 | `explorer.launch-to-this-pc` | 打开位置为此电脑 | Registry | Low | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`<br>`LaunchTo` |
| 9 | `explorer.onedrive-policy` | 禁用 OneDrive 集成 | Registry | Medium | `HKLM\@"SOFTWARE\Policies\Microsoft\Windows\OneDrive`<br>`DisableFileSyncNGSC` |
| 10 | `explorer.refresh-icons` | 重建图标缓存 | Command | Medium | `ie4uinit.exe`<br>`-show` |

### 6.3 隐私（`Privacy` / `PrivacyTweaks.cs`，8 项）

> 逐项详解（键路径、写入值、还原方式、分类注意事项）：[docs/分类说明/03-Privacy.md](docs/分类说明/03-Privacy.md)
数据外发与搜索联网，多数即时生效。

| # | ID | 名称 | 类型 | 风险 | 键位 / 命令 |
| --- | --- | --- | --- | --- | --- |
| 1 | `privacy.advertising-id` | 允许广告 ID | Registry | Low | `HKCU\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo`<br>`Enabled` |
| 2 | `privacy.suggestions` | 开始菜单建议内容 | Registry | Low | `HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager`<br>`SubscribedContent-338388Enabled` |
| 3 | `privacy.app-launch-tracking` | 跟踪应用启动 | Registry | Low | `HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager`<br>`SubscribedContent-338389Enabled` |
| 4 | `privacy.search-history` | 记录设备搜索历史 | Registry | Low | `HKCU\Software\Microsoft\Windows\CurrentVersion\SearchSettings`<br>`IsDeviceSearchHistoryEnabled` |
| 5 | `privacy.bing-search` | 搜索框联网（Bing） | Registry | Medium | `HKCU\Software\Microsoft\Windows\CurrentVersion\Search`<br>`BingSearchEnabled` |
| 6 | `privacy.cloud-search` | 云端内容搜索 | Registry | Medium | `HKCU\SOFTWARE\Policies\Microsoft\Windows\Windows Search`<br>`AllowCloudSearch` |
| 7 | `privacy.delivery-optimization` | 传递优化 P2P 上传 | Registry | Medium | `HKLM\SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization`<br>`DODownloadMode` |
| 8 | `privacy.flush-dns` | 刷新 DNS 缓存 | Command | Low | `ipconfig.exe`<br>`/flushdns` |

### 6.4 性能（`Performance` / `PerformanceTweaks.cs`，8 项）

> 逐项详解（键路径、写入值、还原方式、分类注意事项）：[docs/分类说明/04-Performance.md](docs/分类说明/04-Performance.md)
内核与内存参数，标注需重启的项必须重启。

| # | ID | 名称 | 类型 | 风险 | 键位 / 命令 |
| --- | --- | --- | --- | --- | --- |
| 1 | `performance.menu-delay` | 菜单展开延迟 | Number | Low | `HKCU\Control Panel\Desktop`<br>`MenuShowDelay` |
| 2 | `performance.mouse-hover-time` | 鼠标悬停展开延迟 | Number | Low | `HKCU\Control Panel\Mouse`<br>`MouseHoverTime` |
| 3 | `performance.priority-separation` | 处理器调度偏好 | Choice | Medium | `HKLM\SYSTEM\CurrentControlSet\Control\PriorityControl`<br>`Win32PrioritySeparation` |
| 4 | `performance.prefetcher` | 预读取策略 | Choice | Medium | `HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters`<br>`EnablePrefetcher` |
| 5 | `performance.memory-compression` | 内存压缩 | Registry | Medium | `HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management`<br>`EnableMemCompression` |
| 6 | `performance.ntfs-last-access` | 禁用 NTFS 最后访问时间戳 | Registry | Medium | `HKLM\SYSTEM\CurrentControlSet\Control\FileSystem`<br>`NtfsDisableLastAccessUpdate` |
| 7 | `performance.sysmain-stop` | 停用 SysMain（原 SuperFetch） | Command | Medium | `sc.exe`<br>`config SysMain start= disabled` |
| 8 | `performance.hibernation-off` | 关闭休眠（删除 hiberfil.sys） | Command | High | `powercfg.exe`<br>`/h off` |

### 6.5 安全（`Security` / `SecurityTweaks.cs`，8 项）

> 逐项详解（键路径、写入值、还原方式、分类注意事项）：[docs/分类说明/05-Security.md](docs/分类说明/05-Security.md)
防护组件与账户边界，全部需确认。

| # | ID | 名称 | 类型 | 风险 | 键位 / 命令 |
| --- | --- | --- | --- | --- | --- |
| 1 | `security.smartscreen` | SmartScreen 应用检查 | Choice | Medium | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer`<br>`SmartScreenEnabled` |
| 2 | `security.autorun` | 禁用介质自动运行 | Registry | Medium | `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer`<br>`NoAutorun` |
| 3 | `security.defender-realtime` | Defender 实时保护 | Registry | High | `HKLM\SOFTWARE\Policies\Microsoft\Windows Defender\Real-Time Protection`<br>`DisableRealtimeMonitoring` |
| 4 | `security.uac-consent` | UAC 提权提示行为 | Choice | High | `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System`<br>`ConsentPromptBehaviorAdmin` |
| 5 | `security.lsa-protection` | LSA 进程保护（RunAsPPL） | Registry | High | `HKLM\SYSTEM\CurrentControlSet\Control\Lsa`<br>`RunAsPPL` |
| 6 | `security.wdigest-plaintext` | WDigest 明文凭据缓存 | Registry | High | `HKLM\SYSTEM\CurrentControlSet\Control\SecurityProviders\WDigest`<br>`UseLogonCredential` |
| 7 | `security.remote-desktop` | 允许远程桌面连接 | Registry | Medium | `HKLM\SYSTEM\CurrentControlSet\Control\Terminal Server`<br>`fDenyTSConnections` |
| 8 | `security.llmnr` | LLMNR 名称解析 | Registry | Medium | `HKLM\SOFTWARE\Policies\Microsoft\Windows NT\DNSClient`<br>`EnableMulticast` |

### 6.6 应用（`Apps` / `AppTweaks.cs`，8 项）

> 逐项详解（键路径、写入值、还原方式、分类注意事项）：[docs/分类说明/06-Apps.md](docs/分类说明/06-Apps.md)
组件与商店应用，注册表类需注销或重开应用。

| # | ID | 名称 | 类型 | 风险 | 键位 / 命令 |
| --- | --- | --- | --- | --- | --- |
| 1 | `apps.copilot` | 禁用 Windows Copilot | Registry | Medium | `HKCU\Software\Policies\Microsoft\Windows\WindowsCopilot`<br>`TurnOffWindowsCopilot` |
| 2 | `apps.teams-auto-install` | 禁止聊天组件自动安装 | Registry | Low | `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Communications`<br>`ConfigureChatAutoInstall` |
| 3 | `apps.game-dvr` | 后台录制（Game DVR） | Registry | Low | `HKCU\Software\Microsoft\Windows\CurrentVersion\GameDVR`<br>`AppCaptureEnabled` |
| 4 | `apps.game-mode` | 游戏模式 | Registry | Low | `HKCU\Software\Microsoft\GameBar`<br>`AutoGameModeEnabled` |
| 5 | `apps.store-auto-update` | 商店应用自动更新 | Registry | Low | `HKLM\SOFTWARE\Policies\Microsoft\WindowsStore`<br>`AutoDownload` |
| 6 | `apps.background-apps` | UWP 后台运行权限 | Choice | Medium | `HKLM\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy`<br>`LetAppsRunInBackground` |
| 7 | `apps.uninstall-onedrive` | 卸载 OneDrive 客户端 | Command | High | `winget.exe`<br>`uninstall Microsoft.OneDrive --silent --accept-source-agreements` |
| 8 | `apps.open-installed` | 打开\"已安装的应用\ | Command | Low | `cmd.exe`<br>`/c start "" ms-settings:appsfeatures` |

### 6.7 工具（`Tools` / `ToolsTweaks.cs`，9 项）

> 逐项详解（键路径、写入值、还原方式、分类注意事项）：[docs/分类说明/07-Tools.md](docs/分类说明/07-Tools.md)
一次性动作，无持久状态，执行即结束。

| # | ID | 名称 | 类型 | 风险 | 键位 / 命令 |
| --- | --- | --- | --- | --- | --- |
| 1 | `tools.open-windows-update` | 打开 Windows 更新 | Command | Low | `cmd.exe`<br>`/c start "" ms-settings:windowsupdate` |
| 2 | `tools.open-storage-sense` | 打开存储感知 | Command | Low | `cmd.exe`<br>`/c start "" ms-settings:storagesense` |
| 3 | `tools.open-device-manager` | 打开设备管理器 | Command | Low | `devmgmt.msc` |
| 4 | `tools.dism-checkhealth` | 检查系统映像健康 | Command | Low | `dism.exe`<br>`/Online /Cleanup-Image /CheckHealth` |
| 5 | `tools.sfc-verifyonly` | 校验系统文件完整性 | Command | Medium | `sfc.exe`<br>`/verifyonly` |
| 6 | `tools.winsock-reset` | 重置 Winsock 目录 | Command | High | `netsh.exe`<br>`winsock reset` |
| 7 | `tools.disk-cleanup` | 打开磁盘清理 | Command | Low | `cleanmgr.exe`<br>`/d C:` |
| 8 | `tools.battery-report` | 生成电池健康报告 | Command | Low | `cmd.exe`<br>`/c powercfg /batteryreport /output "%TEMP%\battery-report.html"` |
| 9 | `tools.winget-upgrade` | 升级全部 winget 应用 | Command | Medium | `winget.exe`<br>`upgrade --all --silent --accept-source-agreements --accept-package-agreements` |

### 6.8 信息（`Info` / `InfoTweaks.cs`，7 项）

> 逐项详解（键路径、写入值、还原方式、分类注意事项）：[docs/分类说明/08-Info.md](docs/分类说明/08-Info.md)
只读采集，点击弹窗查看。

| # | ID | 名称 | 类型 | 风险 | 键位 / 命令 |
| --- | --- | --- | --- | --- | --- |
| 1 | `info.os` | 操作系统版本 | Info | Low | —（只读采集） |
| 2 | `info.cpu-memory` | 处理器与内存 | Info | Low | —（只读采集） |
| 3 | `info.disks` | 磁盘与剩余空间 | Info | Low | —（只读采集） |
| 4 | `info.runtime` | 运行时与进程架构 | Info | Low | —（只读采集） |
| 5 | `info.host` | 主机与账户 | Info | Low | —（只读采集） |
| 6 | `info.network` | 网络适配器与地址 | Info | Low | —（只读采集） |
| 7 | `info.uptime` | 开机时长 | Info | Low | —（只读采集） |

---

## 7. 六种 Tweak 类型

所有调整项都实现 `ITweak`，由 `Tweak` 基类提供公共字段（`Id` / `Category` / `Title` / `Description` / `Risk` / `Kind`），
子类只实现「读」与「写」。

### 7.1 类型总览

| 类型 | `Kind` | 界面控件 | 有持久状态 | 回读校验 | 典型用途 |
| --- | --- | --- | --- | --- | --- |
| `RegistryTweak` | `Toggle` | 自绘开关 | 是 | 是 | 开/关型注册表项 |
| `ChoiceTweak` | `Choice` | 下拉框 | 是 | 是 | 多档位注册表项（对齐方式、合并方式、预读策略） |
| `NumberTweak` | `Number` | 数字输入框 | 是 | 是 | 范围为整数的注册表项（延迟毫秒数） |
| `CommandTweak` | `Action` | 执行按钮 | 否 | 否 | 一次性动作（重启外壳、DISM、winget 升级） |
| `CompositeTweak` | 继承子项 | 组合卡片 | 视子项 | 视子项 | 需要同时改多个键的原子操作 |
| `InfoTweak` | `Action` | 查看按钮 | 否 | 否 | 只读信息采集，结果进弹窗 |

### 7.2 `RegistryTweak`（开/关）

```csharp
new RegistryTweak(
    id:         "explorer.file-ext",
    category:   TweakCategory.Explorer,
    title:      "显示文件扩展名",
    description:"在资源管理器中显示完整文件名后缀。关闭后双击文件可能误打开未知类型。",
    risk:       RiskLevel.Low,
    scope:      RegScope.CurrentUser,
    keyPath:    @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced",
    valueName:  "HideFileExt",
    onValue:    "0",     // 开启（显示扩展名）时写入的值
    offValue:   "1");    // 关闭时写入的值
```

要点：

- **所有值都是字符串**，`Win32RegistryService` 按目标键的现有值类型决定写 `REG_SZ` 还是 `REG_DWORD`；
  遇到需要强制 DWORD 的场景用 `.AsDword()`（见 [5.5](#55-注册表值类型约定极易踩坑)）。
- `onValue` / `offValue` 的语义是"**写入值**"，不是"开关状态值"。像 `HideFileExt` 这种反向语义的值，
  容易在阅读时误判，描述文案必须写清楚"开启 = 显示扩展名"。
- 读：值不存在时返回 `TweakState.Unknown(null, "未设置")`，卡片开关呈灰色不确定态，而不是假装关闭。

### 7.3 `ChoiceTweak`（多档位）

```csharp
new ChoiceTweak(
    "system.taskbar-align",
    TweakCategory.System,
    "任务栏对齐方式",
    "居中为 Windows 11 默认；靠左更接近 Windows 10 习惯。写键后需重启资源管理器。",
    RiskLevel.Low,
    RegScope.CurrentUser,
    Advanced,
    "TaskbarAl",
    new TweakOption("居中", "1", "Windows 11 默认布局"),
    new TweakOption("靠左", "0"));
```

要点：

- `TweakOption` 是 `record(Label, Value, Description?)`；`Description` 可选，界面下拉框只显示 `Label`，
  但它是唯一能让用户看懂"这一档意味着什么"的地方，档位超过 2 个时建议都写。
- 当前值不在任何选项里（值被外部改过）时，`ReadAsync` 返回带"未知值: xxx"的显示串，
  下拉框保持未选中，用户可重新选择一个有效档位覆盖。
- 需要 DWORD 时链式加 `.AsDword()`。

### 7.4 `NumberTweak`（整数值）

```csharp
new NumberTweak(
    "performance.menu-delay",
    TweakCategory.Performance,
    "菜单展开延迟",
    "菜单弹出前的等待毫秒数。默认 400ms；设为 0 立即弹出，但会失去刻意延缓以等待误触的效果。",
    RiskLevel.Low,
    RegScope.CurrentUser,
    Desktop,
    "MenuShowDelay",
    min: 0,
    max: 4000,
    defaultValue: 400);
```

要点：

- `min` / `max` 决定 `NumericUpDown` 的范围，越界值在界面上无法输入，等于把校验前移到控件；
- `defaultValue` 只用于"键不存在时输入框显示什么"，不会写盘，避免"只是打开界面就改了系统"；
- 读不到值时输入框显示 `defaultValue`，但状态栏明确写"未设置（显示默认值）"。

### 7.5 `CommandTweak`（一次性动作）

```csharp
new CommandTweak(
    "tools.winsock-reset",
    TweakCategory.Tools,
    "重置 Winsock 目录",
    "执行 netsh winsock reset：清空 Winsock 目录并恢复默认 LSP 链。用于代理软件卸载后无法上网、DNS 解析异常等问题；执行后必须重启，否则网络可能完全不可用。",
    RiskLevel.High,
    "netsh.exe",
    "winsock reset",
    successMessage: "Winsock 已重置，请重启电脑后生效");
```

要点：

- 没有"当前状态"，`Kind == Action` 时引擎跳过回读校验（期望值不存在，回读只会制造假失败）；
- 子进程有**超时限制**（默认 90 秒），`sfc /verifyonly` 等在低配机器上超时属预期，退出码 -1，
  界面会提示"可改用命令行观察完整输出"；
- `successMessage` 是给用户的"接下来要做什么"，不是"成功了"三个字——凡是需要重启的必须写进这句话；
- **命令必须能在无交互下跑完**：`cleanmgr` 这类带界面的工具只负责"拉起"，不做删除动作，
  真正删除由用户在系统界面自行确认，工具不代替用户点"确定"。

### 7.6 `CompositeTweak`（多键原子操作）

```csharp
new CompositeTweak(
    "system.some-combo",
    TweakCategory.System,
    "组合项示例",
    "需要同时改写多个键才能生效的设置。",
    RiskLevel.Medium,
    new RegistryTweak(...), new RegistryTweak(...));
```

要点：

- 子项按顺序执行，任一失败则整体返回失败（不做部分回滚——已写入的键会保留原值快照，可人工还原）；
- 当前 Catalog 里 8 个分类共 66 项中**尚无 Composite 实例**，它是为后续"经典右键菜单"这类
  需要同时改 `Shell` 与 `Explorer` 两处键的项预留的能力。

### 7.7 `InfoTweak`（只读采集）

```csharp
new InfoTweak(
    "info.os",
    TweakCategory.Info,
    "操作系统版本",
    "只读：产品名、版本号、构建号、安装时间。",
    async (ctx, ct) => { ... return "Windows 11 专业版\n版本 24H2 (Build 26100)"; });
```

要点：

- 构造时内部固定 `Kind = Action`、`Risk = Low`，因为它永不写盘；
- `ReadAsync` 固定返回 `TweakState.Unknown(null, "只读信息，点击查看")`，卡片上的按钮文案显示"查看"而不是"执行"；
- 采集失败（如 WMI 不可用）不抛异常，返回带失败原因的可读文本，由弹窗展示；
- 采集函数应自己控制耗时：涉及网络适配器、磁盘枚举的项在低配机器上可能耗时数百毫秒，不要在 UI 线程同步调用。

---

## 8. 引擎执行流程

### 8.1 `TweakEngine` 的四个阶段

```
ApplyAsync(ITweak tweak, TweakValue value, CancellationToken ct)
  │
  ├─① 快照  _snapshots.Capture(tweak, _context.Registry)
  │        对每个 RegistryTarget 读当前值 → 若同名快照文件已存在则跳过（永远保留最初原值）
  │
  ├─② 执行  result = await tweak.ApplyAsync(value, _context, ct)
  │        !result.Success → 直接返回，不再回读
  │
  ├─③ 分支  tweak.Kind == Action → 直接返回 result（一次性动作无期望值）
  │
  └─④ 校验  after = await tweak.ReadAsync(_context, ct)
           Toggle 且 value.Flag 有值：
               after.IsOn == value.Flag → ApplyResult(true, "已生效(返回一致)", Verified: true)
               否则                    → ApplyResult.Fail("写入成功但返回不一致(当前: {after.Display})")
           其余：把 after.Display 作为消息返回（Choice/Number 由卡片自行回显）
```

### 8.2 异常到用户文案的映射

引擎把底层异常翻译成用户能读懂的一句话，避免把 `UnauthorizedAccessException` 直接怼到界面上：

| 异常 | 返回文案 | 用户该做什么 |
| --- | --- | --- |
| `UnauthorizedAccessException` | 权限不足，请由管理员操作。 | 用管理员身份重开 |
| `SecurityException` | 安全策略拒绝：… | 检查组策略 / 受控文件夹访问 |
| `IOException` | 写入失败：… | 键被占用或磁盘问题 |
| 其它 | `{异常类型}: …` | 反馈时带上这句 |

### 8.3 快照文件

- 位置：`%LOCALAPPDATA%\Win11EasyConfig\snapshots\<tweak-id>.snap`
- 格式：`scope|key|name|base64(value)`，`value` 为 `null` 时记为空，表示"原本不存在"
- 语义：**同名快照只写一次**。用户来回切换开关，快照里保存的始终是第一次修改前的系统原值——
  否则第二次切换就会把"用户改过的值"当成原值，回滚等于没回滚。

手工回滚示例（把某键恢复成快照里的原值）：

```powershell
$snap = "$env:LOCALAPPDATA\Win11EasyConfig\snapshots\system.clock-seconds.snap"
$scope,$key,$name,$b64 = Get-Content $snap -Raw -Encoding UTF8 -split '\|'
$value = if ($b64) { [Text.Encoding]::Unicode.GetString([Convert]::FromBase64String($b64)) } else { $null }
$path = if ($scope -eq 'CurrentUser') { "HKCU:\$key" } else { "HKLM:\$key" }
if ($null -eq $value) { Remove-ItemProperty -Path $path -Name $name -ErrorAction SilentlyContinue }
else { Set-ItemProperty -Path $path -Name $name -Value $value }
```

### 8.4 回读不一致的四种典型原因

| 原因 | 表现 | 判断方法 |
| --- | --- | --- |
| 值类型不匹配 | 键值存在但系统行为不变 | 用 `reg query` 看类型是 `REG_SZ` 还是 `REG_DWORD`，需要 DWORD 的项漏了 `.AsDword()` |
| 组策略覆盖 | 写入后立即被改回 | `gpresult /h` 看是否有对应策略；策略优先级高于直接写键 |
| UCPD / 受保护键 | 写入直接抛 `UnauthorizedAccessException` | 键位于 `UCPD` 保护范围，属系统主动防御，工具不绕过 |
| 需要重启才生效 | 回读一致但功能未变 | 该项描述里应写明"需重启/需重启资源管理器" |

**设计取向**：宁可显示"回读不一致"，也不在回读失败时把界面强行刷成用户期望的状态。
界面与系统真实状态一致，比界面"看起来成功"重要得多。

---

## 9. 界面层说明

### 9.1 布局结构

```
+--------------------------------------------------------------+
| MainForm  (ClientSize 1000x680, MinimumSize 880x560)         |
|  Text: Windows11 轻松设置 · 重构版                            |
|                                                              |
| +-----------+----------------------------------------------+ |
| | ListBox   | 分类标题（Label，粗体）                        | |
| | 导航      | 分类说明（Label，灰色小字）                    | |
| | 系统      |----------------------------------------------| |
| | 资源管理器| Panel 卡片流（纵向 AutoScroll）                 | |
| | 隐私      |  +----------------------------------------+  | |
| | 性能      |  | TweakCard：标题 / 风险标记 / 状态文字     |  | |
| | 安全      |  |            说明文字（自动换行）            |  | |
| | 应用      |  |            右侧：开关 / 下拉 / 数字 / 按钮 |  | |
| | 工具      |  +----------------------------------------+  | |
| | 信息      |  +----------------------------------------+  | |
| +-----------+----------------------------------------------+ |
| | 底部状态栏（Label）：最近一次操作结果                       | |
+--------------------------------------------------------------+
```

### 9.2 `TweakKind` → 控件映射

| `Kind` | 控件 | 交互 | 值回传 |
| --- | --- | --- | --- |
| `Toggle` | `ToggleSwitch`（自绘，`ControlStyles.UserPaint`） | 点击或空格切换 | `TweakValue(Flag: 新状态)` |
| `Choice` | `ComboBox`（`DropDownList`） | 选中档位即时生效 | `TweakValue(Text: option.Value)` |
| `Number` | `NumericUpDown` | 焦点离开或按回车提交 | `TweakValue(Text: 数值)` |
| `Action` | `Button` | 点击执行；`InfoTweak` 文案为"查看" | `TweakValue(Flag: true)` |

### 9.3 一次点击的完整链路

```
ToggleSwitch.CheckedChanged
  → TweakCard.OnValueChanged(this, TweakValue)
  → MainForm.OnCardValueChanged
      ├─ 若 Risk == High → MessageBox.Show(默认按钮 No) ，取消则 card.ShowState(回读原值) 后 return
      ├─ 状态栏 "正在应用：{title}…"
      ├─ await _engine.ApplyAsync(card.Tweak, value)
      ├─ 若 Tweak 为 InfoTweak 且成功 → ShowInfoDialog(result.Message)
      ├─ 状态栏显示 result.Message（成功绿色 / 失败红色）
      └─ card.ShowState(await card.Tweak.ReadAsync(...))   ← 一律以回读值为准
```

### 9.4 高风险的确认文案要求

`ConfirmHighRisk` 的对话框必须包含：**项名 + 具体后果 + 回滚手段**，例如：

> 「关闭 Defender 实时保护」
> 关闭后本机将没有实时病毒防护，系统可能在一段时间后自动恢复该项，导致"设置了但无效"的错觉。
> 已记录原值快照，可通过 %LOCALAPPDATA%\Win11EasyConfig\snapshots 还原。
> 仍要继续吗？

默认按钮固定为"否"。不允许把默认按钮设为"是"来提高所谓效率。

### 9.5 信息弹窗（Info 分类）

- 使用等宽字体（`Consolas` 回退 `Microsoft YaHei UI`）展示多行文本，保证列对齐；
- `TextBox` 设为 `ReadOnly + Multiline + WordWrap=false`，可 Ctrl+A / Ctrl+C 复制去搜索结果；
- 弹窗标题为项名，正文首行是采集时间，便于判断信息新鲜度。

### 9.6 DPI 与可访问性

| 项 | 当前实现 | 说明 |
| --- | --- | --- |
| DPI 模式 | `app.manifest` 声明 `PerMonitorV2` | 多屏与缩放切换不糊 |
| 字体 | `ApplicationDefaultFont=Microsoft YaHei UI, 9pt` | 由 csproj 统一指定，不在代码里 `new Font` |
| 键盘可达 | `ToggleSwitch` 支持 Tab / Space | 自绘控件必须自己处理，否则键盘用户无法操作 |
| 颜色对比 | 背景 `#F6F7F9`，卡片白底，正文 `#1F2328` | 不依赖单一颜色传达状态，状态另有文字 |
| 布局重排 | `_relayouting` 防抖字段 | 避免尺寸变化时递归触发重排 |

---

## 10. 构建与发布

### 10.1 `Directory.Build.props`（全工程共享）

| 属性 | 值 | 作用 |
| --- | --- | --- |
| `TargetFramework` | `net10.0-windows` | 需要 Windows 专属 API |
| `LangVersion` | `latest` | 用得上集合表达式、主构造函数等新语法 |
| `Nullable` | `enable` | `string?` 明确可空，减少 NRE |
| `ImplicitUsings` | `enable` | 减少样板 using |
| `InvariantGlobalization` | `true` | 不加载 ICU，减小体积并固定格式化行为（AOT 友好） |
| `Platforms` | `x64` | 与自包含 RID 一致 |
| `Version` / `Company` / `Product` | `1.0.0` / `Win11EasyConfig` / `Windows11轻松设置` | 文件属性 |

### 10.2 `Core.csproj`

| 属性 | 值 | 为什么 |
| --- | --- | --- |
| `UseWindowsForms` | `false` | ★ 硬约束：Core 不依赖 UI，确保将来可换 WinUI 3 |
| `PublishAot` | `false` | 与 WinForms 宿主统一走自包含单文件（见第 11 章） |
| `PublishTrimmed` | `false` | 关闭裁剪：避免反射相关裁剪告警与运行时类型丢失 |
| `SelfContained` | `true` | 产物不依赖目标机运行时 |
| `PublishSingleFile` | `true` | 单 exe 交付 |
| `IncludeNativeLibrariesForSelfExtract` | `true` | 原生依赖打进单文件 |
| `EnableCompressionInSingleFile` | `true` | 47MB 是压缩后的体积，未压缩约 90MB+ |
| `StripSymbols` | `true` | 不把 pdb 塞进产物 |

### 10.3 `App.csproj`

在 Core 的基础上多三项：

| 属性 | 值 | 说明 |
| --- | --- | --- |
| `UseWindowsForms` | `true` | 宿主 UI |
| `ApplicationManifest` | `app.manifest` | 提权 + DPI + 长路径 |
| `ApplicationDefaultFont` | `Microsoft YaHei UI, 9pt` | 中文界面基准字体 |
| `ApplicationVisualStyles` | `true` | 启用视觉样式，控件不回到 Win95 外观 |
| `ApplicationUseCompatibleTextRendering` | `false` | 用 GDI 文本渲染，排版更接近系统原生 |
| `ProjectReference` | `Win11EasyConfig.Core` | 单向依赖 |

### 10.4 发布命令与产物

```powershell
.\build.ps1
# 等价于：
# dotnet publish src\Win11EasyConfig.App\Win11EasyConfig.App.csproj `
#   -c Release -r win-x64 --self-contained true `
#   -p:PublishSingleFile=true -p:PublishTrimmed=false
```

| 项 | 值 |
| --- | --- |
| 产物路径 | `src\Win11EasyConfig.App\bin\Release\net10.0-windows\win-x64\publish\Win11EasyConfig.exe` |
| 实测体积 | 约 47 MB |
| 依赖 | 无（目标机不需要 .NET 运行时） |
| 启动开销 | 首次启动解压原生库到临时目录，比框架依赖版慢约 0.3–1 秒 |

### 10.5 `slnx` 与构建入口

解决方案使用 .NET 10 的 `slnx`（纯 XML，便于手改与 diff），只含两个项目。
日常不需要打开 VS——`dotnet build` 与 `dotnet publish` 已覆盖全部流程，
`build.ps1` 是唯一发布入口，避免手工命令与文档不一致。

---

## 11. 关于 WinForms + Native AOT

### 11.1 事实：这个组合在 .NET 10 不成立

原始需求写的是 `.NET 10 + WinForms + Native AOT`。用 SDK **10.0.404** 实测，编译被硬性拦下：

```
error NETSDK1175: 启用剪裁时，不支持或不推荐使用 Windows 窗体。
```

来源：`Microsoft.NET.RuntimeIdentifierInference.targets`。只要 `UseWindowsForms=true`，
`PublishAot`（隐含 `PublishTrimmed=true`）就**直接报 error**，不是警告。

根因：WinForms 大量依赖运行时反射、动态 IL、`Assembly.Load` 与设计器序列化，
与 AOT 的"编译期确定所有代码路径 + 静态裁剪"前提根本冲突。这不是版本 bug，也不会在 10.x 修好。

### 11.2 三条路线对比

| 路线 | 体积 | 免运行时 | 改动量 | 结论 |
| --- | --- | --- | --- | --- |
| **WinForms + 自包含单文件**（当前实现） | 47 MB | 是 | 无 | 已实测产出 exe；保留 WinForms 心智负担最小 |
| WinForms + 框架依赖 | < 1 MB | 否，需 .NET 10 桌面运行时 | 无 | 只在自机用可以选它 |
| **WinUI 3 + .NET 10 + Native AOT** | 约 20–30 MB | 是 | 替换整个 App 工程 | 唯一真正满足"原生 AOT"的路径；Core 与 Catalog 一行不改 |

### 11.3 未来切 WinUI 3 的迁移清单

| 步骤 | 工作量 | 说明 |
| --- | --- | --- |
| 1. 新建 `Win11EasyConfig.WinUI` 工程 | 小 | Windows App SDK 模板，`PublishAot=true` |
| 2. 引用 `Win11EasyConfig.Core` | 极小 | 项目引用即可，无代码改动 |
| 3. 重写 MainForm → `Window` + `NavigationView` + `ItemsRepeater` | 中 | 卡片改成 `DataTemplate`，绑定 `ITweak` |
| 4. 删除 `Controls/ToggleSwitch.cs` | 小 | 用 `ToggleSwitch` 原生控件 |
| 5. 重新验证 AOT 裁剪告警 | 中 | 首次 `PublishAot` 通常会有若干 `IL2xxx` 告警，需逐个确认或抑制 |
| 6. 保持 `Catalog` 不变 | 零 | 这是分文件 + 声明式的最大收益 |

### 11.4 即使将来上 AOT，这些约束仍适用

| 约束 | 违反后果 | 本工程现状 |
| --- | --- | --- |
| 禁止运行时反射扫描类型 | `Assembly.GetTypes()` 返回空集，全部设置项消失 | `CatalogRegistry` 静态数组显式注册 |
| 禁止 `BinaryFormatter` | 直接抛异常 | 未使用 |
| 禁止动态代码生成 / `Emit` | 运行时异常 | 未使用 |
| 禁止 `Assembly.LoadFrom` 插件机制 | 无法加载 | 分类扩展走"加文件 + 改一行注册" |
| 字符串比较默认序数语义 | 中文排序/大小写折叠行为变化 | 状态判断统一 `StringComparison.Ordinal` |
| 全球化不变模式 | 日期/数字格式固定 invariant | `InvariantGlobalization=true` 已固定 |

---

## 12. 风险分级与安全边界

### 12.1 三级定义与对应行为

| 级别 | 定义 | 界面行为 | 当前项数 |
| --- | --- | --- | --- |
| `Low` | 纯外观或纯读，最坏结果是显示不对 | 直接执行，结果进状态栏 | 40 |
| `Medium` | 改变系统行为或资源占用，可恢复但需知道方法 | 卡片标注"谨慎"，仍直接执行 | 19 |
| `High` | 削弱防护、删除文件、改动网络栈或账户边界 | **强制二次确认**，默认按钮"否" | 7 |

### 12.2 刻意没有迁移的功能

原版包含一批"一键降级系统安全"的开关。重构版**明确移除**，理由不是"怕担责"，而是这类开关
在多数机器上会长期处于弱防护状态且用户并不知情：

| 原版功能 | 处理 | 理由 |
| --- | --- | --- |
| 一键关闭 Defender 实时保护 | 未提供"永久关闭"项 | 关闭后无替代防护；系统会后台自动恢复，造成"设置了但无效"的错觉（保留的 `security.defender-realtime` 只做**显式开关 + 强制确认 + 快照**） |
| 关闭 DEP（AlwaysOff） | 移除 | 直接削弱内存漏洞缓解，收益极低 |
| 关闭 UAC / 免密提权 | 移除（仅保留提示行为档位） | 提权边界是最后一道防线 |
| 关闭 Windows Update 全部更新 | 移除 | 补丁停更是最大的实际风险源；只提供"打开更新页面" |
| 删除还原点 / 禁用系统保护 | 移除 | 让所有"误操作可回退"的前提失效 |
| Win10 经典右键菜单 | 未迁移（预留 Composite） | 纯外观偏好、可逆，后续用 `CompositeTweak` 实现 |

### 12.3 高危项的强制约束

凡 `RiskLevel.High` 的项，必须同时满足：

1. 走 `ConfirmHighRisk`，文案含"具体后果 + 回滚方式"；
2. 写入前 `SnapshotStore.Capture` 已执行（引擎统一保证）；
3. 描述里写明**如何撤销**（改回哪个键、执行哪条命令）；
4. 涉及系统重启的，`successMessage` 必须明说，不允许藏在描述里。

### 12.4 工具不代替用户做的事

| 场景 | 本工具的行为 | 不做的原因 |
| --- | --- | --- |
| 磁盘清理 | 只拉起 `cleanmgr` 并指定系统盘 | 删除文件必须由用户在系统界面逐项确认 |
| 卸载 OneDrive | 调用官方卸载程序（High + 确认） | 不直接删目录，避免残留注册项与"卸载不干净" |
| 服务启停 | 通过 `sc.exe`，不直接改 `Services` 键 | 直接改键会让 SCM 与注册表不同步，重启后状态错乱 |
| 组策略覆盖项 | 显示"回读不一致" | 不绕过企业管控，不提供"强制覆盖"开关 |

---

## 13. 扩展指南

### 13.1 新增一个调整项（最常见）

1. 决定归属分类（看第 5.1 节映射表），打开对应 `Catalog/XxxTweaks.cs`；
2. 按第 5.4 节规则起 `id`（`分类前缀.语义名`）；
3. 选类型（第 7 章表格），按签名填写；
4. 写 `description`：改什么 + 何时生效 + 代价（第 5.7 节）；
5. 定 `RiskLevel`（第 5.6 节口诀）；
6. 路径常量放文件顶部（已存在则复用）；
7. 确认注册表值类型，需要 DWORD 就 `.AsDword()`；
8. `dotnet build -c Release` → 运行 → 手动验证"改完能回读一致、重启后仍保持"。

**不需要**改 `CatalogRegistry`、不需要改 `MainForm`、不需要改 `TweakCard`。

### 13.2 新增一个分类

1. 新建 `Catalog/XxxTweaks.cs`，照第 5.2 节骨架写；
2. `Models.cs` 的 `TweakCategory` 枚举加一个成员（放在 `Info` 之前，保持"信息"最后）；
3. `CatalogRegistry.All` 加一行 `.Concat(XxxTweaks.All)`（顺序决定界面页签顺序）；
4. `CatalogRegistry.DisplayName` 的 switch 加一行中文名；
5. `MainForm.HintFor` 加一句分类说明（左侧页签切换时显示在标题下方）；
6. 编译 + 跑一遍。

### 13.3 新增一种 Tweak 类型（少见）

1. 在 `Tweaks.cs` 继承 `Tweak`，实现 `ReadAsync` 与 `ApplyAsync`；
2. 决定 `Kind`：能回读的给 `Toggle/Choice/Number`，一次性动作给 `Action`；
3. `TweakCard` 里加一个控件分支（`switch (tweak.Kind)`）；
4. 若引入新控件类型（如滑块），同时补 `ShowState` 的回显逻辑与 `_relayouting` 防抖；
5. 补一个假实现单测：读 → 写 → 再读，断言状态一致。

### 13.4 单测建议（当前未建测试工程）

`ITweak` 依赖的四个接口都可替换，写内存假实现即可覆盖引擎逻辑：

```csharp
sealed class FakeRegistry : IRegistryService
{
    public Dictionary<string, string?> Store { get; } = new();
    public string? Read(RegScope scope, string key, string name) => Store.TryGetValue($"{scope}|{key}|{name}", out var v) ? v : null;
    public void Write(RegScope scope, string key, string name, string value, bool asDword = false)
        => Store[$"{scope}|{key}|{name}"] = value;
}
```

建议覆盖：快照只写一次、回读不一致的返回文案、Action 跳过回读、High 风险不进入引擎前的确认分支、
`AsDword` 写入类型正确。

### 13.5 代码风格约定

| 项 | 约定 |
| --- | --- |
| 命名 | 类型/方法 PascalCase，私有字段 `_camelCase`，常量 PascalCase |
| 可空性 | 对外 API 一律显式 `string?`，禁止 `!` 压制 |
| 异步 | 引擎与采集用 `async Task`，内部一律 `ConfigureAwait(false)` |
| 异常 | 只在引擎边界捕获并翻译成用户文案，`Catalog` 内不写 try-catch |
| 注释 | 注释解释"为什么"，不复述"是什么"；注册表路径必须注明用途 |
| 中文 | 面向用户的文案用中文；标识符、id、日志键一律英文 |

---

## 14. 排错手册

| 现象 | 原因 | 处理 |
| --- | --- | --- |
| 编译报 `NETSDK1175` | 开了 `PublishAot` 且 `UseWindowsForms=true` | 关掉 `PublishAot`，用自包含单文件（第 11 章） |
| 编译警告 `WFO0003` | `app.manifest` 的 `dpiAware` 与 `ApplicationHighDpiMode` 属性重复声明 DPI 策略 | 非功能问题；要么保留 manifest 删属性，要么反之。当前保留 manifest（`PerMonitorV2` 更可控），忽略该警告 |
| 编译报 `WFO1000` | 自定义控件属性缺少设计器序列化标记 | 给 `ToggleSwitch.Checked` 加 `[DefaultValue(false)]` |
| 启动被 UAC 拦截 | `app.manifest` 要求管理员 | 这是刻意设计（大量项写 HKLM），不是 bug |
| 双击 exe 无窗口、只有一个"已在运行"提示 | 已有实例持有 `Win11EasyConfig.SingleInstance` 互斥量 | 关掉已有实例；若确认已退出，用任务管理器结束残留进程 |
| 某项设置"点了没反应" | 值类型不匹配 / 组策略覆盖 / 需重启 | 看状态栏是否显示"写入成功但返回不一致"，按 8.4 节排查 |
| 状态栏显示"权限不足" | 非管理员启动或键被 UAC 保护 | 以管理员重开；UCPD 保护的键不接受任何写入 |
| 任务栏设置改了没变化 | 需要重启资源管理器 | 用 `system.restart-explorer`；若外壳未自动拉起，任务管理器 → 运行新任务 → `explorer.exe` |
| `sfc /verifyonly` 报超时（退出码 -1） | 低配/机械盘上 90 秒不够 | 属预期，改用命令行跑并观察输出 |
| `winget upgrade --all` 首次失败 | 未接受源协议或 winget 版本过旧 | 命令已带 `--accept-*` 参数；仍失败则在终端手动跑一次 `winget source update` |
| 中文显示为乱码方块 | 系统缺失 `Microsoft YaHei UI` | 极少数精简系统；改 `ApplicationDefaultFont` 为 `Microsoft YaHei` 或 `SimSun` |
| 高 DPI 下卡片错位 | 未走 PerMonitorV2 或自绘控件未按缩放换算 | 确认 manifest；自绘代码用 `DeviceDpi / 96f` 换算而非固定像素 |

---

## 15. 进度与路线图

### 15.1 已完成

| 阶段 | 内容 | 状态 |
| --- | --- | --- |
| 逆向 | 原版分类、功能清单、注册表键位、命令还原 | 完成 |
| 架构 | Core/App 分层、四接口注入、单向管线 | 完成 |
| 引擎 | 读 → 快照 → 写 → 回读、异常翻译 | 完成 |
| 服务 | 注册表 / 子进程 / 服务三件套 | 完成 |
| 目录 | 8 个分类文件、66 项、显式注册 | 完成 |
| 界面 | 导航 + 卡片流 + 6 种控件形态 + 信息弹窗 | 完成 |
| 构建 | .NET 10 本地 SDK、自包含单文件、47MB 产物 | 完成 |
| 快照还原 | "快照与还原"面板：列出快照、查看原文、一键还原（DWORD 按类型写回，兼容 v1 快照） | 完成 |
| 单测 | xUnit 29 用例：引擎四分支、快照 v2/v1 兼容、还原语义（DWORD/删除/部分失败）、目录完整性 | 完成 |

### 15.2 待办（按优先级）

| 优先级 | 事项 | 说明 |
| --- | --- | --- |
| P1 | 经典右键菜单（Composite） | 需要同时改 `Shell` 与 `Explorer` 两处键 |
| P2 | 设置项搜索框 | 66 项已超出"翻页找"的舒适范围，按 id/title 过滤 |
| P2 | 导出/导入配置 | 把当前所有项的回读值导出为 json，便于换机迁移 |
| P3 | WinUI 3 + AOT 版本 | 见 11.3 迁移清单 |
| P3 | 深色模式 | 当前固定浅色，需成套配色令牌 |

### 15.3 明确不做

- 不做"一键优化全部"：批量高危操作与"逐项确认"的产品定位冲突；
- 不做遥测上传：工具本身不联网；
- 不做驱动级修改：超出 WinForms + 注册表的能力边界，风险不可控。

---

## 16. 附录

### 16.1 术语表

| 术语 | 含义 |
| --- | --- |
| Tweak | 一项可读写的设置，本工程的原子单位 |
| Catalog | 全部 Tweak 的声明集合，按分类分文件 |
| Kind | Tweak 的交互形态：Toggle / Choice / Number / Action |
| Snapshot | 写入前的原值快照，用于人工回滚 |
| Verify（回读校验） | 写入后重新读取，与期望值比对 |
| UCPD | Windows 的用户选择保护机制，会阻止对部分默认关联键的写入 |
| RID | Runtime Identifier，这里是 `win-x64` |

### 16.2 常用注册表根路径速查

| 简写 | 实际路径 | 本工程用到的值名 |
| --- | --- | --- |
| Explorer\Advanced (HKCU) | `Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced` | `HideFileExt`、`Hidden`、`ShowSuperHidden`、`TaskbarAl`、`TaskbarGlomLevel`、`ShowSecondsInSystemClock`、`TaskbarDa`、`TaskbarMn`、`ShowTaskViewButton`、`Start_IrisRecommendations`、`LaunchTo` |
| Explorer (HKCU) | `Software\Microsoft\Windows\CurrentVersion\Explorer` | `ShowRecent`、`ShowFrequent` |
| Desktop (HKCU) | `Control Panel\Desktop` | `MenuShowDelay`、`MouseHoverTime` |
| Search (HKCU) | `Software\Microsoft\Windows\CurrentVersion\Search` | `BingSearchEnabled`、`CortanaConsent`、`SearchboxTaskbarMode` |
| Policies (HKLM) | `SOFTWARE\Policies\Microsoft\Windows\...` | OneDrive、传递优化、Copilot、Teams、商店更新 |

### 16.3 常用命令速查

| 目标 | 命令 |
| --- | --- |
| 重启外壳 | `taskkill.exe /f /im explorer.exe` |
| 重建图标缓存 | `ie4uinit.exe -show` |
| 刷新 DNS | `ipconfig.exe /flushdns` |
| 组件存储体检 | `dism.exe /Online /Cleanup-Image /CheckHealth` |
| 系统文件校验 | `sfc.exe /verifyonly` |
| 重置网络栈 | `netsh.exe winsock reset` |
| 电池报告 | `powercfg /batteryreport /output "%TEMP%\battery-report.html"` |
| 批量升级 | `winget upgrade --all --silent --accept-source-agreements --accept-package-agreements` |

### 16.4 快照目录结构

```
%LOCALAPPDATA%\Win11EasyConfig\snapshots\
├─ explorer.file-ext.snap
├─ system.clock-seconds.snap
└─ ...
```

单文件内容示例：

```
CurrentUser|Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced|ShowSecondsInSystemClock|MAA=
```

### 16.5 文档维护约定

| 改动 | 必须同步更新的文档位置 |
| --- | --- |
| 新增/删除调整项 | §6 对应分类表、§15 进度、`docs/分类说明/` 对应分类文件（速查表 + 逐项详解） |
| 新增分类 | §5.1 映射表、§6 新小节、§3 目录树、§13.2 步骤、`docs/分类说明/` 新增一份分类文件 + 更新索引 |
| 改动风险级别 | §6 表、§12.1 计数、分类文件头部的风险分布 |
| 改动构建属性 | §10 各表、§11（若是 AOT 相关） |
| 改动界面控件映射 | §9.2、§7.1 |
| 改动注册表类型（`.AsDword()`） | `docs/值类型核查表.md` 对应行、分类文件的值类型字段 |
| 新增已知限制 | §14 排错表、§15.3 |

**分类文档与源码的对应关系是硬约束**：一个 `Catalog/XxxTweaks.cs` 必须对应一份 `docs/分类说明/NN-Xxx.md`，编号与 §5.1 映射表一致，项数、风险分布、每项的键路径与写入值都要能对上。新增项时若只改代码不改分类文档，视为未完成。

> 文档与代码不同步比没有文档更糟：看文档的人会照着错的做。改代码时请顺手改对应表格。
