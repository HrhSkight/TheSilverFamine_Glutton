# RitsuLib 框架文档研究笔记（《杀戮尖塔2》/ StS2 Mod 开发）

> 研究对象：本地仓库 `G:\DeepSeek Harness\STS2_ModMake\_reference\STS2-RitsuLib-main\`
> 版本：`0.6.16`（见 `mod_manifest.json:7` 与 `STS2-RitsuLib.csproj:55`）
> 许可证：MIT（`LICENSE`；`STS2-RitsuLib.csproj:59` `<PackageLicenseExpression>MIT</PackageLicenseExpression>`）
> 文档站：https://sts2-ritsulib.ritsukage.com/
> 本文全部结论均来自仓库内文档与构建文件；凡文档未明确说明的，标注 ⚠️ 未确认。

---

## 0. 阅读范围

| 类别 | 已读文件 |
| --- | --- |
| 仓库门户 | `README.zh.md`（167 行）、`README.md`（189 行）、`ACKNOWLEDGEMENTS.md`、`CONTRIBUTING.zh.md`（126 行）、`docs\pages\index.md` |
| 指南 | `docs\pages\guide\index.md`、`getting-started.md`、`framework-design.md`、`terminology.md`、`content-packs-and-registries.md`、`content-authoring-toolkit.md`、`character-and-unlock-scaffolding.md`、`localization-and-keywords.md`、`card-dynamic-var-toolkit.md`、`creature-visuals-and-animation.md`、`lifecycle-events.md`、`patching-guide.md`、`asset-profiles-and-fallbacks.md` |
| 工程 | `mod_manifest.json`、`STS2-RitsuLib.csproj`、`Directory.Build.props`、`buildTransitive\STS2.RitsuLib.targets`、`buildTransitive\RitsuLib.References.props`、`build\RitsuLib.ModManifest.targets`、`build\RitsuLib.Deployment.targets`、`build\RitsuLib.Compatibility.props` |

文档站为 Valaxy/Vite 站点（`docs\package.json`、`docs\valaxy.config.ts`），每页为**中英双语**，用 `::: en` / `::: zh-CN` 区块并列；`title:` frontmatter 同时给 `en` 与 `zh-CN`。下文引用时优先取中文区块，必要时并列英文原文。

---

## 1. 它是什么 / 与 BaseLib 的定位差异

### 1.1 官方定位

`README.zh.md:14-15` 原文：

> RitsuLib 为 Mod 作者提供一层稳定的 API，用来处理内容注册、生命周期、Harmony 补丁、持久化、设置界面、本地化、音频、运行时 UI、诊断和兼容辅助。它与游戏原生 API、
> [BaseLib](https://github.com/Alchyr/BaseLib-StS2) 等库并存，不替代它们。

英文版 `README.md:16` 对应句：

> It sits beside the base game API and other libraries such as [BaseLib](https://github.com/Alchyr/BaseLib-StS2) instead of replacing them.

`docs\pages\index.md:11-13` 给出的自我描述：

> RitsuLib 是一个面向《杀戮尖塔 2》的 Mod 开发框架，目标是把“注册内容、接入游戏流程、保存状态、暴露设置、处理本地化与表现层”统一到一套可维护的工程约定中。
>
> 它以注册器和稳定 ID 为核心，强调显式声明、可迁移的数据结构与可复用的生命周期接入，减少分散在各处的临时兼容补丁。

### 1.2 覆盖范围（`README.zh.md:19-25` 原表）

| 领域 | 示例 |
| --- | --- |
| 内容编写 | 卡牌、遗物、药水、角色、事件、遭遇、时间线、解锁、关键词、标签 |
| 运行时接入 | 生命周期事件、补丁辅助、Godot 脚本注册、自定义目标、运行时快捷键 |
| 数据与设置 | JSON 持久化、跑局存档数据、数据迁移、玩家可编辑设置页 |
| 表现层 | FMOD 辅助、顶栏按钮、卡堆、Toast、Shell 主题、导出辅助 |
| 兼容与诊断 | API 能力门控、诊断日志、启动审计、适合 analyzer 的工程约定 |

### 1.3 与 BaseLib 的定位差异

⚠️ **文档中没有系统性的 BaseLib 功能对比表**。整个仓库（`README*.md` + `docs\pages\**`）只有 4 处提到 BaseLib，可举证的事实仅以下三条：

1. **并存关系**：RitsuLib 与 BaseLib 并存、不替代（`README.zh.md:14-15`）。
2. **类型文本契约刻意对齐 BaseLib**：`docs\pages\guide\content-authoring-toolkit.md:416` 原文：

   > 该 API 镜像 BaseLib 的类型文本契约与组合行为。卡牌修改自身类型牌匾时，实现 `ICustomTypeTextCard`：

   英文 `content-authoring-toolkit.md:384`：

   > The API mirrors BaseLib's type-text contracts and composition behavior.
3. **两个库同时安装时的组合顺序**：`content-authoring-toolkit.md:438` 原文：

   > 例如本地化值 `"诅咒{Type}"` 会把 `攻击` 变成 `诅咒攻击`。安装 BaseLib 时，先组合 BaseLib 修改器，再组合 RitsuLib 修改器，最终得到的 `LocString` 只格式化一次。

由此可确定的定位差异（**推论，非文档原话**）：

| 维度 | RitsuLib 文档可见事实 | BaseLib（见本目录 `10_baselib_core.md`） |
| --- | --- | --- |
| 自我定位 | “共享框架库 / 稳定 API 层”，注册器 + 稳定 ID 优先 | 内容注册 + 配置 + 本地化工具集 |
| 内容注册 | ContentPack 链式 builder + CLR 注解 + 直接注册器（三套并存） | 以模型类 + 特性/基类为主 |
| 本地化 | 走游戏 loc 表；自有 UI 用 `I18N`；`I18N` → `LocString` 桥接 | SimpleLoc 简写、`ILocalizationProvider` 代码内本地化、`DefaultLoc` 兜底 |
| 设置界面 | 内置可编辑设置页注册器 `RegisterModSettings(modId, configure)` | 自带 Mod Configuration 体系（`config.html` / `config-advanced.html`） |
| 模块划分 | 拆成 Loader / Shared / Ui / Settings / Runtime 五个程序集，按游戏 API 版本分流 | 单库 |

> 若需要严格的逐功能对照，应另开任务把 BaseLib 文档（`10_baselib_core.md`、`11_baselib_models.md`）与 RitsuLib 逐节并列；本笔记只在有原文可引的地方做对比。

### 1.4 与其他库的分工

`README.zh.md:141-142` 原文：

> 如果 Mod 需要随从、召唤物、组件卡牌、守护等机制，推荐优先使用
> [MinionLib](https://github.com/FuYnAloft/MinionLib)。它专门处理随从创建与召唤、随从主动行动、随从相关卡牌交互、守护机制、自定义目标和随从位置系统。RitsuLib 保持为通用框架层，不试图替代这类专用库。

---

## 2. 工程搭建

### 2.1 NuGet 引用

`README.zh.md:40-44`（`getting-started.md:12-16` 同）：

```xml
<PackageReference Include="STS2.RitsuLib" />
```

### 2.2 manifest 声明运行时依赖

`README.zh.md:46-66` / `getting-started.md:53-71`。游戏 API **0.105.x 及之后**用对象写法：

```json
{
  "dependencies": [
    { "id": "STS2-RitsuLib" }
  ]
}
```

旧游戏 API 分支用字符串写法（原文第 58 行：“旧版 manifest 解析器可能无法解析 dependency 对象，甚至直接报错”）：

```json
{
  "dependencies": [
    "STS2-RitsuLib"
  ]
}
```

`README.zh.md:68` 提醒：

> 如果项目没有启用 Central Package Management（中央包管理），让包管理器或 IDE 自己选择当前兼容的包版本，不要从 README 里抄固定的版本号。

### 2.3 包选择（`README.zh.md:72-76` 原表）

| 场景 | 编译期包 | 运行时安装 |
| --- | --- | --- |
| 当前最高支持的游戏 API，通常是游戏 beta 分支 | `STS2.RitsuLib` | GitHub Release 中的 `STS2-RitsuLib` |
| 稳定分支或旧游戏 API 分支 | `STS2.RitsuLib.Compat.<api-version>` | 匹配的 release 资产或变体包 |
| 玩家需要一个文件夹同时兼容多个 API 分支 | 你的 Mod 仍只引用一个包 | `STS2-RitsuLib.<version>.variant-pack.zip` |

`README.zh.md:97` 补充：

> 主包 `STS2.RitsuLib` 会跟随本仓库支持的《杀戮尖塔 2》最高 API。由于游戏最高 API 通常在 beta 分支，如果你的 Mod 面向其他公开游戏分支，请使用对应的 compat 包。

### 2.4 `mod_manifest.json` 字段（全文 12 行）

```json
{
  "id": "STS2-RitsuLib",
  "pck_name": "STS2-RitsuLib",
  "name": "RitsuLib",
  "author": "OLC",
  "description": "A shared Slay the Spire 2 mod framework library providing reusable patching, persistence, lifecycle, localization, and utility APIs for other mods.",
  "version": "0.6.16",
  "has_pck": false,
  "has_dll": true,
  "affects_gameplay": false,
  "dependencies": []
}
```

字段含义（按原文件与 `build\RitsuLib.ModManifest.targets` 可确认）：

| 字段 | 说明 |
| --- | --- |
| `id` | Mod 唯一 id；也是 `CreateContentPack(modId)` / 注册器使用的 modId 来源 |
| `pck_name` | PCK 归档名（本库 `has_pck: false`，PCK 名仅占位） |
| `name` | 显示名；构建时被 `RitsuLibModDisplayName` 覆写（见 2.5） |
| `author` | 作者 |
| `description` | 描述 |
| `version` | 版本；构建时被 `$(Version)` 覆写 |
| `has_pck` | 是否带 PCK；RitsuLib 为 `false`（DLL-only） |
| `has_dll` | 是否带 DLL；RitsuLib 为 `true` |
| `affects_gameplay` | 是否影响玩法；框架本身 `false` |
| `dependencies` | 依赖的其他 Mod id 数组（RitsuLib 自己无依赖） |
| `min_game_version` | **构建时注入**，不出现在源码 JSON 里（见 2.5） |

⚠️ 未确认：`min_game_version` 的语义（最低游戏版本 vs 最低 API 版本）在仓库文档中无说明；`build\RitsuLib.ModManifest.targets:12` 在“最新目标”时注入 `$(RitsuLibLatestGameVersion)`，其他目标时回落到 `$(Sts2ApiCompat)`（第 84 行）。

### 2.5 构建期的 manifest 生成

`build\RitsuLib.ModManifest.targets` 用 RoslynCodeTaskFactory 内联任务 `RitsuLibGenerateModManifestJson` 生成 `$(IntermediateOutputPath)mod_manifest.generated.json`，只覆写三个键（第 47-52 行）：

```csharp
root["name"] = DisplayName;
root["version"] = Version;
if (!string.IsNullOrWhiteSpace(MinGameVersion))
{
    root["min_game_version"] = MinGameVersion;
}
```

`STS2-RitsuLib.csproj:9-15` 决定 `DisplayName` 与 `MinGameVersion`：

```xml
<RitsuLibManifestSource>$(MSBuildProjectDirectory)\mod_manifest.json</RitsuLibManifestSource>
<RitsuLibManifestGenerated>$(IntermediateOutputPath)mod_manifest.generated.json</RitsuLibManifestGenerated>
<RitsuLibManifestMinGameVersion Condition="'$(Sts2ApiCompat)' == '$(RitsuLibLatestApiCompat)' and '$(RitsuLibManifestMinGameVersion)' == ''">$(RitsuLibLatestGameVersion)</RitsuLibManifestMinGameVersion>
<RitsuLibModDisplayName Condition="'$(Sts2ApiCompat)' == '$(RitsuLibLatestApiCompat)'">RitsuLib</RitsuLibModDisplayName>
<RitsuLibModDisplayName Condition="'$(Sts2ApiCompat)' != '$(RitsuLibLatestApiCompat)'">RitsuLib (STS2 $(Sts2ApiCompat) compat)</RitsuLibModDisplayName>
```

即：**源码 manifest 不含版本号真值**，版本号来自 csproj `<Version>`，compat 目标的显示名会加 `(STS2 <api> compat)` 后缀。

### 2.6 目标框架、程序集划分与 csproj 关键片段

`STS2-RitsuLib.csproj:20-27`（本库自身是“门面 + 组件”结构）：

```xml
<ItemGroup>
    <Compile Remove="src\**\*.cs"/>
    <ProjectReference Include="components\shared\STS2-RitsuLib.Shared.csproj" PrivateAssets="all"/>
    <ProjectReference Include="components\ui\STS2-RitsuLib.Ui.csproj" PrivateAssets="all"/>
    <ProjectReference Include="components\runtime\STS2-RitsuLib.Runtime.csproj" PrivateAssets="all"/>
    <ProjectReference Include="components\settings\STS2-RitsuLib.Settings.csproj" PrivateAssets="all"/>
    <ProjectReference Include="components\loader\STS2-RitsuLib-Loader.csproj" ReferenceOutputAssembly="false" PrivateAssets="all"/>
</ItemGroup>
```

`STS2-RitsuLib.csproj:29-37`：

```xml
<RootNamespace>STS2RitsuLib</RootNamespace>
<TargetFramework>net9.0</TargetFramework>
<ImplicitUsings>true</ImplicitUsings>
<Nullable>enable</Nullable>
<EnableDynamicLoading>true</EnableDynamicLoading>
<GenerateDocumentationFile>true</GenerateDocumentationFile>
```

模块职责（`CONTRIBUTING.zh.md:107` 原文）：

> 模块归属集中定义在 [build/RitsuLib.Modules.items](build/RitsuLib.Modules.items)。Shared 提供稳定契约和基础设施；Ui 依赖 Shared；Settings 依赖 Shared 与 Ui；Runtime 提供版本相关的游戏集成。根项目是自动生成类型转发的兼容入口。Shared、Ui、Settings 与加载器固定针对 `RitsuLibSharedApiCompat` 编译，不随 Runtime 的目标变化。变化的游戏 API 调用应通过内部宿主契约留在 Runtime，通用 UI 不应依赖设置注册体系。

当前兼容目标常量（`build\RitsuLib.Compatibility.props`）：

```xml
<RitsuLibCompatTargets>0.114.0;0.113.0;0.111.0;0.107.1</RitsuLibCompatTargets>
<RitsuLibLatestApiCompat>0.114.0</RitsuLibLatestApiCompat>
<RitsuLibSharedApiCompat>0.107.1</RitsuLibSharedApiCompat>
<Sts2ApiCompat Condition="'$(Sts2ApiCompat)' == ''">$(RitsuLibLatestApiCompat)</Sts2ApiCompat>
```

即：编译期有 4 个游戏 API 目标（最新 `0.114.0`），**公共模块基线固定为 `0.107.1`**。

### 2.7 目录引用（不用 NuGet，直接引安装目录）

`README.zh.md:84-91` 原文：

> 目录引用可直接导入安装目录中的 `RitsuLib.References.props`，自动添加全部五个程序集引用。单版本安装会自动选择唯一目标；引用 Bundle 时先指定编译目标：

```xml
<PropertyGroup>
    <RitsuLibReferenceTarget>0.111.0</RitsuLibReferenceTarget>
</PropertyGroup>
<Import Project="path/to/STS2-RitsuLib/RitsuLib.References.props" />
```

该 props 实际引用 5 个程序集（`buildTransitive\RitsuLib.References.props:7-13`）：

```xml
<Reference Include="STS2-RitsuLib" HintPath="$(RitsuLibReferenceRoot)compat/$(RitsuLibReferenceTarget)/STS2-RitsuLib.dll" Private="False"/>
<Reference Include="STS2-RitsuLib.Runtime" HintPath="$(RitsuLibReferenceRoot)compat/$(RitsuLibReferenceTarget)/STS2-RitsuLib.Runtime.dll" Private="False"/>
<Reference Include="STS2-RitsuLib.Shared" HintPath="$(RitsuLibReferenceRoot)shared/STS2-RitsuLib.Shared.dll" Private="False"/>
<Reference Include="STS2-RitsuLib.Ui" HintPath="$(RitsuLibReferenceRoot)shared/STS2-RitsuLib.Ui.dll" Private="False"/>
<Reference Include="STS2-RitsuLib.Settings" HintPath="$(RitsuLibReferenceRoot)shared/STS2-RitsuLib.Settings.dll" Private="False"/>
```

`README.zh.md:93` 原文（重要限制）：

> 该入口不会把框架复制进子 Mod 目录，运行时仍需单独完整安装。

同一段还说明：“手动引用程序集时，需要引用同一包中的兼容入口、Runtime、Shared、Ui 和 Settings DLL。自行枚举单个程序集类型的反射代码需要适应类型分布在多个程序集中的变化。”（`README.zh.md:82`）

### 2.8 构建产物与目录约定

`CONTRIBUTING.zh.md:56-64` 原表：

| 产物 | 位置 |
| --- | --- |
| 兼容入口及完整编译依赖 | `artifacts/bin/<配置>/<API>/` |
| 各组件构建输出 | `artifacts/modules/<配置>/shared/<项目>/` 和 `compat/<API>/` |
| 中间文件 | `artifacts/obj/<项目>/<配置>/<API>/` |
| 完整单目标安装目录 | `artifacts/runtime/<配置>/<API>/` |
| 完整多目标合并目录 | `artifacts/bundle/<配置>/` |
| NuGet 与符号包 | `artifacts/packages/<配置>/nuget/` |
| 单目标与 Bundle ZIP | `artifacts/packages/<配置>/github/` |

安装目录内部结构（由 `build\RitsuLib.Deployment.targets:8,26-33` 可确认）：

```
artifacts/runtime/<Configuration>/<Sts2ApiCompat>/
├── STS2-RitsuLib.dll              # loader（由 components\loader 产出后改名复制）
├── assets.zip                     # 图像/多语言/内置主题，所有 API 版本共用
├── mod_manifest.json              # 构建生成的 manifest
├── RitsuLib.References.props      # 供子 Mod 目录引用
├── ritsulib-variants.manifest     # 模块清单（schema 2 + 每个 dll 的 sha256）
├── viewer\                        # Debug 日志查看器静态资源
├── shared\                        # Shared / Ui / Settings + pdb/xml
└── compat\<api-version>\          # 兼容入口 + Runtime + compat-target.txt
```

模块清单在同一文件第 41 行内联生成：

```
{"schema":2,"shared":[{"assembly":"...","sha256":"..."}],"variants":[{"compatTarget":"0.114.0","files":[{"assembly":"...","sha256":"..."}]}]}
```

随附资源目录（`CONTRIBUTING.zh.md:70-71`）：

> 随附资源位于 `assets/images/`、`assets/localization/<分类>/` 和 `assets/themes/`。
> Debug、Release 安装与 NuGet 包统一使用一份供所有兼容目标共用的 `assets.zip`，资源在使用时按路径从归档读取。

本地开发构建命令（`CONTRIBUTING.zh.md:36-40`）：

```powershell
dotnet build STS2-RitsuLib.sln
```

> 默认构建会生成 manifest 和构建查看器，并把 RitsuLib 安装到 `<Sts2Dir>/mods/STS2-RitsuLib/`。如果那里已装过变体包，会被本地单 API 构建替换。RitsuLib 是 DLL-only Mod，无需导出 PCK。

打包脚本（`CONTRIBUTING.zh.md:46-54`，需 `uv`）：

```powershell
uv run python scripts/build_cli.py build
uv run python scripts/build_cli.py build --compat-targets all
uv run python scripts/build_cli.py pack --compat-targets 0.109.0
uv run python scripts/build_cli.py bundle
```

> `build` 默认 Debug 和最新目标；`pack` 默认 Release 和最新目标；`bundle` 默认 Release 和全部声明目标。

### 2.9 被引用时（消费方项目）NuGet 的自动行为

`STS2.RitsuLib.csproj:155-158` 决定包内容物路径：

```xml
<None Include="README.md" Pack="true" PackagePath="\"/>
<None Include="$(RitsuLibManifestGenerated)" Pack="true" PackagePath="contentFiles/any/any/mod_manifest.json"/>
<None Include="buildTransitive\STS2.RitsuLib.targets" Pack="true" PackagePath="buildTransitive/$(PackageId).targets"/>
```

消费方项目 Build 之后，包内 `buildTransitive\STS2.RitsuLib.targets` 会向 `$(RitsuLibDeployDir)` 部署框架运行时（第 24-30 行）：

```xml
<Copy SourceFiles="@(RitsuLibPackageSharedFiles)" DestinationFolder="$(RitsuLibDeployDir)\shared"/>
<Copy SourceFiles="@(RitsuLibPackageVariantFiles)" DestinationFolder="$(RitsuLibDeployDir)\compat\$(RitsuLibPackageCompatTarget)"/>
<Copy SourceFiles="$(RitsuLibPackageContentRoot)compat-target.txt" DestinationFolder="$(RitsuLibDeployDir)\compat\$(RitsuLibPackageCompatTarget)"/>
<Copy SourceFiles="@(RitsuLibPackageViewerFiles)" DestinationFiles="@(RitsuLibPackageViewerFiles->'$(RitsuLibDeployDir)\viewer\%(RecursiveDir)%(Filename)%(Extension)')" SkipUnchangedFiles="true"/>
<Copy SourceFiles="$(RitsuLibPackageContentRoot)loader\STS2-RitsuLib.dll;$(RitsuLibPackageContentRoot)mod_manifest.json;$(RitsuLibPackageContentRoot)ritsulib-variants.manifest" DestinationFolder="$(RitsuLibDeployDir)"/>
<Copy SourceFiles="$(RitsuLibPackageContentRoot)RitsuLib.References.props" DestinationFolder="$(RitsuLibDeployDir)"/>
<Copy SourceFiles="$(RitsuLibPackageContentRoot)assets.zip" DestinationFolder="$(RitsuLibDeployDir)"/>
```

注意：

- 触发条件是 `'$(RitsuLibDeployDir)' != ''`（第 8 行），`$(RitsuLibDeployDir)` **不由该 targets 定义**，需由子 Mod 项目自己给出（⚠️ 未在该 targets 内找到默认值）。
- 可用 `<RitsuLibAutoCopy>false</RitsuLibAutoCopy>` 关闭（第 3 行默认 `true`）。
- `compat-target.txt` 必须是 `0.x.y` 形式，否则报错：`The installed RitsuLib NuGet package has an invalid compatibility target.`（第 13 行）。

### 2.10 依赖游戏程序集的方式（本库自身构建）

`STS2-RitsuLib.csproj:142-144`：

```xml
<Reference Include="sts2" HintPath="$(Sts2DataDir)\sts2.dll" Private="False"/>
<Reference Include="0Harmony" HintPath="$(Sts2DataDir)\0Harmony.dll" Private="False"/>
<Reference Include="SmartFormat" HintPath="$(Sts2DataDir)\SmartFormat.dll" Private="False"/>
```

`Sts2DataDir` 来自 `Sts2PathDiscovery.props` 自动探测，或 `local.props` 的 `Sts2Dir`。`CONTRIBUTING.zh.md:29-32` 原文：

> 项目会自动定位本地游戏安装。需要手动指定路径时，参照 [local.props.template](local.props.template) 创建 `local.props`：
> - `Sts2Dir`：本地测试用的游戏安装目录。
> - `Sts2ApiSignatureRoot`：版本化 API signature 的根目录。所选目标和公共模块基线目标的 `<root>/<api-version>/` 目录均需包含 `sts2.dll`、`0Harmony.dll` 和 `SmartFormat.dll`。可复现的兼容构建应使用此配置；不设置时会引用已安装游戏的程序集，不能据此确认兼容旧版 API。

> 对子 Mod 作者的启示：**RitsuLib 自身不需要 Godot 工程**（`README.zh.md:93`：“库本身统一使用标准 .NET 的 Debug/Release 配置，显式引用 GodotSharp 和源码生成器，构建不需要 Godot 项目、编辑器或导出流水线。”），但子 Mod 若含 `.tscn` 场景仍需 Godot。

---

## 3. 内容注册模型

RitsuLib 的注册模型是**三层同构**的：`ContentPack`（链式 builder）→ `Registry`（每 Mod 一个）→ 底层注册项。文档原话（`docs\pages\guide\framework-design.md`）：

> 仅在条件注册、数组清单式注册、跨 Mod 复用集成代码时才直接用底层注册器。

### 3.1 ContentPack 是什么

`docs\pages\guide\content-packs-and-registries.md:96` 原文：

> `CreateContentPack(modId)` 返回链式 builder。把所有步骤加完后调用一次 `Apply()`。

最小可用示例（`README.zh.md:114-119`、`getting-started.md:265-270` 完全一致）：

```csharp
RitsuLibFramework.CreateContentPack("MyMod")
    .Card<MyCardPool, MyStrike>()
    .Relic<MyRelicPool, MyStarterRelic>()
    .Apply();
```

语义要点（`content-packs-and-registries.md:111`、`content-authoring-toolkit.md:331`）：

- Builder **按添加顺序**应用，`Apply()` 只调一次。
- 引用模型的解锁规则要放在模型注册**之后**。
- 同一模型不要同时用注解与 pack 注册（除非接受幂等跳过）。

### 3.2 Builder 方法全表（`content-packs-and-registries.md:98-109` 原文）

| 分类 | Builder 方法 |
| --- | --- |
| 核心模型 | `.Card<TPool,TCard>()`、`.Relic<TPool,TRelic>()`、`.Potion<TPool,TPotion>()`、`.Power<TPower>()`、`.Orb<TOrb>()` |
| 角色 | `.Character<TCharacter>()`、`.Character<TCharacter>(entry => ...)`、初始卡牌 / 遗物 / 药水辅助方法 |
| 世界内容 | `.Act<TAct>()`、`.Monster<TMonster>()`、`.ActEncounter<TAct,TEncounter>()`、`.GlobalEncounter<TEncounter>()`、`.SharedEvent<TEvent>()`、`.ActEvent<TAct,TEvent>()`、`.SharedAncient<TAncient>()`、`.ActAncient<TAct,TAncient>()` |
| 元数据 | `.Achievement<T>()`、`.Enchantment<T>()`、`.Affliction<T>()`、`.Badge<T>()`、`.Singleton<T>()`、modifier 相关方法 |
| 文本和 ID | `.CardKeywordOwnedByLocNamespace(...)`、`.KeywordOwned(...)`、`.CardTagOwned(...)` |
| UI 与卡堆 | `.CardPileOwned(...)`、`.TopBarButtonOwned(...)` |
| 时间线 | `.Story<T>()`、`.Epoch<T>()`、`.StoryEpoch<TStory,TEpoch>()`、timeline slot 辅助方法 |
| 解锁 | `.RequireEpoch<TModel,TEpoch>()`、`.UnlockEpochAfterWinAs<TCharacter,TEpoch>()` 以及 run / boss / elite 计数辅助方法 |
| 批量输入 | `.ContentManifest(...)`、`.KeywordManifest(...)`、`.PackManifest(...)`、`.Manifest(...)` |
| 逃生口 | `.Custom(ctx => ...)` |

`content-authoring-toolkit.md:314-329` 另外补充了几个 pack 专有方法：

| 区域 | 方法 |
| --- | --- |
| 稳定 Entry | 接收 `ModelPublicEntryOptions.FromStem(...)` 或 `FromFullPublicEntry(...)` 的重载 |
| 占位内容 | `.PlaceholderCard<TPool>(stem)`、`.PlaceholderRelic<TPool>(stem)`、`.PlaceholderPotion<TPool>(stem)` |
| Ancient | `.SharedAncient<T>()`、`.ActAncient<TAct,TAncient>()`、`.AncientOption<TAncient>(rule)` |
| 事件候选内容 | `.TrashHeapCard<T>()`、`.TrashHeapRelic<T>()` |

### 3.3 Registry 是什么 / 直接注册

`content-packs-and-registries.md:146-166` 原文：

> 每个 builder 方法都对应一个注册器调用。共享辅助库或条件注册逻辑可以直接使用注册器。

```csharp
var content = RitsuLibFramework.GetContentRegistry("MyMod");
content.RegisterCard<MyCardPool, MyStrike>();

var keywords = RitsuLibFramework.GetKeywordRegistry("MyMod");
keywords.RegisterCardKeywordOwnedByLocNamespace("bleeding");
```

注册器获取表（原文）：

| 注册器 | 获取方式 |
| --- | --- |
| 内容 | `RitsuLibFramework.GetContentRegistry(modId)` |
| 关键词 | `RitsuLibFramework.GetKeywordRegistry(modId)` |
| 时间线 | `RitsuLibFramework.GetTimelineRegistry(modId)` |
| 解锁 | `RitsuLibFramework.GetUnlockRegistry(modId)` |
| 卡牌标签 | `RitsuLibFramework.GetCardTagRegistry(modId)` |
| 卡堆 | `RitsuLibFramework.GetCardPileRegistry(modId)` |
| 顶栏按钮 | `RitsuLibFramework.GetTopBarButtonRegistry(modId)` |
| SmartFormat | `RitsuLibFramework.GetSmartFormatRegistry(modId)` |

`terminology.md` 定义：“Registry（每 Mod 独立，如 `ModContentRegistry`/`ModKeywordRegistry`/`ModUnlockRegistry`）”。

### 3.4 注解式注册（CLR attributes）

先决条件（`content-packs-and-registries.md:68` / `getting-started.md:127`）：

> 先通过 `ModTypeDiscoveryHub.RegisterModAssembly(modId, assembly)` 注册程序集。

注解全表（`content-packs-and-registries.md:70-81` 原文）：

| 分类 | 注解 |
| --- | --- |
| 池内容 | `RegisterCard`、`RegisterRelic`、`RegisterPotion` |
| 独立模型 | `RegisterCharacter`、`RegisterPower`、`RegisterOrb`、`RegisterAchievement`、`RegisterSingleton` |
| 世界内容 | `RegisterAct`、`RegisterMonster`、`RegisterGlobalEncounter`、`RegisterActEncounter` |
| 事件 | `RegisterSharedEvent`、`RegisterActEvent`、`RegisterSharedAncient`、`RegisterActAncient`、`RegisterTrashHeapCard`、`RegisterTrashHeapRelic` |
| 池 | `RegisterSharedCardPool`、`RegisterSharedRelicPool`、`RegisterSharedPotionPool` |
| 关键词与 ID | `RegisterOwnedKeyword`、`RegisterOwnedCardKeyword`、`RegisterOwnedCardTag` |
| 时间线 | `RegisterStory`、`RegisterEpoch`、`RegisterStoryEpoch`、`AutoTimelineSlot*` |
| 解锁 | `RequireEpoch`、`RequireAllCardsInPool`、`RegisterEpochCards`、`RegisterEpochRelicsFromPool`、`UnlockEpochAfter*` |
| UI | `RegisterOwnedCardPile`、`RegisterOwnedTopBarButton` |
| 特殊映射 | `RegisterArchaicToothTranscendence`、`RegisterTouchOfOrobasRefinement` |

继承规则（`content-packs-and-registries.md:86-88` 原文，**踩坑点**）：

> 注解放在抽象基类上时，只有设置 `Inherit = true` 才会传给派生类。继承按逻辑注册槽位解析，每个槽位采用最近的声明。例如，具体卡牌直接声明的 `RegisterCard` 会替换继承的 `RegisterCard`，即使二者指定不同卡池，也不会把卡同时加入两个池。只修改 starter 数量、节点挂载场景路径、时间线位置或解锁阈值时，同样会替换继承配置。不同目标 ID 或作用域的注册仍会累加，例如针对不同纪元的多个 `RequireEpoch`。同一个类重复声明同一逻辑槽位会报错。

### 3.5 卡牌 / 卡池（可运行示例，原文）

`getting-started.md:234-251`：

```csharp
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

public sealed class MyCardPool : TypeListCardPoolModel
{
    public override string Title => "My Cards";
    public override string EnergyColorName => "orange";
    public override string CardFrameMaterialPath => "card_frame_orange";
    public override Color DeckEntryCardColor => new("d58b2f");
    public override bool IsColorless => false;
}

[RegisterCard(typeof(MyCardPool))]
public sealed class MyStrike
    : ModCardTemplate(1, CardType.Attack, CardRarity.Common, TargetType.SingleEnemy)
{
    public override void Use(ICombatContext ctx, ICreatureState user, ICreatureState? target)
    {
        ctx.DealDamage(user, target, Damage);
    }
}
```

注意：`ModCardTemplate` 用**主构造函数**传 `(cost, type, rarity, target)`，不是属性覆写。

### 3.6 遗物 / 药水 / 能力

模型模板表（`content-authoring-toolkit.md:362-374` 原文）：

| 模型 | 模板 |
| --- | --- |
| 卡牌 | `ModCardTemplate` |
| 遗物 | `ModRelicTemplate` |
| 药水 | `ModPotionTemplate` |
| 能力 | `ModPowerTemplate` |
| 角色 | `ModCharacterTemplate<TCardPool, TRelicPool, TPotionPool>` |
| 事件 | `ModEventTemplate` |
| Ancient 事件 | `ModAncientEventTemplate` |
| Encounter / Monster / Act | `ModEncounterTemplate`、`ModMonsterTemplate`、`ModActTemplate` |
| Story / Epoch | `ModStoryTemplate`、`ModEpochTemplate` |

同页提醒（第 376 行）：

> 大多数显示文本仍然应写在本地化 JSON 里。游戏基类已经从 `LocString` 表读取文本时，不要在模型上编造不存在的 `Title` 或 `Description` 覆写。

批量注册四种内容（`content-authoring-toolkit.md:303-312`）：

```csharp
RitsuLibFramework.CreateContentPack("MyMod")
    .Card<MyCardPool, MyStrike>()
    .Relic<MyRelicPool, MyStarterRelic>()
    .Potion<MyPotionPool, MyPotion>()
    .Power<MyPower>()
    .ActEvent<MyAct, MyEvent>()
    .CardKeywordOwnedByLocNamespace("bleeding")
    .Apply();
```

遗物示例（`character-and-unlock-scaffolding.md:106-110`）：

```csharp
[RegisterRelic(typeof(MyRelicPool))]
[RegisterCharacterStarterRelic(typeof(MyCharacter), Order = 0)]
public sealed class MyStarterRelic : ModRelicTemplate
{
}
```

⚠️ 未确认：仓库文档未给出 `ModPowerTemplate` 的完整可运行示例（只有类型名与 `.Power<TPower>()` 调用），也未给出药水 `ModPotionTemplate` 的构造函数签名。

### 3.7 稳定 Entry 与 manifest 数组

稳定 Entry 覆写（`content-authoring-toolkit.md:319` 及英文 280 行）：

```csharp
[RegisterCard(typeof(MyCardPool), StableEntryStem = "my_strike")]
```

或 pack 重载：`ModelPublicEntryOptions.FromStem(...)` / `FromFullPublicEntry(...)`。`FullPublicEntry` 只用于兼容已发布完整 Entry，不可与 `StableEntryStem` 同用；不要在继承型基类注解上设置二者（`content-authoring-toolkit.md:254`）。

Manifest 数组（`content-packs-and-registries.md:199-211`）：

```csharp
IContentRegistrationEntry[] content =
[
    new CardRegistrationEntry<MyCardPool, MyStrike>(),
    new RelicRegistrationEntry<MyRelicPool, MyRelic>(),
];

RitsuLibFramework.CreateContentPack("MyMod")
    .ContentManifest(content)
    .KeywordManifest(keywordEntries)
    .PackManifest(timelineAndUnlockEntries)
    .Apply();
```

### 3.8 Entry ID 与命名规则（**最容易踩坑**）

`content-authoring-toolkit.md` 原文：

> `<MODID>_<CATEGORY>_<TYPENAME>`；`MyMod`+card+`MyStrike` → `MY_MOD_CARD_MY_STRIKE`；用于存档、模型 ID、本地化 key、资源默认路径、解锁规则、跨 Mod 引用；发布后视为稳定。

`terminology.md` 归一化规则：

- 公开 stem 归一化为全大写下划线；非字母数字分隔符→`_`；驼峰拆开。
- `MyMod` → `MY_MOD`；`com.example.my-mod` → `COM_EXAMPLE_MY_MOD`；`StarterRelic` → `STARTER_RELIC`。
- owned keyword/cardtag/cardpile/topbar 的中间段固定为 `KEYWORD`/`CARDTAG`/`CARDPILE`/`TOPBARBUTTON`。

⚠️ 严重警告（原文）：

> 必须用可读 PascalCase：避免 `TESTCARD` 这类全大写（原版 regex 会拆成 `T_ES_TC_AR_D`），缩写写 `UrlParser` 不写 `URLParser`。

### 3.9 注册时机

`content-packs-and-registries.md:231-233` 原文：

> 内容注册应在 Mod 初始化入口执行。RitsuLib 会在游戏完成模型初始化前冻结内容注册。冻结后再添加模型属于无效操作。
>
> `ContentRegistrationClosedEvent` 只适合诊断，不要等这个事件发生后再注册内容。

Mod 初始化入口完整样例（`getting-started.md:130-160`，含 `using`）：

```csharp
using System.Reflection;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using STS2RitsuLib;
using STS2RitsuLib.Interop;
using STS2RitsuLib.Patching.Core;

[ModInitializer(nameof(Initialize))]
public static class MyModEntry
{
    public const string ModId = "MyMod";
    public static Logger Logger { get; private set; } = null!;

    public static void Initialize()
    {
        var assembly = Assembly.GetExecutingAssembly();

        Logger = RitsuLibFramework.CreateLogger(ModId);
        ModTypeDiscoveryHub.RegisterModAssembly(ModId, assembly);
        RitsuLibFramework.EnsureGodotScriptsRegistered(assembly, Logger);

        var patcher = RitsuLibFramework.CreatePatcher(ModId, "main");
        patcher.RegisterPatches<MyModPatches>();
        RitsuLibFramework.ApplyRequiredPatcher(patcher, DisableMod);
    }

    private static void DisableMod()
    {
        // 必要补丁无法应用时，在这里关闭你自己的 Mod。
    }
}
```

> 只有 Mod 里有挂在 `.tscn` 场景上的 C# 脚本时，才需要 `EnsureGodotScriptsRegistered(...)`。纯模型或纯补丁 Mod 可以省略。（`getting-started.md:163`）

---

## 4. 角色与解锁

### 4.1 角色最小定义

`character-and-unlock-scaffolding.md:78-89` 原文：

```csharp
public sealed class MyCharacter
    : ModCharacterTemplate<MyCardPool, MyRelicPool, MyPotionPool>
{
    public override CharacterAssetProfile AssetProfile => new()
    {
        Ui = new() { CharacterSelectIconPath = "res://MyMod/images/character/icon.png" }
    };

    public override bool RequiresEpochAndTimeline => true;
}
```

> 角色名称和代词写在 `characters.json`。（第 91 行）

⚠️ 未确认：`characters.json` 的具体 key 名（如代词键名）文档未列出，只给出表名 `characters` 与“代词 key / 卡牌修饰文本 / 解锁文本”（`localization-and-keywords.md:106`）。

### 4.2 初始牌组 / 初始遗物

注解式（`character-and-unlock-scaffolding.md:93-111`）：

```csharp
[RegisterCharacter]
public sealed class MyCharacter
    : ModCharacterTemplate<MyCardPool, MyRelicPool, MyPotionPool>
{
}

[RegisterCard(typeof(MyCardPool))]
[RegisterCharacterStarterCard(typeof(MyCharacter), 4, Order = 10)]
public sealed class MyStrike : ModCardTemplate(1, CardType.Attack, CardRarity.Common, TargetType.SingleEnemy)
{
}

[RegisterRelic(typeof(MyRelicPool))]
[RegisterCharacterStarterRelic(typeof(MyCharacter), Order = 0)]
public sealed class MyStarterRelic : ModRelicTemplate
{
}
```

pack 式（`character-and-unlock-scaffolding.md:115-125`）：

```csharp
RitsuLibFramework.CreateContentPack("MyMod")
    .Character<MyCharacter>(c => c
        .AddStartingRelic<MyStarterRelic>(1, order: 0)
        .AddStartingCard<MyStrike>(4, order: 10)
        .AddStartingCard<MyDefend>(4, order: 20))
    .Card<MyCardPool, MyStrike>()
    .Card<MyCardPool, MyDefend>()
    .Relic<MyRelicPool, MyStarterRelic>()
    .Apply();
```

顺序规则（第 129 行原文）：

> `Order` 控制每类初始内容列表中的排序。值越小越靠前；相同 order 按注册插入顺序排列。`count` 会在同一个排序位置添加多份副本，适合四张打击、四张防御这类初始牌。初始遗物和初始药水也使用同一规则。

反模式（第 127 行）：

> 优先使用 additive starter registration，不要在新项目里覆写旧的 `StartingDeckTypes`、`StartingRelicTypes` 或 `StartingPotionTypes`。

### 4.3 可见性控制

`character-and-unlock-scaffolding.md:157-163` 原表：

| 属性 | 用途 |
| --- | --- |
| `RequiresEpochAndTimeline` | 不参与原版 epoch / timeline 假设的角色设为 `false`。 |
| `HideFromVanillaCharacterSelect` | 从原版角色选择列表隐藏。 |
| `AllowInVanillaRandomCharacterSelect` | 控制是否能被随机角色选中。 |
| `HideInCardLibraryCompendium` | 隐藏图鉴里的角色卡池筛选。 |
| `CardLibraryCompendiumPlacementRules` | 控制角色卡池筛选的排序或相邻位置。 |

> 如果角色应从普通 UI 游玩，保留 `RequiresEpochAndTimeline = true`，并注册正确的 story / epoch。（第 165 行）

### 4.4 解锁规则

`character-and-unlock-scaffolding.md:208-219` 原文：

```csharp
public sealed class MyFirstEpoch : ModEpochTemplate
{
    public override string Id => "MY_MOD_FIRST_EPOCH";
}

RitsuLibFramework.CreateContentPack("MyMod")
    .Epoch<MyFirstEpoch>()
    .RequireEpoch<MyRareCard, MyFirstEpoch>()
    .UnlockEpochAfterWinAs<MyCharacter, MyFirstEpoch>()
    .Apply();
```

常用规则（`character-and-unlock-scaffolding.md:223-231` 原表）：

| 规则 | 含义 |
| --- | --- |
| `.RequireEpoch<TModel, TEpoch>()` | 获得 epoch 前隐藏模型。 |
| `.UnlockEpochAfterRunAs<TCharacter, TEpoch>()` | 使用该角色完成任意 run 后授予。 |
| `.UnlockEpochAfterWinAs<TCharacter, TEpoch>()` | 获胜后授予。 |
| `.UnlockEpochAfterAscensionWin<TCharacter, TEpoch>(level)` | 达到指定进阶等级并获胜后授予。 |
| `.UnlockEpochAfterRunCount<TEpoch>(count, requireVictory)` | 按全局 run 次数授予。 |
| `.UnlockEpochAfterEliteVictories<TCharacter, TEpoch>(count)` | 按精英胜利计数授予。 |
| `.UnlockEpochAfterBossVictories<TCharacter, TEpoch>(count)` | 按 Boss 胜利计数授予。 |

做新角色的完整清单（据以上各节归纳）：

1. `ModCharacterTemplate<TCardPool, TRelicPool, TPotionPool>` 子类 + `AssetProfile`。
2. 三个池模型（`TypeListCardPoolModel` / 遗物池 / 药水池）。
3. 初始牌与初始遗物（additive 注册）。
4. `characters.json` 里的名字与代词。
5. `ModEpochTemplate` + `.RequireEpoch` / `.UnlockEpochAfter*` 解锁链（若 `RequiresEpochAndTimeline = true`）。
6. 视觉/场景资源（见第 8 节）。

---

## 5. 本地化机制

### 5.1 两套文本系统

`localization-and-keywords.md:29-36` 原文：

> 游戏内容使用游戏本地化表。你自己的 UI 文本使用 `I18N`。

| 用途 | 系统 |
| --- | --- |
| 卡牌/遗物/角色等游戏内容 | 游戏 loc 表（`cards`/`relics`/…） |
| 设置界面、调试面板、小型 Mod UI | 通过 `CreateModLocalization(...)` 创建 `I18N` |
| 某个游戏 API 要求 `LocString`，但文本来自你的 JSON | 注册 `I18N` 虚拟 loc table |

### 5.2 key 规则

公开 Entry 就是本地化 stem（`localization-and-keywords.md:92`）：

```text
MY_MOD_CARD_MY_STRIKE
```

表与 key 对照（`localization-and-keywords.md:100-112` 原表）：

| 模型 | 表 | 常用 key |
| --- | --- | --- |
| 卡牌 | `cards` | `{ENTRY}.title`、`{ENTRY}.description`、`{ENTRY}.selectionScreenPrompt` |
| 遗物 | `relics` | `{ENTRY}.title`、`{ENTRY}.description`、`{ENTRY}.flavor`、`{ENTRY}.selectionScreenPrompt` |
| 药水 | `potions` | `{ENTRY}.title`、`{ENTRY}.description`、`{ENTRY}.selectionScreenPrompt` |
| 能力 | `powers` | `{ENTRY}.title`、`{ENTRY}.description` |
| 角色 | `characters` | `{ENTRY}.title`、代词 key、卡牌修饰文本、解锁文本 |
| Act | `acts` | `{ENTRY}.title` |
| Encounter | `encounters` | `{ENTRY}.title`、`{ENTRY}.loss`、`{ENTRY}.customRewardDescription` |
| 事件 | `events` | `{ENTRY}.pages.<PAGE>.description`、`{ENTRY}.pages.<PAGE>.options.<OPTION>` |
| Ancient 事件 | `ancients` | 事件页面 key，加上 `talk` 对话 key |
| Epoch | `epochs` | `{ID}.title`、`{ID}.description`、`{ID}.unlockInfo`、`{ID}.unlockText` |
| 卡堆 / 顶栏按钮 / 通用 tooltip | `static_hover_tips` | `{ID}.title`、`{ID}.description`；卡堆还使用 `{ID}.empty` |

### 5.3 文件位置

`cards/eng.json` 与中文同 key（`localization-and-keywords.md:114-129`）：

```json
{
  "MY_MOD_CARD_MY_STRIKE.title": "Measured Strike",
  "MY_MOD_CARD_MY_STRIKE.description": "Deal {Damage} damage."
}
```

```json
{
  "MY_MOD_CARD_MY_STRIKE.title": "精准打击",
  "MY_MOD_CARD_MY_STRIKE.description": "造成 {Damage} 点伤害。"
}
```

- 文件名用游戏语言码：`eng.json`、`zhs.json`、`jpn.json`（`localization-and-keywords.md` 正文）。
- 表名即目录名（`docs` 里写作 `cards/eng.json`），实际 Mod 内路径 ⚠️ 未在文档中给出完整 `res://` 前缀示例；`I18N` 一方则明确给了 `res://MyMod/localization/settings`（见 5.6）。

### 5.4 事件与 Ancient 对话 key

事件 key 辅助方法（`localization-and-keywords.md:166-170`，`ModEventTemplate`/`ModAncientEventTemplate` 的 protected 成员）：

```csharp
protected string ModOptionKey(string pageName, string optionName);
protected string InitialOptionKey(string optionName);
protected LocString PageDescription(string pageName);
```

事件 Entry 为 `MY_MOD_EVENT_QUIET_DOOR` 时（第 174-180 行）：

```json
{
  "MY_MOD_EVENT_QUIET_DOOR.pages.INITIAL.description": "墙上有一扇安静的门。",
  "MY_MOD_EVENT_QUIET_DOOR.pages.INITIAL.options.OPEN": "[打开] 穿过去。",
  "MY_MOD_EVENT_QUIET_DOOR.pages.DONE.description": "房间又安静了。"
}
```

> 发布后保持 page 与 option 名稳定——它们是玩家本地化与事件选择历史的一部分。

Ancient 对话 key（结构见 `localization-and-keywords.md:186-315`）：

```
<ANCIENT_ENTRY>.talk.<CHARACTER_ENTRY>.<DIALOGUE_INDEX>-<LINE_INDEX>.<speaker>
```

- `speaker` ∈ `ancient` | `char`；行号后加 `r` 表示重复对话（同一 dialogue 必须统一加或不加）。
- 读取顺序：`{ancient}.talk.firstVisitEver.*` → `{ancient}.talk.<CHARACTER_ENTRY>.*` → `{ancient}.talk.ANY.*`。
- 可选后缀/参数：`-attack`（`None`/`Player`/`Architect`/`Both`）、`-startattack`/`-endattack`、`-visit`；行 key 加 `.sfx` 指定 FMOD 事件（如 `"event:/sfx/ui/enchant_simple"`）。
- 建筑师在同一 `ancients` 表用 `THE_ARCHITECT.talk.<CHARACTER_ENTRY>.*`。

### 5.5 关键词

（`localization-and-keywords.md:395-460` 原文）

```csharp
[RegisterOwnedCardKeyword(
    "bleeding",
    IconPath = "res://MyMod/images/keywords/bleeding.png")]
public sealed class MyKeywordRegistrations
{
}
```

```csharp
RitsuLibFramework.CreateContentPack("MyMod")
    .CardKeywordOwnedByLocNamespace(
        localKeywordStem: "bleeding",
        iconPath: "res://MyMod/images/keywords/bleeding.png")
    .Apply();
```

两种写法都生成 `MY_MOD_KEYWORD_BLEEDING`，文本写 `card_keywords`：

```json
{
  "MY_MOD_KEYWORD_BLEEDING.title": "流血",
  "MY_MOD_KEYWORD_BLEEDING.description": "回合结束时失去生命。"
}
```

能量图标（仅此前缀可用）：

```json
{
  "MY_MOD_KEYWORD_BLEEDING.description": "下一张牌的耗能为 0{energyPrefix:energyIcons(1)}。"
}
```

> 这里仅提供能量图标前缀。关键词悬浮提示不绑定具体卡牌实例，因此其中不能使用 `{Damage}`、`{Block}` 等卡牌动态变量。

挂到卡上：

```csharp
protected override IEnumerable<string> RegisteredKeywordIds =>
[
    "MY_MOD_KEYWORD_BLEEDING"
];
```

```csharp
card.AddModKeyword("MY_MOD_KEYWORD_BLEEDING");
if (card.HasModKeyword("MY_MOD_KEYWORD_BLEEDING"))
{
    // ...
}
```

> 遗物、药水和能力模板中的关键词列表只用于显示 hover tip。玩法行为需要写在模型自己的逻辑里。

### 5.6 `I18N`（自有 UI 文本）

`localization-and-keywords.md:516-521`：

```csharp
var i18n = RitsuLibFramework.CreateModLocalization(
    modId: "MyMod",
    instanceName: "settings",
    pckFolders: ["res://MyMod/localization/settings"]);
var label = i18n.Get("settings.enabled", "启用");
```

- 默认回退遵循游戏行为：非英语先加载当前语言，再用 `eng.json` 补缺失 key；要换兜底语言用 `CreateModLocalizationWithFallback(...)`。
- 桥接到 `LocString`（第 538-541 行）：

```csharp
var loc = RitsuLibFramework.CreateModLocalization("MyMod", "ui");
RitsuLibFramework.RegisterI18NLocTableBridge("MyMod", loc);
var tableId = RitsuLibFramework.GetI18NLocTableId("MyMod");
var title = new LocString(tableId, "settings.enabled");
```

> 桥接不会向游戏的本地化表集合插入条目。`I18N.Changed` 触发时，RitsuLib 会刷新自身持有的表快照；`I18N` 实例释放时自动注销。

### 5.7 与 BaseLib 本地化机制的差异（有原文可引的部分）

| 维度 | RitsuLib | BaseLib（据 `10_baselib_core.md`） |
| --- | --- | --- |
| 主要形态 | 游戏 loc 表 JSON（`cards/<lang>.json` 等）+ `I18N` 自有 JSON | 游戏 loc 表 + SimpleLoc 简写（`#` 前缀）+ `ILocalizationProvider` 代码内本地化 |
| 兜底语言 | `CreateModLocalizationWithFallback(...)`；内容表沿用游戏 fallback | `DefaultLoc.Set(ModId, "zhs")` |
| 简写语法 | 文档中**未提供** SimpleLoc 等价物；卡片描述使用 `{Damage}` / `{Damage:diff()}` 风格 | `!D!` / `*Word` / `-old-+new+` / `[E?]` |
| 动态变量 tooltip | `ModCardVars.Int("heat", Heat).WithSharedTooltip("MY_MOD_HEAT", ...)`，读 `static_hover_tips` | `WithTooltip()` 挂在 `DynamicVar` 上，key 形如 `MODNAME-VAR_NAME.title` |
| 类型文本（type plaque） | `ICustomTypeTextCard` 刻意与 BaseLib 契约一致，且两者可叠加（先 BaseLib 后 RitsuLib） | 同一契约的原始实现 |

⚠️ 未确认：RitsuLib 的 `static_hover_tips` key 用下划线（`MY_MOD_HEAT`），BaseLib 用 `MODNAME-VAR_NAME`（连字符）——两者 key 风格不同是否会导致同一 Mod 混用时冲突，文档未说明。

---

## 6. 动态变量 / 卡牌数值工具

命名空间（`card-dynamic-var-toolkit.md`）：

```csharp
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Cards.DynamicVars;
```

### 6.1 最小用法

`card-dynamic-var-toolkit.md:48-52`：

```csharp
public override DynamicVarSet DynamicVars => new()
{
    ModCardVars.Int("damage", Damage),
    ModCardVars.Computed("block", 3, card => card?.Upgraded == true ? 5 : 3),
};
```

选择原则（原文）：

- 值已存在于卡牌 → 普通 `IntVar`。
- 显示值依赖目标 / 升级 / 预览 → `ComputedDynamicVar`。

### 6.2 强类型快捷方法

`ModCardVars` 提供：`Bool`、`Cards`、`Damage`、`OstyDamage`、`Block`、`Gold`、`Heal`、`HpLoss`、`MaxHp`、`Repeat`、`Forge`、`Summon`、`Energy`、`Stars`、`Power<T>`；有原版默认名的变量都有具名重载。

### 6.3 伤害 / 格挡包装（走原版 hook）

`card-dynamic-var-toolkit.md:192-196`：

```csharp
public override DynamicVarSet DynamicVars => new()
{
    ModCardVars.ComputedDamage("damage", 6, (card, target) => BaseDamage + BonusDamage(card, target)),
    ModCardVars.ComputedBlock("block", 5, card => card?.IsUpgraded == true ? 8 : 5),
};
```

> 这类会走力量/敏捷/易伤/脆弱/附魔预览规则；`ComputedOstyDamage` 让 Osty 视为伤害来源；预览基础值不同可传 preview base factory `(card, mode, target, runGlobalHooks) => ...`；不应走伤害/格挡 hook 时用普通 `Computed`。

### 6.4 上下文工厂（读其他变量 / 目标状态）

`card-dynamic-var-toolkit.md:109-126` 原文：

```csharp
public override DynamicVarSet DynamicVars => new()
{
    ModCardVars.Int("Heat", Heat),
    ModCardVars.ComputedDamage(
        "Damage",
        static ctx =>
        {
            var heat = ctx.GetCardIntOrDefault("Heat");
            var targetBonus = ctx.HasTarget && ctx.IsInCombat
                ? ResolveTargetBonus(ctx.CombatState, ctx.Target)
                : 0m;

            return ctx.BaseValue + heat + targetBonus + (ctx.IsUpgraded ? 3m : 0m);
        },
        baseValue: 6),
};
```

原文补充（第 128、136、138 行）：

- 实时值和预览共用一个 `ComputedDynamicVarContext`。
- 上下文 factory 位于**第二个参数**，因此不会让已有的 `Computed(name, baseValue, card => ...)` 调用产生歧义。
- 建议用 `static` factory：动态变量随卡牌克隆，静态 factory 不会意外保留创建时的卡牌实例。

`ComputedDynamicVarContext` 成员分组（原文）：

- 求值状态：`IsCurrentValue`/`IsPreview`/`IsNormalPreview`/`IsUpgradePreview`/`IsMultiTargetPreview`/`ShouldRunGlobalHooks`
- 卡牌：`Card`/`ModelOwner`/`IsMutableCard`/`IsCanonicalCard`/`IsUpgraded`/`IsEnchantmentPreview`
- 所有权：`Player`/`SourceCreature`/`RunState`/`CombatState`/`CardScope` 及 `Has...`
- 位置：`IsInRun`/`IsInCombat`/`IsCardInCombat`
- 变量读取：`TryGetCardVar<T>`/`GetRequiredCardVar<T>`/`GetCardBaseValueOrDefault`/`GetCardIntOrDefault`/`EvaluateCardVarOrDefault`

上下文重载挂在 `Computed`、`ComputedEnergy`、`ComputedStars`、`ComputedPower<T>`、`ComputedPowerAmountGiven<T>`、`ComputedDamage`、`ComputedOstyDamage`、`ComputedBlock` 上，factory 为第二参数。建议用 `static` factory（变量随卡克隆，静态不保留卡实例）。

### 6.5 能量 / 星星 / 能力层数图标

`card-dynamic-var-toolkit.md:270-274`：

```csharp
public override DynamicVarSet DynamicVars => new()
{
    ModCardVars.ComputedEnergy("EnergyGain", 1, card => ResolveEnergyGain(card)),
    ModCardVars.ComputedStars("StarGain", 1, card => ResolveStarGain(card)),
    ModCardVars.ComputedPower<StrengthPower>("StrengthPower", 2, card => ResolveStrength(card)),
};
```

本地化保留 formatter：`"{EnergyGain:energyIcons()}"`、`"{StarGain:starIcons()}"`、`"{StrengthPower:diff()}"`；固定单能量图标用 `{energyPrefix:energyIcons(1)}`。`ComputedPower<T>` 默认不跑能力层数 hook；要走原版 `PowerVar<T>` 预览路径用 `ComputedPowerAmountGiven<T>`。

### 6.6 Tooltip 与安全读取

```csharp
ModCardVars.Int("heat", Heat)
    .WithSharedTooltip("MY_MOD_HEAT", "res://MyMod/images/ui/heat.png");
```

读 `static_hover_tips` 的 `MY_MOD_HEAT.title`/`.description`；自定义布局用 `.WithTooltip(var => new HoverTip(...))`。

安全读取：`card.DynamicVars.GetIntOrDefault("damage")` / `HasPositiveValue("heat")` / `GetRequired<DamageVar>("Damage")` / `EvaluateValueOrDefault("ComputedDamage", target: target)`——带 `OrDefault`/`Try` 的不抛异常，`Required` 抛具体异常。

### 6.7 与 BaseLib 的差异

- BaseLib 侧有 `DisplayVar<ModelType>`（派生文本）与 `Dynamic Variable Tooltips`（见 `10_baselib_core.md` §6/§7）。
- RitsuLib 侧对应能力是 `ModCardVars.Computed*` + `ComputedDynamicVarContext` + `WithSharedTooltip`，**没有** `DisplayVar` 同名类型（⚠️ 未在 RitsuLib 文档中发现等价物，也未发现“不支持”的明示）。
- RitsuLib 的差异点在于：伤害/格挡包装会主动接入原版的 power/易伤/脆弱/附魔预览管线，并区分 `IsCurrentValue` / `IsPreview` 等求值状态——这是文档明确强调的。

---

## 7. 生命周期事件与 patch

### 7.1 何时用事件、何时用 patch

`lifecycle-events.md:39` 原文：

> Mod 需要游戏时机但不需要自己拥有 Harmony patch 时，使用生命周期事件。

### 7.2 订阅 API

```csharp
var subscription = RitsuLibFramework.SubscribeLifecycle<GameReadyEvent>(evt =>
{
    Logger.Info($"Game ready: {evt.Game.Name}");
});
```

临时 handler（第二个参数给 `sub`）：

```csharp
RitsuLibFramework.SubscribeLifecycle<CombatStartingEvent>((evt, sub) =>
{
    PrepareForCombat(evt.RunState);
    sub.Dispose();
});
```

> 可重放事件默认会立即补发给后订阅者。只想接收未来事件时，传 `replayCurrentState: false`。

### 7.3 事件清单（`lifecycle-events.md:87-96` 原表）

| 时机 | 事件 |
| --- | --- |
| 框架启动 | `FrameworkInitializingEvent`、`FrameworkInitializedEvent` |
| 模型设置 | `ContentRegistrationClosedEvent`、`ModelRegistryInitializedEvent`、`ModelIdsInitializedEvent`、`ModelPreloadingCompletedEvent` |
| 游戏节点 | `GameTreeEnteredEvent`、`GameReadyEvent` |
| 档位与存档 | `ProfileIdInitializedEvent`、`ProfileSwitchingEvent`、`ProfileSwitchedEvent`、`RunSavingEvent`、`RunSavedEvent`、`ProgressSavingEvent`、`ProgressSavedEvent`、`ProfileDeletingEvent`、`ProfileDeletedEvent` |
| Run 流程 | `RunStartedEvent`、`RunLoadedEvent`、`RunEndedEvent`、`RoomEnteringEvent`、`RoomEnteredEvent`、`RoomExitedEvent`、`ActEnteringEvent`、`ActEnteredEvent` |
| 战斗 | `CombatStartingEvent`、`CombatEndedEvent`、`CombatVictoryEvent`、`SideTurnStartingEvent`、`SideTurnStartedEvent`、`CardPlayingEvent`、`CardPlayedEvent` |
| 战斗资源 | `EnergyGainedEvent`、`EnergyResetEvent`、`EnergySpentEvent`、`StarsGainedEvent`、`StarsSpentEvent` |
| 卡牌 | `CardMovedBetweenPilesEvent`、`CardDrawnEvent`、`CardDiscardedEvent`、`CardExhaustedEvent`、`BeforeFlushEvent`、`CardsFlushedEvent` |
| 奖励与物品栏 | `GoldGainedEvent`、`GoldLostEvent`、`PotionProcuredEvent`、`PotionDiscardedEvent`、`RelicObtainedEvent`、`RelicRemovedEvent`、`RewardTakenEvent` |
| 解锁 | `EpochObtainedEvent`、`EpochRevealedEvent`、`UnlockIncrementedEvent` |

版本注意（第 114 行）：

> `CardRetainedEvent` 在较新 host API 上已过时。需要同时观察 retained 和 flushed cards 时，使用 `CardsFlushedEvent`。

### 7.4 Patcher 分层

`patching-guide.md:26-36` 原文：

```csharp
var patcher = RitsuLibFramework.CreatePatcher("MyMod", "combat");
patcher.RegisterPatches<MyCombatPatch>();
RitsuLibFramework.ApplyRequiredPatcher(patcher, DisableMod);
```

> 每个逻辑区域使用一个 patcher。必要 patcher 通过 `ApplyRequiredPatcher` 应用，这样关键失败时 Mod 可以关闭自己。
> 某个可选功能即使失败也不应关闭整个 Mod 时，把它放进独立 patcher。

### 7.5 `IPatchMethod`（强类型目标声明）

`patching-guide.md:87-104` 原文：

```csharp
public sealed class MyCombatPatch : IPatchMethod
{
    public static string PatchId => "my_mod_combat_patch";
    public static string Description => "Adjust combat start behavior";
    public static bool IsCritical => true;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(CombatRoom), "OnEnter"),
    ];

    public static void Postfix(CombatRoom __instance)
    {
        // Harmony postfix body.
    }
}
```

> 目标方法有重载时，使用 `new ModPatchTarget(type, methodName, parameterTypes)`。只有可选兼容目标才使用 `ignoreIfMissing: true`。

工厂辅助（`patching-guide.md:110-118`）：

```csharp
public static ModPatchTarget[] GetTargets() =>
[
    PatchTarget.Method<CombatRoom>("OnEnter"),
    PatchTarget.Method<SaveManager>(nameof(SaveManager.SaveRun), typeof(AbstractRoom), typeof(bool)),
    PatchTarget.Getter<Player>(nameof(Player.Piles)),
    PatchTarget.OptionalGetter<PowerModel>("PackedIconPath"),
];
```

### 7.6 私有成员访问

`patching-guide.md:128-130` 起：

```csharp
private static readonly AccessTools.FieldRef<NCombatUi, CombatState> StateRef =
    PrivateAccess.FieldRef<NCombatUi, CombatState>("_state");
```

另有 `PrivateAccess.DeclaredGetterDelegate<NCardPlay, Func<NCardPlay, CardModel?>>("Card")`、`PrivateAccess.DeclaredMethodDelegate<NCardPlay, Action<NCardPlay, bool>>("Cleanup", typeof(bool))`。原文：“It wraps `AccessTools` with required-member checks, so missing members fail with clearer errors during patch initialization.”

### 7.7 动态补丁与 Transpiler

```csharp
patcher.RegisterDynamicPatch(new DynamicPatchInfo(
    id: "my_mod_dynamic_target",
    originalMethod: resolvedMethod,
    patchType: typeof(MyDynamicPatch),
    isCritical: false,
    description: "Optional runtime target"));
patcher.PatchAll();
```

Transpiler 用 `HarmonyIl` / `HarmonyIlPattern` / `HarmonyIlRewriter`（`From`/`Sequence`/`IsLdstr`/`IsLdloc`/`IsCall`/`IsStloc`/`TryInsertAfterFirst`/`report.RequireSucceeded()`/`RequireExactly(1)`/`InstructionsChecked`）；async 用 `HarmonyAsyncTaskBridge.After(...)` + `HarmonyAsyncIl.RedirectAwaitedCalls`/`ReplaceAwaitedCalls`。

发布检查（`patching-guide.md` 末尾）：稳定 `PatchId`、可跳过兼容补丁 `IsCritical = false`、重载填 `parameterTypes`、优先用生命周期事件与注册器而不是 patch。

---

## 8. 美术 / 动画

### 8.1 先选最小 hook

`creature-visuals-and-animation.md:33-37` 原文：

| 需求 | 做法（原文） |
| --- | --- |
| 替换打包视觉场景 | `CharacterAssetProfile.Scenes.VisualsPath` / `MonsterAssetProfile.VisualsScenePath` |
| 使用静态帧 cue | `CharacterAssetProfile` 上的 `VisualCueSet` |
| 代码建节点树 | 覆写 `TryCreateCreatureVisuals()` |
| 自己驱动战斗动画 | 覆写 `SetupCustomCombatAnimationStateMachine(...)` |
| 商店 / 篝火动画 | `SetupCustomMerchantAnimationStateMachine(...)` / `SetupCustomRestSiteAnimationStateMachine(...)` 或 `WorldProceduralVisuals` |

> 先路径与 profile，静态资源表达不了才用 factory。

### 8.2 素材路径：`AssetProfile`（所有内容通用）

`asset-profiles-and-fallbacks.md:42-54` 原文：

> 模板暴露 `AssetProfile` 时，把路径写在 profile 里，不要直接 patch UI 节点。

```csharp
public sealed class MyCard : ModCardTemplate(1, CardType.Attack, CardRarity.Common, TargetType.SingleEnemy)
{
    public override CardAssetProfile AssetProfile => new()
    {
        PortraitPath = "res://MyMod/images/cards/my_card.png",
        EnergyIconPath = "res://MyMod/images/ui/energy_orange.png",
        FrameMaterialPath = "res://MyMod/materials/card_frame_orange.tres",
    };
}
```

> RitsuLib 只读取非空字段。没有填写的字段会保留游戏原值或模板回退值。

支持 Profile 的内容类型（`asset-profiles-and-fallbacks.md:97-113`）：`CardAssetProfile`、`RelicAssetProfile`、`PowerAssetProfile`、`OrbAssetProfile`、`PotionAssetProfile`、`AfflictionAssetProfile`、`EnchantmentAssetProfile`、`ActAssetProfile`、`MonsterAssetProfile`、`EncounterAssetProfile`、`EventAssetProfile`、`AncientEventPresentationAssetProfile`、`RestSiteOptionAssetProfile`、`EpochAssetProfile`、`CharacterAssetProfile`。

`CardVisualStyle.Ancient` / `.Standard` 可强制卡面布局而不改玩法稀有度；`ContentAssetProfiles.AncientCard(...)` 会自动设为 Ancient。

### 8.3 角色资源分组

`asset-profiles-and-fallbacks.md:153-173` 原文：

```csharp
public override CharacterAssetProfile AssetProfile => new()
{
    Scenes = new()
    {
        VisualsPath = "res://MyMod/scenes/characters/my_character_visuals.tscn",
        EnergyCounterPath = "res://MyMod/scenes/ui/my_energy_counter.tscn",
    },
    Ui = new()
    {
        CharacterSelectIconPath = "res://MyMod/images/character/select_icon.png",
        MapMarkerPath = "res://MyMod/images/character/map_marker.png",
    },
    Audio = new()
    {
        AttackSfx = "event:/MyMod/character_attack",
    },
};
```

> `PlaceholderCharacterId` 可让不完整 profile 从原版角色借缺失字段。它适合开发期搭建，发布前应替换重要可见资源。

### 8.4 静态帧 cue（非 Spine 角色）

`creature-visuals-and-animation.md:84-106` 原文：

```csharp
public override CharacterAssetProfile AssetProfile => new()
{
    VisualCues = new VisualCueSet(
        texturePathByCue: new Dictionary<string, string>
        {
            ["idle"] = "res://MyMod/images/character/idle.png",
            ["hit"] = "res://MyMod/images/character/hit.png",
        })
};
```

```csharp
public override CharacterAssetProfile AssetProfile => new()
{
    VisualCues = VisualCueSetBuilder.Create()
        .Single("idle", "res://MyMod/images/character/idle.png")
        .Single("attack", "res://MyMod/images/character/attack.png", 0.5f)
        .Build()
};
```

> cue 名称应与模型或状态机请求的动画状态一致。

### 8.5 Spine / 动画状态机

`creature-visuals-and-animation.md:143-151` 原文：

```csharp
protected override ModAnimStateMachine? SetupCustomCombatAnimationStateMachine(
    Node visualsRoot,
    CharacterModel character)
{
    return ModAnimStateMachines.Standard(
        CompositeBackendFactory.FromNode(visualsRoot));
}
```

> 返回 `null` 表示继续使用普通原版动画路径。

商店与篝火的 trigger 名与战斗相同：`Idle`、`Dead`、`Hit`、`Attack`、`Cast`、`Relaxed`、`Revive`；世界动画名 `relaxed_loop`、`die`、`overgrowth_loop`、`hive_loop`、`glory_loop` 会先被规范化；世界视觉由 `WorldProceduralVisuals` cue set 驱动时可用 `ModAnimStateMachines.StandardMerchantCue` / `StandardRestSiteCue`。

⚠️ 未确认：文档**没有**说明 Spine 动画文件（`.skel`/`.atlas`/`.json`）的具体导出参数、帧率、命名要求，也没有 Spine 专用示例；只说明可用 `SpineAnimationBackend`（对应源码 `src\Scaffolding\Visuals\StateMachine\Backends\SpineAnimationBackend.cs`，文档未展开）。

### 8.6 实用注意点（`creature-visuals-and-animation.md:178-182` 原文）

- 视觉资源放进 Mod PCK，并用 `res://` 引用。
- 任何场景实例化前先注册 Godot 脚本。
- 非 Spine 生物至少准备一个可见回退姿势。
- 发布前测试死亡、受击、攻击、施放、待机和 relaxed 状态。
- 商店与篝火视觉需要同时验证正常进入和读档恢复路径。

### 8.7 缺失路径的处理

`asset-profiles-and-fallbacks.md` 末节：

> RitsuLib 记警告并尽量用回退；角色视觉回退少，角色路径警告应视为发布阻断。

---

## 9. 安装方式（玩家侧）

### 9.1 RitsuLib 自身（框架）怎么装

`README.zh.md:78` 原文（**最关键的一段**）：

> 所有运行时包均安装为完整的 `mods/STS2-RitsuLib/` 文件夹。根目录的 `STS2-RitsuLib.dll` 是加载器；公共代码、通用 UI 和设置模块放在 `shared/`，兼容入口与游戏集成放在 `compat/<api-version>/`。变体包包含多个 API 版本，但公共模块只保留一份。安装时必须保留整个目录、两个子目录及模块清单，不能只复制根 DLL。

`README.zh.md:80`：

> 图像、多语言与内置主题统一放在安装目录的 `assets.zip` 中，供各游戏版本共用，包含开发用 Debug 构建，安装时需一并保留。

玩家安装后的目录形态：

```
<游戏目录>/mods/STS2-RitsuLib/
├── STS2-RitsuLib.dll              # loader，必须有
├── assets.zip                     # 图像/多语言/主题，必须有
├── mod_manifest.json              # 必须有
├── ritsulib-variants.manifest     # 模块清单，必须有
├── RitsuLib.References.props      # 供 Mod 作者目录引用（运行时不读）
├── shared/                        # Shared + Ui + Settings（含 pdb/xml）
├── compat/<api-version>/          # 兼容入口 + Runtime + compat-target.txt
└── viewer/                        # 日志查看器静态资源（Debug 构建包含）
```

- 分发形态有三种：GitHub Release 单目标包（`STS2-RitsuLib`）、`STS2-RitsuLib.<version>.variant-pack.zip`（多变体）、NuGet（开发者用）。
- **只有一个文件夹同时兼容多个 API**时才需要变体包；变体包内公共模块仍只一份。

### 9.2 普通 Mod 的安装形态

- Mod 本体：`mods/<ModId>/` 下放 `<Mod>.dll` + `mod_manifest.json`（+ 有场景/素材时 `<Mod>.pck`）。RitsuLib 文档未给出独立“玩家安装普通 Mod”章节（⚠️ 未确认 pck 与 dll 同名规则等细节是否由游戏原版决定）。
- 依赖声明在 Mod 自己的 `mod_manifest.json`：`"dependencies": [{ "id": "STS2-RitsuLib" }]`（API ≥ 0.105.x）——**这是玩家必须先装 RitsuLib 的唯一强制约束**。
- RitsuLib 自己是 **DLL-only Mod**：`has_pck: false`，`CONTRIBUTING.zh.md:40` 明确“RitsuLib 是 DLL-only Mod，无需导出 PCK”。
- 开发机上的部署路径：`<Sts2Dir>/mods/STS2-RitsuLib/`（`STS2-RitsuLib.csproj:214-215`，`RitsuLibGameModDir = $(Sts2Dir)\mods\$(MSBuildProjectName)\`）。

### 9.3 常见安装错误

| 症状 | 原因 |
| --- | --- |
| 只复制根 `STS2-RitsuLib.dll` | 缺 `shared/`、`compat/<api>/`、`ritsulib-variants.manifest`，loader 无法装配模块 |
| 缺 `assets.zip` | 图像/多语言/主题全丢，UI 与文本异常 |
| `The installed RitsuLib NuGet package is missing its runtime module manifest.` | NuGet 包缺 `ritsulib-variants.manifest` |
| `The installed RitsuLib NuGet package has an invalid compatibility target.` | `compat-target.txt` 不是 `0.x.y` |
| 旧版 manifest 解析器报错 | 用了对象写法 `{ "id": ... }`，应改字符串写法 |
| `Set RitsuLibReferenceTarget to a game API version when importing references from a multi-version RitsuLib bundle.` | 引 Bundle 未设 `RitsuLibReferenceTarget` |

---

## 10. 选型建议（基于文档事实）

| 你的情况 | 建议 |
| --- | --- |
| 游戏在 beta（最高 API），要最新能力 | 编译引 `STS2.RitsuLib`；玩家装 GitHub Release 单目标包 |
| 目标是稳定分支 / 旧 API | 编译引 `STS2.RitsuLib.Compat.<api-version>`；玩家装匹配 release 或变体包 |
| 玩家群体 API 版本分散 | 发布 `STS2-RitsuLib.<version>.variant-pack.zip`，README 强调“一个文件夹兼容多 API” |
| 已经用 BaseLib，不想迁移 | 两者可共存；**类型文本会用“先 BaseLib、后 RitsuLib”的顺序叠加**，`LocString` 只格式化一次 |
| 需要随从/召唤/守护机制 | 官方建议优先 MinionLib，RitsuLib 不覆盖该层 |
| 纯资源型小 Mod | 不需要 RitsuLib（它是 DLL-only 框架，不解决美术/打包） |

⚠️ 文档没有给出任何“性能开销 / 启动耗时”数据，也没有给出与 BaseLib 共存时的加载顺序要求（除类型文本组合顺序外）。这两点若要写进选型文档，需实测。

---

## 11. 未确认清单（写作时的空缺）

1. `min_game_version` 的语义与判定主体（游戏 vs loader）。
2. `characters.json` 的具体 key 名与代词键命名。
3. `ModPowerTemplate` / `ModPotionTemplate` 的可运行示例与构造签名。
4. Mod 内本地化 JSON 的完整 `res://` 路径约定（只知表名与语言码文件名）。
5. Spine 资源（`.skel`/`.atlas`）导出规范、帧率、动画命名要求。
6. RitsuLib 与 BaseLib 同时安装时的**加载顺序**（除类型文本组合外）。
7. `RitsuLibDeployDir` 在消费方项目中的默认值来源（`buildTransitive\STS2.RitsuLib.targets` 未定义）。
8. 各功能模块对启动耗时/内存的影响（无任何量化数据）。
9. `.pck` 打包流程（RitsuLib 自身不用 PCK，文档未教如何为子 Mod 导出 PCK）。

---

## 12. 附：关键文件索引

| 主题 | 文件 |
| --- | --- |
| 库定位 / 安装 / 包选择 | `README.zh.md`、`README.md`、`docs\pages\index.md` |
| 快速入门（含初始化模板） | `docs\pages\guide\getting-started.md` |
| 术语与命名归一化 | `docs\pages\guide\terminology.md` |
| 架构分层与 API 层级 | `docs\pages\guide\framework-design.md` |
| 注册（builder / 注解 / 注册器） | `docs\pages\guide\content-packs-and-registries.md`、`content-authoring-toolkit.md` |
| 角色 / 初始内容 / 解锁 | `docs\pages\guide\character-and-unlock-scaffolding.md` |
| 本地化 / 关键词 / I18N | `docs\pages\guide\localization-and-keywords.md` |
| 动态变量 | `docs\pages\guide\card-dynamic-var-toolkit.md` |
| 生命周期事件 | `docs\pages\guide\lifecycle-events.md` |
| 补丁系统 | `docs\pages\guide\patching-guide.md` |
| 资源配置与回退 | `docs\pages\guide\asset-profiles-and-fallbacks.md` |
| 生物视觉与动画 | `docs\pages\guide\creature-visuals-and-animation.md` |
| manifest 与包元数据 | `mod_manifest.json`、`STS2-RitsuLib.csproj`、`build\RitsuLib.ModManifest.targets` |
| 部署与模块清单 | `build\RitsuLib.Deployment.targets`、`buildTransitive\STS2.RitsuLib.targets` |
| 目录引用 | `buildTransitive\RitsuLib.References.props` |
| 兼容目标常量 | `build\RitsuLib.Compatibility.props` |
| 贡献 / 构建产物 | `CONTRIBUTING.zh.md` |
