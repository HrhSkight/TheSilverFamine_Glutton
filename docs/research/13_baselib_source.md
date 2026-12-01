# BaseLib 框架源码解剖

> 分析对象：`G:\DeepSeek Harness\STS2_ModMake\_reference\BaseLib-StS2-master\`
> 版本：v3.4.9（`BaseLib.csproj` 的 `<Version>3.4.9</Version>`，manifest 为 `"v3.4.9"`）
> 作者：Alchyr ｜ 许可：MIT ｜ 目标游戏：Slay the Spire 2（`min_game_version` = 0.107.1）
> 根命名空间：`BaseLib`
> 说明：本文只读代码，未修改任何 BaseLib 源文件。凡推断或无法在源码内证实的结论，标注 **⚠️ 未确认**。引用代码均为原文摘录（保留命名空间、类名、方法签名与路径字符串）。

---

## 目录

1. [工程与构建](#1-工程与构建)
2. [自动注册机制](#2-自动注册机制)
3. [CustomCardModel 解剖](#3-customcardmodel-解剖)
4. [CustomCharacterModel 解剖](#4-customcharactermodel-解剖)
5. [Hook / Patch 清单](#5-hook--patch-清单)
6. [文件清单（按功能分组）](#6-文件清单按功能分组)
7. [未确认项与踩坑提示](#7-未确认项与踩坑提示)

---

## 1. 工程与构建

### 1.1 BaseLib.csproj 头部：SDK、语言版本、props 导入

原文（`BaseLib.csproj:1-13`）：

```xml
<Project Sdk="Godot.NET.Sdk/4.5.1">
    <Import Project=".\local.props" Condition="Exists('.\local.props')"/>
    <Import Project=".\Sts2PathDiscovery.props"/>
    <PropertyGroup>
        <TargetFramework>net9.0</TargetFramework>
        <ImplicitUsings>true</ImplicitUsings>
        <Nullable>enable</Nullable>
        <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
        <AppOutputBase>$(MSBuildProjectDirectory)\</AppOutputBase>
        <PathMap>$(AppOutputBase)=.\</PathMap>
        <GodotDisabledSourceGenerators>GodotPluginsInitializer</GodotDisabledSourceGenerators>
        <LangVersion>14</LangVersion>
    </PropertyGroup>
```

要点：

| 项 | 值 | 含义 |
|---|---|---|
| SDK | `Godot.NET.Sdk/4.5.1` | 这是一个 **Godot C# 工程**，用 Godot 官方 .NET SDK 构建，而非普通 `Microsoft.NET.Sdk`。因此项目里有 `project.godot`、`.tscn`、`.tres` 等资源。 |
| 导入顺序 | `local.props`（可选）→ `Sts2PathDiscovery.props`（必须） | `local.props` 是本机私有配置（gitignore），可覆盖 `Sts2Path` / `Sts2DataDir` / `GodotPath` / `CompatHelperDll`；`Sts2PathDiscovery.props` 负责自动探测。 |
| `TargetFramework` | `net9.0` | 与游戏运行时一致（sts2 是 .NET 9 + Godot 4.5.1）。 |
| `LangVersion` | `14` | 用了 C# 14 的 `field` 关键字（见 `BaseLibMain.cs:29` `field ??= new Harmony(ModId);`）和 `extension(ModelDb)` 块（见 `Extensions\ModelDbExtensions.cs:9`）。**改这个工程时不要降语言版本。** |
| `AllowUnsafeBlocks` | `true` | 有 IL / 指针相关代码。 |
| `PathMap` | `$(AppOutputBase)=.\` | 让编译进 PDB/异常栈的路径是相对路径，避免泄露作者本机路径。 |
| `GodotDisabledSourceGenerators` | `GodotPluginsInitializer` | 关掉 Godot 的插件初始化生成器，因为本工程不是游戏本体、不能自己初始化 Godot 插件。 |

### 1.2 如何引用 sts2.dll 与 GodotSharp

**关键：`GodotSharp` 不是手动 `<Reference>`，而是由 `Godot.NET.Sdk` 自动带进来的。**

`Godot.NET.Sdk/4.5.1` 会在 NuGet 上解析 `GodotSharp`（含 `GodotSharp.dll` / `GodotSharpEditor.dll`）并自动加为引用 ——这就是为什么 csproj 里**看不到** GodotSharp 的 HintPath。同理 `Godot`、`Godot.Collections` 命名空间可直接用（`CustomCardModel.cs` 顶部 `using Godot;`）。

真正手动引用的是**游戏本体与第三方 DLL**，全部来自 `$(Sts2DataDir)`（原文 `BaseLib.csproj:49-67`）：

```xml
    <ItemGroup>
        <Reference Include="0Harmony">
            <HintPath>$(Sts2DataDir)/0Harmony.dll</HintPath>
            <Private>false</Private>
        </Reference>
        <Reference Include="sts2">
            <HintPath>$(Sts2DataDir)/sts2.dll</HintPath>
            <Private>false</Private>
        </Reference>
        <Reference Include="SmartFormat">
            <HintPath>$(Sts2DataDir)/SmartFormat.dll</HintPath>
            <Private>false</Private>
        </Reference>
        <Reference Include="Steamworks">
            <HintPath>$(Sts2DataDir)/Steamworks.NET.dll</HintPath>
            <Private>false</Private>
        </Reference>
        <PackageReference Include="Krafs.Publicizer" Version="2.3.0" PrivateAssets="All"/>
    </ItemGroup>
```

| 引用 | 作用 | 备注 |
|---|---|---|
| `0Harmony.dll` | Harmony 运行时（`HarmonyLib`） | 游戏自带一份，所以 `Private=false`（不复制到输出，避免与游戏加载的那份冲突/双份 Harmony 崩）。 |
| `sts2.dll` | 游戏主程序集（`MegaCrit.Sts2.Core.*`） | 同上 `Private=false`。 |
| `SmartFormat.dll` | 本地化文本格式化（`LocString` 用的 `{Var}` 模板） | BaseLib 的 `CustomLocTableManager` / `IAutoRegisterFormatSpecifier` 依赖它。 |
| `Steamworks.NET.dll` | Steam 接口 | 用于成就/工坊相关 ⚠️ 未确认具体用途点。 |
| `Krafs.Publicizer` | 编译期把 `sts2.dll` 的 **private/internal 成员公开化** | 见下。 |

Publicizer 的配置（原文 `BaseLib.csproj:80-82`）：

```xml
    <ItemGroup>
        <Publicize Include="sts2" IncludeVirtualMembers="false" IncludeCompilerGeneratedMembers="false" />
    </ItemGroup>
```

这意味着 BaseLib 代码可以**直接**访问游戏的私有字段/方法，源码里大量出现 `AccessTools.Field(...)`、`_player`、`__instance._sharedAncientSubset`、`ModelDb._acts`、`Screen._infoPanel` 这类写法，都依赖它。`IncludeVirtualMembers="false"` 保证虚成员不被改名/包装（否则 override 会错乱）。

`$(Sts2DataDir)` 的定义（`Sts2PathDiscovery.props:15-28`，Windows 分支原文）：

```xml
    <PropertyGroup Condition="'$(IsLinux)' != 'true' And '$(IsOSX)' != 'true'">
        <!-- Try getting uninstall location first -->
        <RegistrySts2Path>$([MSBuild]::GetRegistryValueFromView('HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Steam App 2868840', 'InstallLocation', '', RegistryView.Registry64, RegistryView.Registry32))</RegistrySts2Path>
        <AutoSteamPath>$(registry:HKEY_CURRENT_USER\Software\Valve\Steam@SteamPath)\steamapps</AutoSteamPath>
        <SteamLibraryPath Condition="'$(SteamLibraryPath)' == '' and Exists('$(AutoSteamPath)/common/Slay the Spire 2')">$(AutoSteamPath)</SteamLibraryPath>
        <SteamLibraryPath Condition="'$(SteamLibraryPath)' == ''">C:/Program Files (x86)/Steam/steamapps</SteamLibraryPath>

        <Sts2Path Condition="'$(Sts2Path)' == '' and Exists('$(SteamLibraryPath)/common/Slay the Spire 2')">$(SteamLibraryPath)/common/Slay the Spire 2</Sts2Path>
        <Sts2Path Condition="'$(Sts2Path)' == '' and Exists('$(RegistrySts2Path)/data_sts2_windows_x86_64')">$(RegistrySts2Path)</Sts2Path>
        <Sts2Path Condition="'$(Sts2Path)' == ''">$(SteamLibraryPath)/common/Slay the Spire 2</Sts2Path>

        <ModsPath>$(Sts2Path)/mods/</ModsPath>
        <Sts2DataDir>$(Sts2Path)/data_sts2_windows_x86_64</Sts2DataDir>
    </PropertyGroup>
```

三平台 `Sts2DataDir` / `ModsPath` 差异：

| 平台 | `Sts2DataDir` | `ModsPath` |
|---|---|---|
| Windows | `$(Sts2Path)/data_sts2_windows_x86_64` | `$(Sts2Path)/mods/` |
| Linux | `$(Sts2Path)/data_sts2_linuxbsd_x86_64` | `$(Sts2Path)/mods/` |
| macOS | `$(Sts2Path)/SlayTheSpire2.app/Contents/Resources/data_sts2_macos_x86_64` | `$(Sts2Path)/SlayTheSpire2.app/Contents/MacOS/mods/` |

蒸汽 AppId 硬编码在注册表路径里：`Steam App 2868840`。

`local.props.template` 全文（这是给你自己工程抄模板用的）：

```xml
<Project>
    <!--
      Copy this file to local.props (gitignored) and adjust paths for your machine.

      If you omit local.props entirely, Sts2PathDiscovery.props will try:
      - Windows: Steam uninstall registry (App 2868840), then %SteamPath%\steamapps, then Program Files (x86)\Steam\steamapps
      - Linux:  ~/.local/share/Steam/steamapps
      - macOS:  ~/Library/Application Support/Steam/steamapps

      Godot / MegaDot is not auto-detected; set GodotPath to export .pck on publish, or leave unset to skip export.
    -->
    <PropertyGroup>
        <Sts2Path>Path\To\SteamLibrary\steamapps\common\Slay the Spire 2</Sts2Path>
        <!-- Optional: override managed data folder (default is OS-specific under Sts2Path) -->
        <!-- <Sts2DataDir>$(Sts2Path)\data_sts2_windows_x86_64</Sts2DataDir> -->
        <!-- Optional: MegaDot / Godot 4.5.1 mono executable used for --export-pack -->
        <!-- <GodotPath>Z:\Projects\sts2\megadot\MegaDot_v4.5.1-stable_mono_win64.exe</GodotPath> -->

        <!-- Optional: only needed if BaseLibCompatibilityHelper source isn't checked out next to this repo
             and the DLL isn't at libs/BaseLibCompatibilityHelper.dll -->
        <!-- <CompatHelperDll>C:\path\to\BaseLibCompatibilityHelper.dll</CompatHelperDll> -->
    </PropertyGroup>
</Project>
```

> 注意：**Godot 可执行文件不会自动探测**（"Godot / MegaDot is not auto-detected"）。不设 `GodotPath` 就跳过 `.pck` 导出，只出 DLL。

### 1.3 构建产物输出到哪里

三条并行的输出路径：

| 路径 | 由谁产生 | 说明 |
|---|---|---|
| `publish/` | `<OutputPath>publish/</OutputPath>`（csproj:19） | 常规构建/打包输出目录（`Publish/**/*` 也被打进 nupkg）。 |
| `$(ModsPath)BaseLib/` | Target `CopyToModsFolderOnBuild`（AfterBuild） | **实际能被游戏加载的位置**，拷 `$(TargetPath)` 与 `BaseLib.json`。 |
| `build/BaseLib.pck` → 再拷到 `$(ModsPath)BaseLib/` | Target `GodotPublish`（AfterPublish） | 仅当设置了 `GodotPath` 且文件存在时执行 `--headless --export-pack "BasicExport" build/BaseLib.pck`。 |

原文（`BaseLib.csproj:133-137`）：

```xml
    <Target Name="CopyToModsFolderOnBuild" AfterTargets="AfterBuild">
        <Message Text="Copying .dll and manifest to mods folder ($(ModsPath))." Importance="high" />
        <Copy SourceFiles="$(TargetPath)" DestinationFolder="$(ModsPath)$(MSBuildProjectName)/" />
        <Copy SourceFiles="$(MSBuildProjectName).json" DestinationFolder="$(ModsPath)$(MSBuildProjectName)/" />
    </Target>
```

原文（`BaseLib.csproj:145-152`）：

```xml
    <Target Name="GodotPublish" AfterTargets="Publish" Condition="'$(GodotPath)' != '' and Exists('$(GodotPath)') and '$(IsInnerGodotExport)' != 'true'">
        <Message Text="Exporting Godot .pck to build folder" Importance="high"/>
        <Exec Command="&quot;$(GodotPath)&quot; --headless --export-pack &quot;BasicExport&quot; &quot;build/$(MSBuildProjectName).pck&quot;"
              EnvironmentVariables="IsInnerGodotExport=true;MSBUILDDISABLENODEREUSE=1"
              ContinueOnError="WarnAndContinue"/>
        <Message Text="Copying Godot .pck to mods folder" Importance="high"/>
        <Copy SourceFiles="build/$(MSBuildProjectName).pck" DestinationFolder="$(ModsPath)$(MSBuildProjectName)/" />
    </Target>
```

`IsInnerGodotExport=true` 是**重入保护**：`--export-pack` 会再触发一次 Publish，靠这个环境变量避免无限递归。

其它值得注意的 Target：

- `CheckCompatHelper`（BeforeBuild，csproj:107）：找不到 `BaseLibCompatibilityHelper` 工程或 DLL 时 **直接报错中止构建**，错误文本明确告诉你三条出路（放 `libs/`、改 `local.props` 的 `CompatHelperDll`、或 clone 那个仓库）。
- `UpdateManifestVersion`（BeforeBuild，csproj:111）：用正则把 `BaseLib.json` 里的 `"version": "..."` 改写成 `v$(Version)`，所以 **manifest 的版本号是自动同步的，手改会被覆盖**。
- `CopyToUploadFolderOnBuild` / `CopyGodotPackToUploadFolder`：`UploadBuild=true` 时额外拷到 `$(Sts2Path)/mod_upload/BaseLib/content/BaseLib/`（Steam 工坊上传目录结构）。
- `GodotPublishSkipped`：没设 `GodotPath` 时打印提示，不报错。

### 1.4 BaseLib.json（mod manifest）全文与逐字段解释

全文（`BaseLib.json`，共 14 行）：

```json
{
  "id": "BaseLib",
  "name": "BaseLib",
  "author": "Alchyr",
  "description": "Modding utility for Slay the Spire 2",
  "version": "v3.4.9",
  "has_pck": true,
  "has_dll": true,
  "min_game_version": "0.107.1",
  "dependencies": [
    {"id": "BaseLibCompatibilityHelper", "min_version": "0.0.0"}
  ],
  "affects_gameplay": false
}
```

| 字段 | 值 | 解释 |
|---|---|---|
| `id` | `"BaseLib"` | mod 唯一标识。**同时被用作**：`BaseLibMain.ModId` 常量、目录名（`mods/BaseLib/BaseLib.dll`）、`Harmony` 实例 id、`ModConfigRegistry.Register(ModId, ...)` 的键、`ModCredits.Register(ModId, ...)` 的键。改这个 id 会连带改一堆运行时行为。 |
| `name` | `"BaseLib"` | 显示名（mod 列表 UI）。 |
| `author` | `"Alchyr"` | 作者。 |
| `description` | `"Modding utility for Slay the Spire 2"` | 描述。注意它自称 utility 而非 content mod。 |
| `version` | `"v3.4.9"` | **带 `v` 前缀**。由 `UpdateManifestVersion` Target 在每次构建时按 `$1v$(Version)` 重写，因此源码里的 `v` 是模板产物，不要手动维护。 |
| `has_pck` | `true` | 声明本 mod 附带 Godot 资源包（`.pck`）。对应 `build/BaseLib.pck`（内含 `BaseLib/scenes/*.tscn`、`localization/`、`images/`）。**缺了它游戏不会挂载 pck，所有 `res://` 自定义资源都会加载失败。** |
| `has_dll` | `true` | 声明附带托管程序集，游戏会去 `mods/BaseLib/BaseLib.dll` 找入口。 |
| `min_game_version` | `"0.107.1"` | 最低游戏版本。低于此版本游戏应拒绝加载 / 警告。 |
| `dependencies` | `[{"id": "BaseLibCompatibilityHelper", "min_version": "0.0.0"}]` | 前置 mod 列表，**带最小版本**。`BaseLibCompatibilityHelper` 是独立的兼容层（csproj 里通过 `ProjectReference` 或 `libs/BaseLibCompatibilityHelper.dll` 引入），用来抹平正式版/beta 分支的 API 差异。`min_version: "0.0.0"` 等于不限制版本。 |
| `affects_gameplay` | `false` | **关键字段**。BaseLib 自称不影响玩法。它被 `Patches\PostModInitPatch.cs:49-50` 读取：只有当某个 `affectsGameplay == true` 且依赖 BaseLib 的 mod 存在时，才 `CanModifyGameplay = true`，进而注册自定义存档类型（`CardModifier.RegisterSave()`）。见 §2.4。 |

**这个 manifest 里没有“入口”字段** —— 入口是靠 DLL 里的特性（attribute）声明的，见下。⚠️ 未确认 manifest 是否还有 BaseLib 未使用的可选字段（如 `homepage`）。

### 1.5 BaseLibMain.cs 入口写法（原样抄录）

它用的是 **`[ModInitializer]` 特性**，**不是** 自己手写 `Harmony.PatchAll()`。

原文（`BaseLibMain.cs:14-32`）：

```csharp
namespace BaseLib;

[ModInitializer(nameof(Initialize))]
public static class BaseLibMain
{
    [ThreadStatic]
    public static bool IsMainThread;
    public const string ModId = "BaseLib";

    public static MegaCrit.Sts2.Core.Logging.Logger Logger { get; } = new(ModId, MegaCrit.Sts2.Core.Logging.LogType.Generic);

    internal static Harmony MainHarmony
    {
        get
        {
            field ??= new Harmony(ModId);
            return field;
        }
    }
```

`using MegaCrit.Sts2.Core.Modding;`（第 12 行）提供 `ModInitializer`。语义：游戏加载 mod 后，反射找到标了 `[ModInitializer(nameof(Initialize))]` 的类型，调用其 `static void Initialize()`。**方法名是字符串传入的**，所以 `Initialize` 改名必须同步改 `nameof`。

`Initialize()` 全文（`BaseLibMain.cs:34-74`）：

```csharp
    public static void Initialize()
    {
        Libgcc();

        IsMainThread = true;
        Godot.OS.AddLogger(new LogListener());
        
        try
        {
            NodeFactory.Init();
        }
        catch (Exception e)
        {
            Logger.Error(e.ToString());
        }
        
        var assembly = Assembly.GetExecutingAssembly();
        Godot.Bridge.ScriptManagerBridge.LookupScriptsInAssembly(assembly);
        
        ModConfigRegistry.Register(ModId, new BaseLibConfig());

        try
        {
            ExtendedSavePatches.Patch(MainHarmony);
            TheBigPatchToCardPileCmdAdd.Patch(MainHarmony);
            CustomBadgesPatch.Patch(MainHarmony);
        }
        catch (Exception e)
        {
            Logger.Error(e.ToString());
        }

        MainHarmony.TryPatchAll(assembly);
        
        CustomLocTableManager.Register("card_modifiers");
        
        
        ModCredits.Register(ModId, 
            new ModCredits.Section("TEAM"),
            new ModCredits.Section("CONTRIBUTORS"));
    }
```

逐步解释：

| 步骤 | 代码 | 目的 |
|---|---|---|
| 1 | `Libgcc();` | Linux 专用：`[DllImport("libdl.so.2")]` 手动 `dlopen("libgcc_s.so.1", 2 \| 256)`，否则 Harmony 在 Linux 上加载失败。原文注释 `//Hopefully temporary fix for linux`。 |
| 2 | `IsMainThread = true;` | `[ThreadStatic]` 标记，供需要判断主线程的代码使用。 |
| 3 | `Godot.OS.AddLogger(new LogListener())` | 把日志桥到 Godot 输出（`LogListener` 定义在 `Patches\Utils\LogPatch.cs`）。 |
| 4 | `NodeFactory.Init()` | 初始化节点工厂（把纯 Godot 场景转换成游戏 `N*` 节点）。**被 try/catch 包住**，失败不阻断启动。 |
| 5 | `ScriptManagerBridge.LookupScriptsInAssembly(assembly)` | 让 Godot 认识本程序集里的 C# 自定义 `Node` 子类（否则 `.tscn` 里的 C# 脚本挂不上）。 |
| 6 | `ModConfigRegistry.Register(ModId, new BaseLibConfig())` | 注册 mod 配置页。 |
| 7 | `ExtendedSavePatches.Patch` / `TheBigPatchToCardPileCmdAdd.Patch` / `CustomBadgesPatch.Patch` | 三个**手工构造**的动态 patch（目标方法需要运行时探测，无法用特性标注）。三者共用一个 try/catch。 |
| 8 | `MainHarmony.TryPatchAll(assembly)` | **真正的 PatchAll**，见下。 |
| 9 | `CustomLocTableManager.Register("card_modifiers")` | 注册自定义本地化表 `card_modifiers`（卡牌修饰器文案）。 |
| 10 | `ModCredits.Register(...)` | 注册制作人员名单分节（`TEAM` / `CONTRIBUTORS`）。 |

`TryPatchAll` 不是 Harmony 原生 API，是 BaseLib 自己的扩展（`Extensions\HarmonyExtensions.cs:14-51`）：

```csharp
    public static bool TryPatchAll(this Harmony harmony, Assembly assembly, string? category = null)
    {
        BaseLibMain.Logger.Info($"Starting PatchAll for assembly {assembly}");
        try
        {
            var patchProcessors = AccessTools.GetTypesFromAssembly(assembly)
                .Where(type => type.HasHarmonyAttribute())
                .Select<Type, (Type, PatchClassProcessor)>(type => new (type, harmony.CreateClassProcessor(type)));
            ...
                    catch (Exception e)
                    {
                        BaseLibMain.Logger.Error($"Patch {processor.Item1.FullName} failed;\n{e}");
                        ++failCount;
                    }
```

**与原生 `PatchAll` 的差别**：逐个 patch 类单独 try/catch —— **一个 patch 失败不会连累其它 patch**，最后打印 `Applied {successCount} patches successfully, {failCount} failed`。这是 BaseLib 能在多个游戏版本上“部分功能可用”的核心设计。

---

## 2. 自动注册机制

### 2.1 全局图景（三段式）

BaseLib 的“自动注册”**不是**扫程序集后自己 new 出模型塞进数据库，而是分三段、由不同触发点接力完成：

```
[阶段 A] 模型构造函数执行时        →  只登记 Type，做池子归属校验
        CustomContentDictionary.AddModel(GetType()) / AddCharacter(this)
                    ↓  ModHelper.AddModelToPool(poolType, modelType)   ← 只存 Type，不实例化
[阶段 B] 池子首次取内容时          →  由游戏侧把 Type 变成实例
        CardPoolModel._allCards = ModHelper.ConcatModelsFromMods(this, _allCards)
                    ↓  ModelDb.GetById<TModelType>(ModelDb.GetId(t))
[阶段 C] Id 生成时                 →  自动加 mod 前缀，避免撞名
        [HarmonyPatch(typeof(ModelDb), nameof(ModelDb.GetEntry))]  → PrefixIdPatch
```

> 谁 new 出模型原型？**是游戏自己**（`ModelDb` 反射扫描所有 mod 程序集里的 `AbstractModel` 子类并各实例化一份“原型”）。BaseLib 只插手“这个原型属于哪个池”和“它的 Id 叫什么”。⚠️ 未确认 ModelDb 扫描的精确实现细节（`sts2_decompiled` 中 `ModelDb.cs` 未逐行通读）。

### 2.2 相关文件与关键行

| 关注点 | 文件:行 | 说明 |
|---|---|---|
| 注册表本体 | `Patches\Content\ContentPatches.cs:21` | `public static class CustomContentDictionary`，同时被 `[HarmonyPatch(typeof(ModelDb), nameof(ModelDb.InitIds))]` 标注（即它的某个 postfix 在 `ModelDb.InitIds` 之后跑）。 |
| 去重 | `Patches\Content\ContentPatches.cs:47-50` | `RegisterType` 用 `HashSet<Type>` 保证同一 Type 只注册一次。 |
| 模型入池 | `Patches\Content\ContentPatches.cs:52-65` | `AddModel(Type)`：必须有 `PoolAttribute`，否则抛异常。 |
| 角色注册 | `Patches\Content\ContentPatches.cs:111-121` | `AddCharacter(CustomCharacterModel)`：存**实例**。 |
| 池类型白名单 | `Patches\Content\ContentPatches.cs:40-45`、`123-135` | `PoolTypes` 三对映射 + `IsValidPool` 逐层走 `BaseType` 校验。 |
| 卡牌触发点 | `Abstracts\CustomCardModel.cs:20-23` | 构造函数里 `CustomContentDictionary.AddModel(GetType())`。 |
| 遗物触发点 | `Abstracts\CustomRelicModel.cs:8-11` | 同上。 |
| 药水触发点 | `Abstracts\CustomPotionModel.cs:18-21` | 同上。 |
| 角色触发点 | `Abstracts\CustomCharacterModel.cs:25-28` | `CustomContentDictionary.AddCharacter(this)`。 |
| 选择项触发点 | `Abstracts\CustomCharacterSelectEntry.cs:20-23` | `CustomCharacterSelectEntryRegistry.Register(this)`。 |
| 共享池触发点 | `Abstracts\CustomCardPoolModel.cs:17-20` | `if (IsShared) ModelDbSharedCardPoolsPatch.Register(this);`（Relic/Potion 池同构）。 |
| Id 前缀 | `Patches\Content\PrefixIdPatch.cs:11-41` | `ModelDb.GetEntry` postfix。 |
| 前缀算法 | `Extensions\TypePrefix.cs:5-14` | 取命名空间第一段、转大写、拼 `-`。 |
| 游戏侧落库 | `sts2_decompiled\MegaCrit.Sts2.Core.Modding\ModHelper.cs:419-458` | `AddModelToPool` / `ConcatModelsFromMods`。 |

### 2.3 逐段代码

**阶段 A：`AddModel` 全文**（`Patches\Content\ContentPatches.cs:52-65`）

```csharp
    public static void AddModel(Type modelType)
    {
        if (!RegisterType(modelType)) return;
        
        var poolAttribute = modelType.GetCustomAttribute<PoolAttribute>()
            ?? throw new Exception($"Model {modelType.FullName} must be marked with a PoolAttribute to determine which pool to add it to.");

        if (!IsValidPool(modelType, poolAttribute.PoolType))
        {
            throw new Exception($"Model {modelType.FullName} is assigned to incorrect type of pool {poolAttribute.PoolType.FullName}.");
        }
        
        ModHelper.AddModelToPool(poolAttribute.PoolType, modelType);
    }
```

`PoolAttribute` 定义（`Utils\PoolAttribute.cs:5-9`）：

```csharp
[AttributeUsage(AttributeTargets.Class, Inherited = true, AllowMultiple = false)]
public sealed class PoolAttribute(Type poolType) : Attribute
{
    public Type PoolType { get; } = poolType;
}
```

**所以：任何 `CustomCardModel` 子类必须在类上标 `[Pool(typeof(MyCardPool))]`，否则一被实例化就抛异常。** `Inherited = true` 意味着抽象中间基类上的标注会被子类继承。

池类型合法性校验（`ContentPatches.cs:40-45` + `123-135`）：

```csharp
    static CustomContentDictionary()
    {
        PoolTypes.Add(typeof(CardPoolModel), typeof(CardModel));
        PoolTypes.Add(typeof(RelicPoolModel), typeof(RelicModel));
        PoolTypes.Add(typeof(PotionPoolModel), typeof(PotionModel));
    }
```

```csharp
    private static bool IsValidPool(Type modelType, Type poolType)
    {
        var basePoolType = poolType.BaseType;
        while (basePoolType != null)
        {
            if (PoolTypes.TryGetValue(basePoolType, out var poolValueType))
            {
                return modelType.IsAssignableTo(poolValueType);
            }
            basePoolType = basePoolType.BaseType;
        }
        throw new Exception($"Model {modelType.FullName} is assigned to {poolType.FullName} which is not a valid pool type.");
    }
```

从 `poolType.BaseType` 开始向上走，找到 `CardPoolModel`/`RelicPoolModel`/`PotionPoolModel` 任一祖先，就据此判定该模型必须能赋给 `CardModel`/`RelicModel`/`PotionModel`。**注意是从 `BaseType` 起走**，所以 `Pool` 指向 `CardPoolModel` 本身（而不是某个具体池子）时这段会跳过它、继续往上走到 `AbstractModel`，最终抛 "not a valid pool type"。⚠️ 未确认这是否是有意为之（实践上应指向具体池子类型）。

**阶段 B：游戏侧落库**（`ModHelper.cs:419-458`）

```csharp
	public static void AddModelToPool(Type poolType, Type modelType)
	{
		if (!_moddedContentForPools.TryGetValue(poolType, out ModPoolContent value))
		{
			value = new ModPoolContent
			{
				modelsToAdd = new List<Type>()
			};
			_moddedContentForPools.Add(poolType, value);
		}
		if (value.isFrozen)
		{
			throw new InvalidOperationException($"Tried to add model {modelType} to pool {poolType}, but it's too late! You must add content before the game is initialized.");
		}
		value.modelsToAdd.Add(modelType);
	}
```

```csharp
	public static IEnumerable<TModelType> ConcatModelsFromMods<TModelType>(IPoolModel poolModel, IEnumerable<TModelType> pool) where TModelType : AbstractModel
	{
		Type type = poolModel.GetType();
		if (!_moddedContentForPools.TryGetValue(type, out ModPoolContent value))
		{
			value = new ModPoolContent();
			_moddedContentForPools.Add(type, value);
		}
		value.isFrozen = true;
		if (value.modelsToAdd == null)
		{
			return pool;
		}
		IEnumerable<TModelType> second = value.modelsToAdd.Select((Type t) => ModelDb.GetById<TModelType>(ModelDb.GetId(t)));
		return pool.Concat(second);
	}
```

两个**硬约束**（很容易踩）：

1. `isFrozen` 一旦置位（该池子被第一次取内容），再 `AddModelToPool` 会抛 `"...it's too late! You must add content before the game is initialized."` —— 这解释了 BaseLib 为什么把注册塞在**构造函数**里：构造函数一定早于池子冻结。
2. 池子侧调用点（`sts2_decompiled`）：
   - `MegaCrit.Sts2.Core.Models\CardPoolModel.cs`：`_allCards = ModHelper.ConcatModelsFromMods(this, _allCards).ToArray();`
   - `MegaCrit.Sts2.Core.Models\RelicPoolModel.cs`：`_relics = ModHelper.ConcatModelsFromMods(this, _relics);`
   - `MegaCrit.Sts2.Core.Models\PotionPoolModel.cs`：`_allPotions = ModHelper.ConcatModelsFromMods(this, _allPotions);`
   也就是说 **只要继承 `CustomCardPoolModel` 且不 override `GenerateAllCards`，内容物会自动来自所有标了 `[Pool(typeof(该池))]` 的卡**——这正是 `CustomCardPoolModel.cs:48-53` 注释所说的：

```csharp
    /// <summary>
    /// Returns all cards contained in the pool. This method does not need to be overriden if you are using
    /// CustomCardModel; content will be added through ModHelper.ConcatModelsFromMods
    /// </summary>
    /// <returns></returns>
    protected override CardModel[] GenerateAllCards() => [];
```

**阶段 C：Id 前缀**（`Patches\Content\PrefixIdPatch.cs:11-41` 全文）

```csharp
[HarmonyPatch(typeof(ModelDb), nameof(ModelDb.GetEntry))]
public class PrefixIdPatch
{
    private static readonly ConcurrentDictionary<Type, string> IdCache = new();

    [HarmonyPostfix]
    static void AdjustID(ref string __result, Type type)
    {
        if (IdCache.TryGetValue(type, out var cachedId))
        {
            __result = cachedId;
            return;
        }
        
        var attr = type.GetCustomAttribute<CustomIDAttribute>();
        if (attr != null)
        {
            IdCache[type] = attr.ID;
            __result = attr.ID;
            return;
        }
        
        if (type.IsAssignableTo(typeof(ICustomModel)))
        {
            IdCache[type] = type.GetPrefix() + __result;
            __result = IdCache[type];
            return;
        }

        IdCache[type] = __result; //No modification
    }
}
```

`GetPrefix`（`Extensions\TypePrefix.cs:5-14`）：

```csharp
public static class TypePrefix
{
    public const char PrefixSplitChar = '-';
    public static string GetPrefix(this Type t)
    {
        if (t.Namespace == null)
            return "";
        var dotIndex = t.Namespace.IndexOf('.');
        if (dotIndex == -1)
            dotIndex = t.Namespace.Length;
        return $"{t.Namespace[..dotIndex].ToUpperInvariant()}{PrefixSplitChar}";
    }
```

结论：**Id = 根命名空间大写 + `-` + 原始 Id**。例：命名空间 `LittleWizard.Cards` 的类，Id 变成 `LITTLEWIZARD-<原名>`。若显式标 `[CustomID("...")]`（`Utils\Attributes\CustomIDAttribute.cs`）则以前者为准。`ICustomModel` 是**空接口**，唯一作用就是被这里（以及 `Patches\UI\ModSourceTooltip.cs` 的“来自哪个 mod”提示）当成标记：

```csharp
namespace BaseLib.Abstracts;

/// <summary>
/// Checked in PrefixIdPatch to determine if a prefix should be added and occasionally to check if a model is
/// using BaseLib.
/// </summary>
public interface ICustomModel;
```

### 2.4 各类内容的注册入口总表

| 内容类型 | 你继承什么 | 自动注册在哪 | 落进哪个集合/池 |
|---|---|---|---|
| 卡牌 | `CustomCardModel` / `ConstructedCardModel` | `CustomCardModel..ctor` → `AddModel(GetType())` | `ModHelper` 的 `poolType` → 由 `PoolAttribute` 决定 |
| 遗物 | `CustomRelicModel` | ctor → `AddModel(GetType())` | 同上 |
| 药水 | `CustomPotionModel` | ctor → `AddModel(GetType())` | 同上 |
| 角色 | `CustomCharacterModel` | ctor → `AddCharacter(this)` | `CustomContentDictionary.CustomCharacters`（`InsertSorted`） |
| 卡池/遗物池/药水池（共享） | `CustomCardPoolModel` 等 | ctor 里 `if (IsShared) ...Register(this)` | `ModelDbSharedCardPoolsPatch.CustomSharedPools` 等 |
| 遭遇战 | `CustomEncounterModel` | `AddEncounter`（ctor 调用 ⚠️ 未逐行确认） | `CustomEncounters` |
| 远古事件 | `CustomAncientModel` | `AddAncient` | `CustomAncients` |
| 事件 | `CustomEventModel` | `AddEvent`，按 `Acts.Length` 分流入两个列表 | `SharedCustomEvents` / `ActCustomEvents` |
| 幕（Act） | `CustomActModel` | `AddAct` | `CustomActs` |
| 徽章 | `CustomBadge` | **不是构造函数**，而是 `ModelDb.InitIds` postfix 里 `ReflectionHelper.GetSubtypesInMods<CustomBadge>()` 扫描 | `CustomBadgeTypes` |
| 角色选择项 | `CustomCharacterSelectEntry` | ctor → `CustomCharacterSelectEntryRegistry.Register(this)` | `Entries`（按 `SortOrder` 再按 `EntryId` 排序） |
| 自定义资源 | `CustomResource` | `PostModInitPatch.EarlyPostInit` 反射调 `CustomResources<T>.Register` | — |
| 格式说明符 | `IAutoRegisterFormatSpecifier` | 同上，`Activator.CreateInstance` 后延迟加到 `LocManager._smartFormatter` | `AddLaterFormatters` |
| 卡牌修饰器 | `CardModifier` | ⚠️ 未确认是否有自动注册；其存档注册在 `PostModInitPatch` 的 `CanModifyGameplay` 分支里 | — |

徽章扫描原文（`ContentPatches.cs:137-145`）：

```csharp
    [HarmonyPostfix]
    static void ScanCustomBadges()
    {
        foreach (var type in ReflectionHelper.GetSubtypesInMods<CustomBadge>()
                     .Where(t => !t.IsAbstract))
        {
            var added = AddBadge(type);
        }
    }
```

角色追加进数据库（`ContentPatches.cs:148-156`）：

```csharp
[HarmonyPatch(typeof(ModelDb), nameof(ModelDb.AllCharacters), MethodType.Getter)]
class AddCustomCharacters
{
    [HarmonyPostfix]
    static IEnumerable<CharacterModel> Patch(IEnumerable<CharacterModel> __result)
    {
        return [.. __result, ..CustomContentDictionary.CustomCharacters];
    }
}
```

### 2.5 `PostModInitPatch`：两个“晚到”的初始化窗口

`Patches\PostModInitPatch.cs` 的注释说明了它为什么存在：

```csharp
//Patch that occurs after mod initialization, before anything else is done.
//See OneTimeInitialization.ExecuteEssential for ordering
```

两个入口：

| 阶段 | patch 目标 | 做什么 |
|---|---|---|
| **early** `EarlyPostInit()` | `LocManager.Initialize` **Prefix**（`PostModInitPatch.cs:32-34`） | `WhatMod.BuildAfterInit()`；判定 `CanModifyGameplay`；若是则 `CardModifier.RegisterSave()`；`CustomMessageWrapper.Initialize()` / `CustomTargetedMessageWrapper.Initialize()`；`AddActContent.Patch(harmony)`；遍历 `ReflectionHelper.ModTypes` 做 `ModInterop.ProcessType`、`CustomResource` 注册、`IAutoRegisterFormatSpecifier` 实例化。 |
| **late** `LatePostInit()` | `ModelDb.InitIds` **Prefix**（`PostModInitPatch.cs:142-144`） | 校验 `[SavedProperty]` 的类型是否可存档（不可则 warn）；触发 `SavedSpireField` / `AddedNode` 静态字段初始化；`BetaMainCompatibility.CacheSavedProperties(type)`；`SavedSpireFieldPatch.AddFieldsSorted()`。 |
| 场景注册 | `ModelDb.Preload` **Postfix**（`PostModInitPatch.cs:219-235`） | 遍历所有实现 `ISceneConversions` 的模型，调 `RegisterSceneConversions()`。注释解释了**为什么必须用 patch 而不能在构造函数里做**： |

```csharp
    /// <summary>
    /// Registers custom scene paths.
    /// Called through a patch because virtual properties like CustomVisualPath
    /// may depend on fields set in derived constructors that haven't run yet when
    /// the base constructor occurs.
    /// </summary>
```

`CanModifyGameplay` 判定原文（`PostModInitPatch.cs:43-56`）：只有当**同时**满足 `manifest.affectsGameplay == true` 与 `_ModManifest.HasDependency(mod.manifest, "BaseLib")` 才开启，注释特别说明这两个条件必须写在一起：

```csharp
            // Enable gameplay modification if ANY loaded gameplay-affecting mod depends on
            // BaseLib. Both conditions must be checked together: breaking on the first
            // gameplay-affecting mod regardless of its dependency would leave this false
            // whenever a non-BaseLib gameplay mod happens to load first.
            if (mod.manifest?.affectsGameplay == true &&
                BetaMainCompatibility._ModManifest.HasDependency(mod.manifest, "BaseLib"))
```

> 对你的 mod 的含义：**如果你的 mod 依赖 BaseLib 且 `affects_gameplay: true`，BaseLib 才会启用自定义存档能力。** 只写 `"affects_gameplay": false` 会导致 `CardModifier` 之类的东西不存档。

---

## 3. CustomCardModel 解剖

### 3.1 继承关系与接口

```csharp
public abstract class CustomCardModel : CardModel, ICustomModel, ILocalizationProvider
```

（`Abstracts\CustomCardModel.cs:13`）

```
CardModel (游戏)
  └─ CustomCardModel (BaseLib)  + ICustomModel + ILocalizationProvider
       └─ ConstructedCardModel (BaseLib，构造式流畅 API)
            └─ 你的卡
```

- `ICustomModel`：空标记接口 → 触发 Id 前缀（§2.3 阶段 C）与 UI 的“来源 mod”提示。
- `ILocalizationProvider`：允许在类里直接返回本地化键值对（`List<(string, string)>? Localization`），免写 json。

### 3.2 构造函数与参数

原文（`CustomCardModel.cs:20-23`）：

```csharp
    public CustomCardModel(int baseCost, CardType type, CardRarity rarity, TargetType target, bool showInCardLibrary = true, bool autoAdd = true) : base(baseCost, type, rarity, target, showInCardLibrary)
    {
        if (autoAdd) CustomContentDictionary.AddModel(GetType());
    }
```

| 参数 | 类型 | 含义 |
|---|---|---|
| `baseCost` | `int` | 基础能量费用。`-1` 通常表示 X 费 ⚠️ 未确认具体约定。 |
| `type` | `CardType` | 卡牌类型（Attack / Skill / Power / Status / Curse …）。决定图标、牌框配色与默认行为。 |
| `rarity` | `CardRarity` | 稀有度（Basic / Common / Uncommon / Rare / Ancient …）。决定掉落权重。 |
| `target` | `TargetType` | 目标选择类型（`Self` / `SingleEnemy` / `AllEnemies` / `RandomEnemy` …）。BaseLib 还支持**自定义** `TargetType`（见 `Patches\Features\CustomTargetType.cs`）。 |
| `showInCardLibrary` | `bool` = `true` | 是否出现在卡牌图鉴（Card Library / 图鉴列表）。设为 `false` 可做隐藏卡。 |
| `autoAdd` | `bool` = `true` | **是否自动注册到池子**。设 `false` 时**不**调用 `AddModel` —— 用于抽象基类、或你想手工控制池归属的场景。注意：即使 `autoAdd=false`，Id 前缀仍然生效（因为那是看 `ICustomModel` 接口，不是看是否注册）。 |

> 重要：`autoAdd=false` 时**没有** `PoolAttribute` 也不会抛异常，因为根本没走 `AddModel`。

### 3.3 可直接 override 的成员（带签名，全部来自 `Abstracts\CustomCardModel.cs`）

| 成员 | 签名 | 行 | 作用 |
|---|---|---|---|
| 是否获得格挡 | `public override bool GainsBlock` | 18 | **已给默认实现**：只要 `DynamicVars` 里存在 `BlockVar` 或 `CalculatedBlockVar` 就返回 true。原文：`public override bool GainsBlock => DynamicVars.Any((dynVar)=>dynVar.Value is BlockVar or CalculatedBlockVar);` 注释说 "For convenience; can be manually overridden if necessary." |
| 自定义牌背贴图 | `public virtual Texture2D? CustomFrame => null;` | 29 | 返回 `ResourceLoader.Load<Texture2D>(...)`。 |
| 自定义牌框材质 | `public virtual Material? CreateCustomFrameMaterial => null;` | 71 | 配合 `ShaderUtils.GenerateHsv`。注意它是**属性**（工厂），被 `CustomFrameMaterial` 惰性缓存。 |
| 自定义横幅材质 | `public virtual Material? CreateCustomBannerMaterial => null;` | 77 | 同上，作用在 banner 上。 |
| 自定义横幅材质路径 | `public virtual string? CustomBannerMaterialPath => null;` | 81 | 想复用本体材质时改这个而不是上一条。 |
| 自定义立绘路径 | `public virtual string? CustomPortraitPath => null;` | 83 | png/tres 路径。 |
| 自定义立绘对象 | `public virtual Texture2D? CustomPortrait => null;` | 84 | 直接给 Texture2D，**优先级高于**路径。 |
| 内嵌本地化 | `public virtual List<(string, string)>? Localization => null;` | 85 | 建议返回 `CardLoc` 记录（见 `ILocalizationProvider.cs`）。 |

只读（非 virtual，BaseLib 内部状态）：`CustomFrameMaterial` / `CustomBannerMaterial` 两个 **public 非虚属性**，惰性调用 `CreateCustom*Material` 并缓存（`_initializedFrameMaterial` 标志位）。

### 3.4 静态工具方法：计算型变量工厂

这四个方法解决“变量值 = 基础值 + 动态加成”这类卡（如“造成 5 点伤害，每有一张手牌则 +2”）。

```csharp
    public static IEnumerable<DynamicVar> FinishMakeCalculatedVar(CalculatedVar var, int baseVal, int bonusVal)
    public static IEnumerable<DynamicVar> MakeCalculatedVar(string name, int baseVal, Func<CardModel, Creature?, decimal> bonus, int mult = 1)
    public static IEnumerable<DynamicVar> MakeCalculatedDamage(int baseVal, Func<CardModel, Creature?, decimal> bonus, int mult = 1, ValueProp props = ValueProp.Move)
    public static IEnumerable<DynamicVar> MakeCalculatedDamage(string name, int baseVal, Func<CardModel, Creature?, decimal> bonus, int mult = 1, ValueProp props = ValueProp.Move)
    public static IEnumerable<DynamicVar> MakeCalculatedBlock(int baseVal, Func<CardModel, Creature?, decimal> bonus, int mult = 1, ValueProp props = ValueProp.Move)
    public static IEnumerable<DynamicVar> MakeCalculatedBlock(string name, int baseVal, Func<CardModel, Creature?, decimal> bonus, int mult = 1, ValueProp props = ValueProp.Move)
```

用法（源码注释示例）：

```csharp
    /// CanonicalVars => [
    ///     ..MakeCalculatedVar(5, (card, target) => bonus calc)
    /// ]
```

`FinishMakeCalculatedVar` 的 switch 决定要额外生成哪些“伴随变量”：

| var 类型 | 生成的伴随变量 |
|---|---|
| `CustomCalculatedVar` / `CustomCalculatedBlockVar` | `{Name}Base`、`{Name}Extra`（都是普通 `DynamicVar`） |
| `CustomCalculatedDamageVar` | `{Name}Base`、`CustomExtraDamageVar(Name, bonusVal)` |
| 本体 `CalculatedDamageVar` | `CalculationBaseVar`、`ExtraDamageVar` |
| 其它（如 `CalculatedBlockVar`） | `CalculationBaseVar`、`CalculationExtraVar` |

### 3.5 与卡牌相关的 Patch（类内末尾，同文件）

| patch 类 | 目标 | 行为 |
|---|---|---|
| `CustomCardFrame` | `CardModel.Frame` getter | 优先 `customCard.CustomFrame`；为空再试 `Pool.CustomFrame(customCard)`。 |
| `CustomCardFrameMaterial` | `CardModel.FrameMaterial` getter | 用 `CreateCustomFrameMaterial`。 |
| `CustomCardBannerMaterial` | `CardModel.BannerMaterial` getter | 用 `CreateCustomBannerMaterial`。 |
| `CustomCardBannerMaterialPath` | `CardModel.BannerMaterialPath` getter | 用 `CustomBannerMaterialPath`。 |
| `CustomCardPortraitPngPath` | `CardModel."PortraitPngPath"` getter | 用 `CustomPortraitPath`。 |
| `CustomCardPortrait` | `CardModel.Portrait` getter | 优先 `CustomPortrait`，否则 `ResourceLoader.Load<Texture2D>(CustomPortraitPath)`。 |
| `CustomCardPortraitPath` | `CardModel.PortraitPath` getter | 返回上面两者的 `ResourcePath`。 |

所有这些的惯例一致：`if (__instance is not CustomCardModel ...) return true;`（不接管），否则填 `__result`，**`return __result == null`**（为空则落回原逻辑）。

### 3.6 ConstructedCardModel：构造式卡牌

`Abstracts\ConstructedCardModel.cs:13-20`：

```csharp
public abstract class ConstructedCardModel(
    int baseCost,
    CardType type,
    CardRarity rarity,
    TargetType target,
    bool showInCardLibrary = true,
    bool autoAdd = true)
    : CustomCardModel(baseCost, type, rarity, target, showInCardLibrary, autoAdd)
```

它把“声明式”变量/关键词/提示改成**流畅 API**，并把四个 `Canonical*` 全部 `sealed`（因此不能用 override 再改，只能用 `With*`）：

```csharp
    protected sealed override IEnumerable<DynamicVar> CanonicalVars => _constructedDynamicVars;
    public sealed override IEnumerable<CardKeyword> CanonicalKeywords => _cardKeywords;
    protected sealed override IEnumerable<IHoverTip> ExtraHoverTips => _hoverTips.Select(t => t.Tip(this))
        .Concat(_multiHoverTips.SelectMany(mt => mt.Invoke(this)));
    
    protected sealed override HashSet<CardTag> CanonicalTags => _constructedTags;
```

可用 `With*` 方法一览（全部返回 `this`）：

| 方法 | 作用 |
|---|---|
| `WithVars(params DynamicVar[] vars)` | 批量加变量；若是泛型变量且泛型参数是 `PowerModel`，**自动加对应能力提示**。 |
| `WithVar(string name, int baseVal, int upgrade = 0)` / `WithVar(DynamicVar var)` | 单变量。 |
| `WithBlock(int baseVal, int upgrade = 0)` | 加 `BlockVar(baseVal, ValueProp.Move)`。 |
| `WithDamage(int baseVal, int upgrade = 0)` / `WithDamage(int baseVal, ValueProp props, int upgrade = 0)` | 加 `DamageVar`。 |
| `WithCards(int)` / `WithEnergy(int)` / `WithHeal(int)` | 加 `CardsVar` / `EnergyVar`（并自动加能量提示）/ `HealVar`。 |
| `WithPower<T>(int baseVal, int upgrade = 0)` / `WithPower<T>(string name, ...)` | 加 `PowerVar<T>` + 自动提示。 |
| `WithTags(params CardTag[] tags)` | 加标签。 |
| `WithKeywords(params CardKeyword[])` / `WithKeyword(CardKeyword, UpgradeType = None)` | 加关键词，可声明升级时增/删。 |
| `WithCostUpgradeBy(int amount)` | 升级时改费用（负=减费）。 |
| `WithTip(TooltipSource)` / `WithTips(Func<CardModel, IEnumerable<IHoverTip>>)` / `WithEnergyTip()` / `WithUpgradingCardTip<T>(...)` | 静态/动态提示。 |
| `WithCalculatedVar(...)`、`WithCalculatedBlock(...)`、`WithCalculatedDamage(...)` | 计算型变量（各有“具名”和“默认名”两套重载、各有 `base+bonus` 与 `base+multVal*mult` 两种语义）。 |

`UpgradeType` 枚举：`None / Add / Remove`（`ConstructedCardModel.cs:22-27`）。升级效果由 `public void ConstructedUpgrade()` 统一执行（改关键词 + `EnergyCost.UpgradeBy`）。

**一个硬限制**（源码里显式抛异常）：本体 `CalculatedBlockVar` / `CalculatedDamageVar` 只能各存在**一个**，代码用 `_hasBasegameCalculatedVar` 兜：

```csharp
        if (_hasBasegameCalculatedVar)
            throw new Exception("CardModel only supports a single normal calculated var; " +
                                "use WithCalculatedBlock while providing a custom name to use" +
                                "CustomCalculatedBlockVar instead");
```

### 3.7 相对原版 CardModel 多做了什么（小结）

1. **自动入池**：构造函数即注册，无需在一个大列表里手工 `ModelDb` 添加。
2. **Id 自动加前缀**（通过 `ICustomModel`），根治 mod 之间 Id 撞车。
3. **7 个贴图/材质/立绘钩子**（`Frame`/`FrameMaterial`/`BannerMaterial`/`BannerMaterialPath`/`Portrait`/`PortraitPath`/`PortraitPngPath`）。
4. **内嵌本地化**（`Localization`），不必外挂 json。
5. **`GainsBlock` 自动推断**，少写一个 override。
6. **计算型变量工厂**（`MakeCalculated*`）与**构造式 API**（`ConstructedCardModel`），把“变量+基础值+额外值”这一坨模板代码压成一行。
7. 配合 `CardModifier`（`Abstracts\CardModifier.cs`）支持“贴在卡上的修饰器”，含存档、描述改写、伤害/格挡基数修正。

---

## 4. CustomCharacterModel 解剖

### 4.1 继承关系

```csharp
public abstract class CustomCharacterModel : CharacterModel, ICustomModel, ILocalizationProvider, ISceneConversions
```

（`Abstracts\CustomCharacterModel.cs:23`）

构造函数（`CustomCharacterModel.cs:25-28`）——**唯一必须做的事**：

```csharp
    public CustomCharacterModel()
    {
        CustomContentDictionary.AddCharacter(this);
    }
```

注意这里传的是 `this`（**实例**，不是 Type），因为角色注册要读取实例属性（如 `CustomYummyCookie`），且 `CustomCharacters` 存实例。`AddCharacter` 内部还会按 `Id` 排序、并处理 `YummyCookie` 遗物图标覆盖：

```csharp
    public static void AddCharacter(CustomCharacterModel character)
    {
        if (!RegisterType(character.GetType())) return;
        
        CustomCharacters.InsertSorted(character);
        var cookie = character.CustomYummyCookie;
        if (cookie != null)
        {
            RelicImageOverridePatch.AddOverride<YummyCookie>(cookie, (relic) => relic.IsMutable && character.Id.Equals(relic.Owner?.Character.Id));
        }
    }
```

### 4.2 必做：从 `CharacterModel` 继承下来的 **abstract** 成员

`sts2_decompiled\MegaCrit.Sts2.Core.Models\CharacterModel.cs` 里 `public abstract class CharacterModel : AbstractModel`（第 20 行）声明的抽象成员，**CustomCharacterModel 没有替你实现其中大部分**，所以你的角色类必须全部给出：

| 成员 | 签名 | 行 | 说明 |
|---|---|---|---|
| 名字颜色 | `public abstract Color NameColor { get; }` | 59 | 角色名与相关 UI 的主色。 |
| 性别 | `public abstract CharacterGender Gender { get; }` | 64 | 影响代词/文案。 |
| 起始生命 | `public abstract int StartingHp { get; }` | 92 | 起始最大生命。 |
| **卡池** | `public abstract CardPoolModel CardPool { get; }` | 106 | 必须返回一个 `CardPoolModel`（通常你的 `CustomCardPoolModel` 单例）。**BaseLib 不会替你造池子。** |
| **遗物池** | `public abstract RelicPoolModel RelicPool { get; }` | 108 | 同上。 |
| **药水池** | `public abstract PotionPoolModel PotionPool { get; }` | 110 | 同上。 |
| 起始牌组 | `public abstract IEnumerable<CardModel> StartingDeck { get; }` | 112 | 通常 `ModelDb.Card<StrikeXxx>()` 之类取原型。 |
| 起始遗物 | `public abstract IReadOnlyList<RelicModel> StartingRelics { get; }` | 114 | 列表。 |
| 攻击动画延迟 | `public abstract float AttackAnimDelay { get; }` | 214 | **BaseLib 已给默认** `0.15f`。 |
| 施法动画延迟 | `public abstract float CastAnimDelay { get; }` | 216 | **BaseLib 已给默认** `0.25f`。 |
| 建筑师攻击特效 | `public abstract List<string> GetArchitectAttackVfx();` | 277 | 必须给；`PlaceholderCharacterModel` 里有一份可抄的实现。 |
| 解锁前置角色 | `protected abstract CharacterModel? UnlocksAfterRunAs { get; }` | 70 | **BaseLib 已 override 为 `null`**（即默认无解锁链）。 |

BaseLib 已经“预填”的默认值（`CustomCharacterModel.cs:111-116`）：

```csharp
    //Defaults
    public override int StartingGold => 99;
    public override float AttackAnimDelay => 0.15f;
    public override float CastAnimDelay => 0.25f;

    protected override CharacterModel? UnlocksAfterRunAs => null;
```

> **所以最小可用角色类 = 实现 8 个抽象 + 复用 2 个默认**：`NameColor`、`Gender`、`StartingHp`、`CardPool`、`RelicPool`、`PotionPool`、`StartingDeck`、`StartingRelics`、`GetArchitectAttackVfx`。

可以不管的（有默认值，按需 override）：`MaxEnergy => 3`、`BaseOrbSlotCount => 0`、`BaseArrowSlotCount => 0`、`StartingPotions => Array.Empty<PotionModel>()`、`IsPlayable => true`、`ShouldAlwaysShowStarCounter => false`、`EnergyLabelOutlineColor`、各种 `Dread*` 颜色、`DialogueColor`、`SpeechBubbleColor`、`MapDrawingColor`、`RemoteTargetingLineColor`、`RemoteTargetingLineOutline`。

### 4.3 资源类可选项（全部 `virtual`，返回路径 / 节点）

> 这些是 BaseLib 相对原版最省事的地方：**原版要求文件按 Id 命名放在固定 `res://` 路径**，BaseLib 允许你直接返回任意路径。

| 成员 | 行 | 作用 | 原版约定路径（`PlaceholderCharacterModel` 佐证） |
|---|---|---|---|
| `string? CustomVisualPath` | 64 | 战斗中的角色视觉场景（Spine 容器） | `res://scenes/creature_visuals/{id}.tscn` |
| `string? CustomTrailPath` | 65 | 卡牌飞行拖尾 VFX | `res://scenes/vfx/card_trail_{id}.tscn` |
| `string? CustomIconTexturePath` | 66 | 小图标（存档信息弹窗）。注释：`//smaller icon used in popup showing saved run info` | `res://images/ui/top_panel/character_icon_{id}.png` |
| `string? CustomIconOutlineTexturePath` | 67 | 图标描边（多人地图上）。注释：`// icon outline used on the map in multiplayer` | `res://images/ui/top_panel/character_icon_{id}_outline.png` |
| `string? CustomIconPath` | 71 | 左上角局内图标、统计页、每日挑战、历史记录图标用的**场景** | `res://scenes/ui/character_icons/{id}_icon.tscn` |
| `Control? CustomIcon` | 76 | 直接给 `Control`，**优先于** `CustomIconPath` | — |
| `CustomEnergyCounter? CustomEnergyCounter` | 80 | **旧版**简单能量计数器 API（已被注释标为 legacy） | — |
| `string? CustomEnergyCounterPath` | 85 | 纯 Godot 场景，BaseLib 运行时转换成 `NEnergyCounter` | `res://scenes/combat/energy_counters/{id}_energy_counter.tscn` |
| `string? CustomRestSiteAnimPath` | 91 | 营火动画场景 | `res://scenes/rest_site/characters/{id}_rest_site.tscn` |
| `string? CustomMerchantAnimPath` | 92 | 商人处动画场景 | `res://scenes/merchant/characters/{id}_merchant.tscn` |
| `string? CustomArmPointingTexturePath` | 93 | 多人“指方向”手臂贴图 | `res://images/ui/hands/multiplayer_hand_{id}_point.png` |
| `string? CustomArmRockTexturePath` | 94 | 石头剪刀布·石头 | `..._rock.png` |
| `string? CustomArmPaperTexturePath` | 95 | 布 | `..._paper.png` |
| `string? CustomArmScissorsTexturePath` | 96 | 剪刀 | `..._scissors.png` |
| `RelicIconData? CustomYummyCookie` | 97 | 该角色的“美味饼干”遗物图标 | 触发 `RelicImageOverridePatch` 覆盖 |
| **`string? CustomCharacterSelectBg`** | 102 | **角色选择界面背景场景** | `res://scenes/screens/char_select/char_select_bg_{id}.tscn` |
| `string? CustomCharacterSelectIconPath` | 103 | 角色选择界面头像 | `res://images/packed/character_select/char_select_{id}.png` |
| `string? CustomCharacterSelectLockedIconPath` | 104 | 未解锁头像 | `..._locked.png` |
| `string? CustomCharacterSelectTransitionPath` | 105 | 选择进入时的转场材质 | `res://materials/transitions/{id}_transition_mat.tres` |
| `string? CustomMapMarkerPath` | 106 | 地图上的棋子图标 | `res://images/packed/map/icons/map_marker_{id}.png` |
| `string? CustomAttackSfx` | 107 | 攻击音效 | `event:/sfx/characters/{id}/{id}_attack` |
| `string? CustomCastSfx` | 108 | 施法音效 | `event:/sfx/characters/{id}/{id}_cast` |
| `string? CustomDeathSfx` | 109 | 死亡音效 | `event:/sfx/characters/{id}/{id}_die` |
| `List<(string,string)>? Localization` | 34 | 内嵌本地化，建议 `CharacterLoc` | — |

非路径的开关类成员：

| 成员 | 行 | 默认 | 作用 |
|---|---|---|---|
| `HideFromVanillaCharacterSelect` | 40 | `false` | 从原版选择界面隐藏，但**仍注册进 ModelDb**（供自定义 UI 用）。 |
| `AllowInVanillaRandomCharacterSelect` | 46 | `!HideFromVanillaCharacterSelect` | 是否参与原版“随机角色”。 |
| `HideInCompendium` | 51 | `false` | 是否在百科（Compendium）里过滤掉该角色的分页。 |
| `DefaultCompendiumOpenModelId` | 58 | `Id` | 局内打开百科时默认跳到的卡/遗物 Id；找不到则回落 Ironclad。 |
| `DeathAnimTime` | 132 | `1.5f` | 死亡动画等待时长；**仅当**使用带 `"Dead"`/`"die"` 动画的 Godot 动画时调用。 |

### 4.4 Spine 动画 / 视觉

三个层次，从简到繁：

**(1) 只给场景路径**：`CustomVisualPath` → `CharacterModel."VisualsPath"` prefix 接管。

**(2) 自己造 `NCreatureVisuals` 节点**：

```csharp
    public virtual NCreatureVisuals? CreateCustomVisuals()
    {
        return null;
    }
```

被 `[HarmonyPatch(typeof(CharacterModel), nameof(CharacterModel.CreateVisuals))] class CustomCharacterVisuals` 调用；返回 `null` 表示交回原逻辑。

**(3) 自己配动画状态机**：

```csharp
    public virtual CreatureAnimator? SetupCustomAnimationStates(MegaSprite controller)
    {
        return null;
    }
```

配套的静态助手（`CustomCharacterModel.cs:149-195`），用来在“Spine 缺动画”时把任意动画名映射到标准状态：

```csharp
    public static CreatureAnimator SetupAnimationState(MegaSprite controller, string idleName, 
        string? deadName = null, bool deadLoop = false,
        string? hitName = null, bool hitLoop = false,
        string? attackName = null, bool attackLoop = false,
        string? castName = null, bool castLoop = false,
        string? relaxedName = null, bool relaxedLoop = true)
```

行为要点（读实现得出）：`idleAnim` 是基座；`dead/hit/attack/cast` 若给 `null` 就用 `idleAnim`；`hit/attack/cast` 会设 `NextState = idleAnim`（播完回 idle）；`relaxed` 若给了名字还会 `relaxed.AddBranch("Idle", idleAnim)`；最后统一 `animator.AddAnyState("Idle"/"Dead"/"Hit"/"Attack"/"Cast"/"Relaxed", ...)`。

**(4) 场景自动转换**（`ISceneConversions` 实现，`CustomCharacterModel.cs:197-204`）：

```csharp
    public void RegisterSceneConversions()
    {
        CustomVisualPath?.RegisterSceneForConversion<NCreatureVisuals>();
        CustomRestSiteAnimPath?.RegisterSceneForConversion<NRestSiteCharacter>();
        CustomMerchantAnimPath?.RegisterSceneForConversion<NMerchantCharacter>();
        
        CustomEnergyCounterPath?.RegisterSceneForConversion<NEnergyCounter>();
    }
```

含义：你给的可以是**纯 Godot 场景**（`Node2D`/`Sprite2D` 等），BaseLib 会在 `PackedScene.Instantiate` 时（`Patches\UI\SceneConversionPatch.cs`）把它“升级”成对应的游戏 `N*` 类。这大幅降低美术门槛。

### 4.5 能量图标（两套机制，别搞混）

| 层 | 接口 / 成员 | 用途 |
|---|---|---|
| **角色层** | `CustomEnergyCounter`（legacy） / `CustomEnergyCounterPath`（推荐） | 战斗界面左下角的**能量计数器整体**（球、数字、爆发特效）。 |
| **卡池层** | `ICustomEnergyIconPool`：`string? BigEnergyIconPath { get; }`、`string? TextEnergyIconPath { get; }` | 卡牌文本里 `[E]` 之类**能量符号**的图标，以及卡牌上的大能量图标。 |
| **颜色名** | 三个 PoolModel 都写 `public override string EnergyColorName => CustomEnergyIconPatches.GetEnergyColorName(Id);` | 由 Id 推导 atlas 内 sprite 名，落在 `images/atlases/ui_atlas.sprites/card/energy_{EnergyColorName}.tres`（`CustomCardPoolModel.cs:60-64` 注释）。 |

`CustomEnergyCounter` 结构体原文（`CustomCharacterModel.cs:207-212`）：

```csharp
public readonly struct CustomEnergyCounter(Func<int, string> pathFunc, Color outlineColor, Color burstColor) {
    public readonly Color OutlineColor = outlineColor;
    public readonly Color BurstColor = burstColor;

    public string LayerImagePath(int layer) => pathFunc(layer);
}
```

判定与创建由两个 patch 完成：

- `EnergyCounterOutlineColorPatch`：patch `NEnergyCounter."OutlineColor"` getter，读私有字段 `_player` 取 `Player.Character`。
- `EnergyCounterPatch`：patch `NEnergyCounter.Create`，用 `NodeFactory<NEnergyCounter>.CreateFromResource(counter)` 造节点，再反射写回 `PlayerField.SetValue(__result, player)`。
- `EnergyCounterStarAnchorPatch`：patch `NCombatUi.Activate`，把 `NStarCounter` 重挂到能量计数器里的 `%StarAnchor` 节点上（让自定义计数器能控制星星位置）。

### 4.6 卡池 / 遗物池 / 药水池

三个 `Custom*PoolModel` 结构完全同构（`CustomCardPoolModel.cs` / `CustomRelicPoolModel.cs` / `CustomPotionPoolModel.cs`）：

| 成员 | 卡池 | 遗物池 | 药水池 |
|---|---|---|---|
| 内容生成为空 | `protected override CardModel[] GenerateAllCards() => [];` | `protected override IEnumerable<RelicModel> GenerateAllRelics() => [];` | `protected override IEnumerable<PotionModel> GenerateAllPotions() => [];` |
| 是否共享池 | `public virtual bool IsShared => false;` | 同 | 同 |
| 能量色名 | `public override string EnergyColorName => ...` | 同 | 同 |
| 大图标 | `public virtual string? BigEnergyIconPath => null;` | 同 | 同 |
| 文本图标 | `public virtual string? TextEnergyIconPath => null;` | 同 | 同 |
| 默认已见 | `public virtual bool SeenByDefault => false;` | 同 | 同 |
| 构造即注册共享池 | `if (IsShared) ModelDbSharedCardPoolsPatch.Register(this);` | `ModelDbSharedRelicPoolsPatch` | `ModelDbSharedPotionPoolsPatch` |

`CustomCardPoolModel` 额外有（**卡池专有**）：

| 成员 | 行 | 作用 |
|---|---|---|
| `public virtual Texture2D? CustomFrame(CustomCardModel card)` | 28 | 该池所有卡的牌背贴图（按卡定制）。 |
| `public override string CardFrameMaterialPath => "card_frame_red";` | 37 | 默认值就是红色框；**只有保持这个值**才会走自动 HSV 着色分支（见下）。 |
| `public virtual Color ShaderColor => new("FFFFFF");` + `H`/`S`/`V` | 43-46 | 用 HSV 给牌框着色。 |
| `public virtual bool IsShared => false;` | 58 | `true` = 不绑定角色（如 Curse/Status 池）。 |

注释里的一句关键约束（`CustomCardPoolModel.cs:12-14`）：

```csharp
//All card pools must either be a character pool or a shared pool, otherwise they will not be found.
//Character pools are found from CharacterModel.CardPool
//Shared pools are defined in ModelDb.AllSharedCardPools
```

自动着色 patch（`CustomCardPoolMaterialPatch`，`CustomCardPoolModel.cs:90-111`）逻辑：若不是 `CustomCardPoolModel` → 不管；若 `CardFrameMaterialPath != "card_frame_red"`（你自己指定了材质）→ 不管；否则按 `H/S/V` 生成 `ShaderMaterial` 并按**类型**缓存进 `_poolMaterials`。

`SeenByDefault` 靠三个 UI patch 生效：`CustomCardPoolMarkAsSeenPatch`（`NCardLibraryGrid."RefreshVisibility"`）、`CustomRelicPoolMarkAsSeenPatch`（`NRelicCollection."LoadRelics"`）、`CustomPotionPoolMarkAsSeenPatch`（`NPotionLab."LoadPotions"`）。

### 4.7 `PlaceholderCharacterModel`：一分钟“能跑起来的角色”

`Abstracts\PlaceholderCharacterModel.cs` 继承 `CustomCharacterModel`，把所有资源路径都映射到**原版某个角色**（默认 `ironclad`）：

```csharp
public abstract class PlaceholderCharacterModel : CustomCharacterModel
{
    public virtual string PlaceholderID => "ironclad";

    public override string CustomVisualPath => SceneHelper.GetScenePath("creature_visuals/" + PlaceholderID);
```

映射表（原文全部）：

| 成员 | 取值模板 |
|---|---|
| `CustomVisualPath` | `SceneHelper.GetScenePath("creature_visuals/" + PlaceholderID)` |
| `CustomTrailPath` | `SceneHelper.GetScenePath("vfx/card_trail_" + PlaceholderID)` |
| `CustomMapMarkerPath` | `ImageHelper.GetImagePath("packed/map/icons/map_marker_" + PlaceholderID + ".png")` |
| `CustomIconPath` | `SceneHelper.GetScenePath("ui/character_icons/" + PlaceholderID + "_icon")` |
| `CustomIconTexturePath` | `ImageHelper.GetImagePath("ui/top_panel/character_icon_" + PlaceholderID + ".png")` |
| `CustomIconOutlineTexturePath` | `ImageHelper.GetImagePath($"ui/top_panel/character_icon_{PlaceholderID}_outline.png")` |
| `CustomEnergyCounterPath` | `SceneHelper.GetScenePath("combat/energy_counters/" + PlaceholderID + "_energy_counter")` |
| `CustomRestSiteAnimPath` | `SceneHelper.GetScenePath("rest_site/characters/" + PlaceholderID + "_rest_site")` |
| `CustomMerchantAnimPath` | `SceneHelper.GetScenePath("merchant/characters/" + PlaceholderID + "_merchant")` |
| `CustomArmPointingTexturePath` | `ImageHelper.GetImagePath("ui/hands/multiplayer_hand_" + PlaceholderID + "_point.png")` |
| `CustomArmRockTexturePath` | `..._rock.png` |
| `CustomArmPaperTexturePath` | `..._paper.png` |
| `CustomArmScissorsTexturePath` | `..._scissors.png` |
| `CustomCharacterSelectBg` | `SceneHelper.GetScenePath("screens/char_select/char_select_bg_" + PlaceholderID)` |
| `CustomCharacterSelectTransitionPath` | `"res://materials/transitions/" + PlaceholderID + "_transition_mat.tres"` |
| `CustomCharacterSelectIconPath` | `ImageHelper.GetImagePath("packed/character_select/char_select_" + PlaceholderID + ".png")` |
| `CustomCharacterSelectLockedIconPath` | `..._locked.png` |
| `CharacterSelectSfx` | `$"event:/sfx/characters/{PlaceholderID}/{PlaceholderID}_select"` |
| `CharacterTransitionSfx` | `$"event:/sfx/ui/wipe_{PlaceholderID}"` |
| `CustomAttackSfx` / `CustomCastSfx` / `CustomDeathSfx` | `event:/sfx/characters/{id}/{id}_attack` / `_cast` / `_die` |
| `GetArchitectAttackVfx()` | 固定 5 条：`vfx/vfx_attack_blunt`、`vfx/vfx_heavy_blunt`、`vfx/vfx_attack_slash`、`vfx/vfx_bloody_impact`、`vfx/vfx_rock_shatter` |

（源码里那句注释很有意思：`return list; //is this just decompiler optimized code or was it coded this way?` —— 这段确实是从反编译代码抄回来的。）

### 4.8 `CustomCharacterSelectEntry`：自定义角色选择项

用途（`CustomCharacterSelectEntry.cs:12-15`）：**注册一个能“解析”成可玩角色的自定义选择入口**，用于做“多角色合一”的角色包、或完全自定义的选择界面。

必做 / 常用成员：

| 成员 | 类型 | 行 | 说明 |
|---|---|---|---|
| `ButtonIconPath` | `public abstract string { get; }` | 33 | **唯一 abstract 成员**：按钮图标路径。 |
| `EntryId` | `virtual string => StringHelper.Slugify(GetType().FullName ?? GetType().Name)` | 28 | 稳定标识，建议带 mod 前缀。 |
| `EntryTitle` / `EntryDescription` | `virtual` | 38/43 | 未解析出具体角色时信息面板的标题/描述。 |
| `SortOrder` | `virtual int => 0` | 48 | 越小越靠前；排序键 `(SortOrder, EntryId)`。 |
| `VisibleInCharacterSelect` | `virtual bool => true` | 53 | 是否显示。 |
| `AvailabilitySourceCharacter` | `virtual CharacterModel? => null` | 58 | 复用某个原版角色的解锁状态与锁定提示。 |
| `UnlockedInCharacterSelect` | `virtual bool` 默认看源角色 | 64 | 是否已解锁可选。 |
| `InitialCharacter` | `virtual CharacterModel? => null` | 70 | 选中后默认解析到的角色。 |
| `ShowVanillaInfoPanelWhenUnresolved` / `...Resolved` | `virtual bool => true` | 75/80 | 是否显示原版信息面板。 |
| `LockedTitle` / `LockedDescription` | `virtual` | 85/91 | 锁定态文案（默认读 `main_menu_ui` 的 `CHARACTER_SELECT.locked.title`）。 |
| `CharacterSelectScenePath` / `CharacterSelectForegroundScenePath` | `virtual string? => null` | 96/101 | 背景层 / 前景层场景。 |
| `CreateCharacterSelectScene()` | `virtual Control` | 107 | 二者至少实现其一，否则抛 `InvalidOperationException`。 |
| `CreateCharacterSelectForegroundScene()` | `virtual Control?` | 126 | 返回 null 表示不要前景层。 |
| `RegisterScene(Control root, CustomCharacterSelectContext context)` | `virtual void` | 143 | 场景挂载后接线回调。 |
| `RegisterForegroundScene(...)` | `virtual void` | 150 | 同上，前景层。 |

`CustomCharacterSelectContext`（同文件 159-237）是给你场景用的运行时上下文：`Entry`、`Screen`、`Lobby`、`SceneRoot`、`ForegroundSceneRoot`、`SelectedCharacter`、`VanillaInfoPanelVisible`，以及方法 `SetCharacter(CharacterModel?)`、`ClearCharacter()`、`SetVanillaInfoPanelVisible(bool)`。

内部注册器（同文件 239-254）：`Register` 先走 `CustomContentDictionary.RegisterType` 去重，再 `Entries.Add` + 排序。

### 4.9 角色相关 Patch 速览

见 §5 中 `Abstracts\CustomCharacterModel.cs` 一整组（约 30 条）。核心是**把 `CharacterModel` 的每个资源属性 getter 都 prefix 掉**，改成读你的 `Custom*` 成员。

---

## 5. Hook / Patch 清单

统计：全仓库共 **约 200 个 `[HarmonyPatch]` 标注 / Patch 类**（含嵌套类与多目标 `TargetMethods()`）。下表按目录分组，列“目标类.成员 → 目的”。“目标”列中带引号的方法是**非 public / 名字为字面量**的成员（因为用了 `Publicizer`，可以直接写字符串）。

> 说明：`MethodType.Getter` 一律简写为 `(get)`；`MethodType.Async` 表示 patch 的是状态机的 `MoveNext`。

### 5.1 写在 `Abstracts\` 里的内联 patch（与基类同文件）

#### `Abstracts\CustomCardModel.cs`（7 条）

| 行 | 目标 | 目的 |
|---|---|---|
| 208 | `CardModel.Frame (get)` | 用 `CustomFrame` 或池的 `CustomFrame` 替换牌背贴图 |
| 226 | `CardModel.FrameMaterial (get)` | 用 `CreateCustomFrameMaterial` |
| 239 | `CardModel.BannerMaterial (get)` | 用 `CreateCustomBannerMaterial` |
| 251 | `CardModel.BannerMaterialPath (get)` | 用 `CustomBannerMaterialPath` |
| 264 | `CardModel."PortraitPngPath" (get)` | 用 `CustomPortraitPath` |
| 281 | `CardModel.Portrait (get)` | 用 `CustomPortrait`，回落 `ResourceLoader.Load(CustomPortraitPath)` |
| 300 | `CardModel.PortraitPath (get)` | 返回上述贴图的 `ResourcePath` |

#### `Abstracts\CustomCharacterModel.cs`（28 条）

| 行 | 目标 | 目的 |
|---|---|---|
| 217 | `NEnergyCounter."OutlineColor" (get)` | 读私有 `_player`，自定义能量计数器描边色 |
| 230 | `NEnergyCounter.Create` | 用 `NodeFactory<NEnergyCounter>.CreateFromResource(counter)` 造自定义计数器并回填 `_player` |
| 257 | `NCombatUi.Activate` | 把 `NStarCounter` 重挂到 `%StarAnchor`，让自定义计数器控制星星位置 |
| 288 | `NCharacterSelectScreen.InitCharacterButtons` | transpiler：把 `ModelDb.AllCharacters` 换成过滤版，隐藏 `HideFromVanillaCharacterSelect` 的角色 |
| 330 | `NCharacterSelectScreen.UpdateRandomCharacterVisibility` + `"RollRandomCharacter"`（或 beta 的 `StartRunLobby."BeginRunLocally"`）+ `NCharacterSelectButton.Init` | transpiler：随机角色池里剔除 `AllowInVanillaRandomCharacterSelect == false` 的角色 |
| 384 | `CharacterModel."VisualsPath" (get)` | 用 `CustomVisualPath` |
| 397 | `CharacterModel.CreateVisuals` | 用 `CreateCustomVisuals()` |
| 410 | `CharacterModel.GenerateAnimator` | 用 `SetupCustomAnimationStates(controller)` |
| 425 | `CharacterModel.TrailPath (get)` | `CustomTrailPath` |
| 439 | `CharacterModel."IconOutlineTexturePath" (get)` | `CustomIconOutlineTexturePath` |
| 453 | `CharacterModel."IconTexturePath" (get)` | `CustomIconTexturePath` |
| 467 | `CharacterModel."Icon" (get)` | `CustomIcon` |
| 481 | `CharacterModel."IconPath" (get)` | `CustomIconPath` |
| 495 | `CharacterModel."EnergyCounterPath" (get)` | `CustomEnergyCounterPath`；legacy 版则回落 `SceneHelper.GetScenePath("combat/energy_counters/ironclad_energy_counter")` |
| 510 | `CharacterModel."RestSiteAnimPath" (get)` | `CustomRestSiteAnimPath` |
| 524 | `CharacterModel.MerchantAnimPath (get)` | `CustomMerchantAnimPath` |
| 538 | `CharacterModel."ArmPointingTexturePath" (get)` | `CustomArmPointingTexturePath` |
| 552 | `CharacterModel."ArmRockTexturePath" (get)` | `CustomArmRockTexturePath` |
| 566 | `CharacterModel."ArmPaperTexturePath" (get)` | `CustomArmPaperTexturePath` |
| 580 | `CharacterModel."ArmScissorsTexturePath" (get)` | `CustomArmScissorsTexturePath` |
| 594 | `CharacterModel."CharacterSelectTransitionPath" (get)` | `CustomCharacterSelectTransitionPath` |
| 608 | `CharacterModel.CharacterSelectBg (get)` | `CustomCharacterSelectBg` |
| 622 | `CharacterModel."CharacterSelectIconPath" (get)` | `CustomCharacterSelectIconPath` |
| 636 | `CharacterModel."CharacterSelectLockedIconPath" (get)` | `CustomCharacterSelectLockedIconPath` |
| 650 | `CharacterModel."MapMarkerPath" (get)` | `CustomMapMarkerPath` |
| 666 | `CharacterModel."AttackSfx" (get)` | `CustomAttackSfx` |
| 680 | `CharacterModel."CastSfx" (get)` | `CustomCastSfx` |
| 694 | `CharacterModel."DeathSfx" (get)` | `CustomDeathSfx` |

#### 其它 Abstracts 文件

| 文件:行 | 目标 | 目的 |
|---|---|---|
| `CustomCardPoolModel.cs:78` | `NCardLibraryGrid."RefreshVisibility"` | `SeenByDefault` 的卡池在打开图鉴时全部标记为已见 |
| `CustomCardPoolModel.cs:90` | `CardPoolModel."FrameMaterial" (get)` | 按 `H/S/V` 生成并缓存 `ShaderMaterial`（仅在 `CardFrameMaterialPath == "card_frame_red"` 时） |
| `CustomRelicPoolModel.cs:34` | `NRelicCollection."LoadRelics"` | 遗物池 `SeenByDefault` 批量标记已见 |
| `CustomPotionPoolModel.cs:34` | `NPotionLab."LoadPotions"` | 药水池 `SeenByDefault` 批量标记已见 |
| `CustomPotionModel.cs:51` | `PotionModel.PackedImagePath (get)` | `CustomPackedImagePath` |
| `CustomPotionModel.cs:62` | `PotionModel.PackedOutlinePath (get)` | `CustomPackedOutlinePath` |
| `CustomPotionModel.cs:73` | `PotionModel."LargeImagePath" (get)`（可选，`Prepare()` 探测） | `CustomLargeImagePath` |
| `ICustomPower.cs:23` | `PowerModel."PackedIconPath" (get)` | `ICustomPower.CustomPackedIconPath`（64×64） |
| `ICustomPower.cs:37` | `PowerModel."BigIconPath" (get)` | `CustomBigIconPath`（256×256） |
| `ICustomPower.cs:51` | `PowerModel."BigBetaIconPath" (get)` | `CustomBigBetaIconPath`（256×256） |
| `CardModifier.cs:524` | `CardModel.UpgradeInternal` | 升级后逐个修饰器 `OnUpgrade()` 并重算动态变量 |
| `CardModifier.cs:538` | `CardModel.DowngradeInternal` | transpiler：在 `AfterDowngraded` 调用前插入 `OnDowngrade()` 逻辑 |
| `CardModifier.cs:563` | `CardModel.FinalizeUpgradeInternal` | 修饰器 `DynamicVars.FinalizeUpgrade()` |
| `CardModifier.cs:576` | `CardModel.UpdateDynamicVarPreview` | transpiler：追加修饰器的变量预览刷新 |
| `CustomActModel.cs:194` | `ActModel.CreateMap` | 自定义幕生成地图 |
| `CustomActModel.cs:206` | `ActModel.BackgroundScenePath (get)` | 自定义幕背景场景 |
| `CustomActModel.cs:218` | `ActModel.MapTopBgPath (get)` | 地图顶部背景 |
| `CustomActModel.cs:230` | `ActModel.MapMidBgPath (get)` | 地图中部背景 |
| `CustomActModel.cs:242` | `ActModel.MapBotBgPath (get)` | 地图底部背景 |
| `CustomActModel.cs:254` | `ActModel.RestSiteBackgroundPath (get)` | 营火背景 |
| `CustomActModel.cs:266` | `ActModel.GenerateBackgroundAssets` | 自定义幕的背景资源 |
| `CustomActModel.cs:278` | `NTreasureRoom._Ready` | 自定义幕的宝箱房节点 |
| `CustomActModel.cs:353` | `AchievementsHelper.CheckForDefeatedAllEnemiesAchievement` | 兼容自定义敌人，避免成就判定漏算 |
| `CustomActModel.cs:366` | `NRelicCollectionCategory.LoadRelics` | 自定义幕的遗物分类页 |
| `CustomAncientModel.cs:183` | `EventModel."BackgroundScenePath" (get)` | 自定义远古事件背景 |
| `CustomAncientModel.cs:197` | `AncientEventModel."MapIconPath" (get)` | 远古地图图标 |
| `CustomAncientModel.cs:210` | `AncientEventModel."MapIconOutlinePath" (get)` | 远古地图图标描边 |
| `CustomAncientModel.cs:223` | `AncientEventModel."RunHistoryIconOutlinePath" (get)` | 历史记录图标描边 |
| `CustomBadge.cs:260` | `NBadge.Create(string, BadgeRarity)` | 自定义徽章节点 |
| `CustomBadge.cs:293` | `Badge.IconPath (get)` | 自定义徽章图标 |
| `CustomEnchantmentModel.cs:14` | `EnchantmentModel.IconPath (get)` | 自定义附魔图标 |
| `CustomEncounterModel.cs:141` | `EncounterModel."ScenePath" (get)` | 自定义遭遇战场景 |
| `CustomEncounterModel.cs:153` | `EncounterModel.GetBackgroundAssets` | 遭遇战背景资源 |
| `CustomEncounterModel.cs:164` | `EncounterModel.CreateBackgroundAssetsForCustom` | 同上（自定义版） |
| `CustomEventModel.cs:143` | `EventModel.InitialPortraitPath (get)` | 自定义事件初始立绘 |
| `CustomEventModel.cs:156` | `EventModel.BackgroundScenePath (get)` | 自定义事件背景 |
| `CustomModifierModel.cs:58` | `ModelDb`（类级） | 为多个 `ModelDb` 成员挂载点 |
| `CustomModifierModel.cs:72` | `ModelDb.GoodModifiers (get)` | 追加自定义“正面”每日/自定义模式修饰符 |
| `CustomModifierModel.cs:87` | `ModelDb.BadModifiers (get)` | 追加“负面”修饰符 |
| `CustomModifierModel.cs:126` | `ModelDb.MutuallyExclusiveModifiers (get)` | 追加互斥关系 |
| `CustomMonsterModel.cs:115` | `MonsterModel.CreateVisuals` | 自定义怪物视觉 |
| `CustomMonsterModel.cs:128` | `MonsterModel."VisualsPath" (get)` | 自定义怪物场景路径（注释 `//TODO - swap to an override`） |
| `CustomMonsterModel.cs:141` | `MonsterModel.GenerateAnimator` | 自定义怪物动画器 |
| `CustomMonsterModel.cs:155` | `MonsterModel."AttackSfx" (get)` | 攻击音效 |
| `CustomMonsterModel.cs:169` | `MonsterModel."CastSfx" (get)` | 施法音效 |
| `CustomMonsterModel.cs:183` | `MonsterModel."DeathSfx" (get)` | 死亡音效 |
| `CustomOrbModel.cs:46` | `OrbModel."IconPath" (get)` | 自定义充能球图标 |
| `CustomOrbModel.cs:59` | `OrbModel."SpritePath" (get)` | 球体场景 |
| `CustomOrbModel.cs:72` | `OrbModel.CreateSprite` | 创建球体节点 |
| `CustomOrbModel.cs:90` | `OrbModel.GetRandomOrb` | 把自定义球纳入随机池 |
| `CustomResource.cs:32` | 动态（`TargetMethod()`） | 自定义资源管理器入口 |
| `CustomResource.cs:38` | `PlayerCombatState..ctor(Player)` | 初始化自定义资源容器 |
| `CustomResource.cs:49` | `PlayerCombatState.AfterCombatEnd` | 战斗结束重置资源 |
| `CustomResource.cs:61` | `PlayerCombatState.HasEnoughResourcesFor` | 资源是否足够支付 |
| `CustomResource.cs:80` | `CardModel.SpendResources`（Async） | 扣费逻辑 |
| `CustomResource.cs:96` | `CardPlay.Card (set)` | 出牌时同步资源上下文 |
| `CustomResource.cs:107` | `CardEnergyCost.AfterCardPlayedCleanup` | 出牌后清理 |
| `CustomResource.cs:118` | `CardModel.EndOfTurnCleanup` | 回合结束清理 |
| `CustomResource.cs:129` | `CardModel.SetToFreeThisCombat` | 本场免费 |
| `CustomResource.cs:138` | `CardModel.SetToFreeThisTurn` | 本回合免费 |
| `CustomResource.cs:149` | `CardModel.FinalizeUpgradeInternal` | 升级后重算资源费用 |
| `CustomResource.cs:160` | `CardModel.DowngradeInternal` | 降级后重算 |
| `CustomResource.cs:180` | `CardModel.CostsEnergyOrStars` | 自定义费用也算“消耗资源” |
| `CustomResource.cs:196` | `CardCmd.AutoPlay`（Async） | 自动打出时正确处理资源 |
| `CustomResource.cs:244` | `Hook.AfterEnergyReset`（Async） | 能量重置后刷新资源显示 |
| `CustomResource.cs:264` | `NCard.UpdateEnergyCostVisuals` | 卡面费用显示 |
| `CustomRestSiteOption.cs:20` | `RestSiteOption."IconPath" (get)` | 自定义营火选项图标 |
| `CustomTemporaryPowerModel.cs:60` | `PowerModel."IsInstanced" (get)`（`Prepare()` 探测） | 临时能力按“实例化”语义处理 |
| `CustomTemporaryPowerModel.cs:84` | `PowerModel."InstanceType" (get)` | 同上（新 API 分支） |

### 5.2 `BaseLibScenes\`（7 条）

| 文件:行 | 目标 | 目的 |
|---|---|---|
| `NCustomLinkedRewardSet.cs:178` | 动态 | 自定义连锁奖励节点初始化 |
| `NCustomLinkedRewardSet.cs:190` | `NRewardButton."OnFocus"` | 奖励按钮聚焦时展开连锁奖励提示 |
| `NCustomLinkedRewardSet.cs:196` | `NRewardButton."OnUnfocus"` | 失焦时收起 |
| `NCustomLinkedRewardSet.cs:205` | 动态 | 奖励界面接线 |
| `NCustomLinkedRewardSet.cs:212` | `NRewardsScreen._Ready` | 注入自定义奖励 UI |
| `Acts\NDynamicCombatBackground.cs:35` | `NCombatBackground."SetLayers"` | 动态战斗背景分层 |

### 5.3 `Commands\`（5 条，全部在 `MultiPileCardSelect.cs`）

| 行 | 目标 | 目的 |
|---|---|---|
| 172 | `NCardGrid.SetCards` | 支持“跨多个牌堆选牌”时正确摆卡 |
| 190 | `NCardGrid.InitGrid()` | 同上，初始化网格 |
| 205 | `NCardGrid."AssignCardsToRow"` | 同上，行分配 |
| 219 | `NGridCardHolder."OnFocus"` | 选牌时聚焦 |
| 235 | `NCardHolder."OnUnfocus"` | 失焦 |

### 5.4 `Common\Rewards\LinkedRewardSet\`（4 条，全部在 `CustomLinkedRewardSet.cs`）

| 行 | 目标 | 目的 |
|---|---|---|
| 235 | 动态 | 连锁奖励集合构造/接线 |
| 238 | `NRewardButton."SetReward"` | 让按钮显示连锁奖励 |
| 246 | `Reward."HoverTips" (get)` | 连锁奖励的悬停提示 |
| 258/261 | `RewardsSetSynchronizer.SelectLocalReward` | 多人同步选择 |

### 5.5 `Config\`（4 条）

| 文件:行 | 目标 | 目的 |
|---|---|---|
| `ModConfig.cs:22` | `NMainMenu._Ready` | 主菜单加载 mod 配置 |
| `ModConfig.cs:32` | `NGame.Quit` | 退出时保存配置 |
| `UI\NConfigDropdown.cs:13` | `NDropdownPositioner.OnVisibilityChange` | 修复下拉框定位 |
| `UI\NNativeScrollableContainer.cs:140` | `NScrollableContainer.UpdateScrollLimitBottom` | 修复滚动边界 |

### 5.6 `Extensions\`（1 条）

| 文件:行 | 目标 | 目的 |
|---|---|---|
| `DynamicVarExtensions.cs:90` | `DynamicVar.Clone` | 克隆时保留 BaseLib 扩展变量数据 |

### 5.7 `Hooks\`（2 条内联）

| 文件:行 | 目标 | 目的 |
|---|---|---|
| `IAfterCardDowngraded.cs:22` | `CardModel.DowngradeInternal` | 触发 `IAfterCardDowngraded` 钩子 |
| `IPlayCustomPowerSfx.cs:23` | `NCreature.OnPowerIncreased` | 用能力自定义音效替换默认音 |

### 5.8 `Patches\` 根目录

| 文件:行 | 目标 | 目的 |
|---|---|---|
| `BaseContent.cs:10/13` | `ModelDb.AllCharacters (get)` | `[HarmonyReversePatch]` 保留本体角色列表（硬编码 Ironclad/Silent/Regent/Necrobinder/Defect），供无 BaseLib mod 时回退 |
| `PostModInitPatch.cs:26/32` | `LocManager.Initialize`（Prefix） | early post-mod init：见 §2.5 |
| `PostModInitPatch.cs:129` | `LocManager.LoadLocFormatters`（Postfix） | 追加延迟注册的 SmartFormat 格式器 |
| `PostModInitPatch.cs:142` | `ModelDb.InitIds`（Prefix） | late post-mod init：存档属性校验、`SavedSpireField` 初始化 |
| `PostModInitPatch.cs:219` | `ModelDb.Preload`（Postfix） | 遍历 `ISceneConversions` 注册场景转换 |

### 5.9 `Patches\Audio\`（5 条）

| 文件:行 | 目标 | 目的 |
|---|---|---|
| `PlayResourcePatch.cs:11` | `NAudioManager.PlayOneShot` | 支持 `res://` 资源路径直接播放 |
| `PlayResourcePatch.cs:31` | `NAudioManager.PlayMusic` | 同上（音乐） |
| `SetVolumePatches.cs:9` | `SettingsSave.VolumeMaster (set)` | 音量变更时同步给 FMOD/自定义音频 |
| `SetVolumePatches.cs:18` | `SettingsSave.VolumeSfx (set)` | **已被注释掉**（非生效 patch） |
| `SetVolumePatches.cs:27` | `SettingsSave.VolumeBgm (set)` | 同上（BGM） |
| `SetVolumePatches.cs:36` | `SettingsSave.VolumeAmbience (set)` | 同上（环境音） |

### 5.10 `Patches\Compatibility\`（约 12 条）

| 文件:行 | 目标 | 目的 |
|---|---|---|
| `MissingLocPatch.cs:6/9` | `LocTable.GetLocString` | 缺失本地化键时返回占位文本而非崩溃 |
| `MissingLocPatch.cs:21` | `LocTable.GetRawText` | 同上 |
| `OptionalFormNodePatch.cs:8/16` | `NCreatureVisuals."AddFormVfx"` / `"RemoveFormVfx"`（`Prepare()` 探测） | 形态 VFX 节点缺失时跳过 |
| `UnknownCharacterPatches.cs:16` | `SaveManager.HasRunSave (get)` | 存档里有已卸载 mod 的角色时不视为“有存档”（防卡死） |
| `UnknownCharacterPatches.cs:40` | `SaveManager.HasMultiplayerRunSave (get)` | 同上（多人） |
| `UnknownCharacterPatches.cs:68` | `ProgressSaveManager."ObtainCharUnlockEpoch"` | 未知角色解锁进度容错 |
| `UnknownCharacterPatches.cs:77` | `ProgressSaveManager."CheckFifteenBossesDefeatedEpoch"` | 同上 |
| `UnknownCharacterPatches.cs:86` | `ProgressSaveManager."CheckFifteenElitesDefeatedEpoch"` | 同上 |

### 5.11 `Patches\Content\`（约 30 条）

| 文件:行 | 目标 | 目的 |
|---|---|---|
| `ArchaicToothTranscendenceUpgradesPatch.cs:8` | `ArchaicTooth.TranscendenceUpgrades (get)` | 支持自定义卡的“古牙”升级映射 |
| `ContentPatches.cs:20` | `ModelDb.InitIds` | `CustomContentDictionary` 宿主，postfix 里扫 `CustomBadge` |
| `ContentPatches.cs:148` | `ModelDb.AllCharacters (get)` | 追加 `CustomCharacters` |
| `ContentPatches.cs:158` | `ModelDb.AllSharedAncients (get)` | 追加自定义远古（也让它们进百科） |
| `ContentPatches.cs:168` | `RunManager.GenerateRooms` | 生成房间时捕获 `RunState`（供下一条判断“是否修改过的局”） |
| `ContentPatches.cs:186/191` | `ActModel."GenerateRooms"`（两套签名） | 把自定义远古塞进对应幕的候选集；`ForceAncientToSpawn` 强制指定远古 |
| `ContentPatches.cs:251` | `ModelDb.AllSharedCardPools (get)` | 追加共享卡池 |
| `ContentPatches.cs:270` | `ModelDb."AllSharedRelicPools" (get)` | 追加共享遗物池 |
| `ContentPatches.cs:289` | `ModelDb."AllSharedPotionPools" (get)` | 追加共享药水池 |
| `ContentPatches.cs:308` | `ModelDb.AllSharedEvents (get)` | transpiler 注入共享事件列表 |
| `ContentPatches.cs:330` | `ModelDb.Acts (get)` | transpiler 注入自定义幕并按 `Index`/`IsDefault`/`Id` 排序 |
| `CustomEnums.cs:225` | `CardKeywordExtensions.GetLocKeyPrefix` | 自定义关键词的本地化前缀 |
| `CustomEnums.cs:242` | `ModelDb.Init` | 注册自定义枚举/关键词 |
| `CustomPilePatches.cs:91` | `CardPile.Get` | 自定义牌堆（`CustomPile`）取牌 |
| `CustomPilePatches.cs:102` | `PileTypeExtensions.IsCombatPile` | 自定义堆是否算战斗堆 |
| `CustomPilePatches.cs:117` | `NCard.FindOnTable` | 自定义堆里的卡牌定位 |
| `CustomPilePatches.cs:152` | `PileTypeExtensions.GetTargetPosition` | 自定义堆的目标位置 |
| `CustomPilePatches.cs:190` | `PlayerCombatState.AllPiles (get)` | 把自定义堆纳入玩家牌堆集合 |
| `CustomRewardPatches.cs:11/27` | `Reward`（类级） / `Reward.FromSerializable` | 反序列化自定义奖励类型 |
| `DustyTomeCardPatch.cs:9` | `DustyTome.SetupForPlayer` | 支持 `ITomeCard` |
| `PrefixIdPatch.cs:11` | `ModelDb.GetEntry` | 自动 Id 前缀（§2.3） |
| `RewardSynchronizerPatches.cs:11/58` | `RewardSynchronizer` / `OnCombatEnded` | 多人奖励同步 |
| `StarterUpgradePatches.cs:8` | `TouchOfOrobas.GetUpgradedStarterRelic` | 自定义角色起始遗物的“升级替代”（`GetUpgradeReplacement`） |
| `TrashHeapPatch.cs:8` | `TrashHeap.Relics (get)` | 支持 `ITrashHeapRelic` |
| `TrashHeapPatch.cs:30` | `TrashHeap.Cards (get)` | 支持 `ITrashHeapCard` |

### 5.12 `Patches\Features\`（约 27 条）

| 文件:行 | 目标 | 目的 |
|---|---|---|
| `AutoPlayCustomTargetPatch.cs:19` | `CardCmd.AutoPlay` | 自动打出时正确处理自定义 TargetType |
| `BetterConsoleAutocompletePatch.cs:18` | `AbstractConsoleCmd.CompleteArgument` | 控制台补全更聪明 |
| `BetterConsoleAutocompletePatch.cs:56` | `NDevConsole.UpdateGhostText` | 补全幽灵文本 |
| `CustomTargetType.cs:178` | `ModelDb."Init"` | 注册自定义目标类型 |
| `CustomTargetType.cs:233` | `NCardPlay."ShowMultiCreatureTargetingVisuals"` | 自定义多目标可视化 |
| `CustomTargetType.cs:260` | `AttackCommand.GetPossibleTargets` | 自定义合法目标集合 |
| `CustomTargetType.cs:311` | `NMouseCardPlay."TargetSelection"` | 鼠标选目标 |
| `CustomTargetType.cs:336` | `NControllerCardPlay.Start` | 手柄选目标 |
| `CustomTargetType.cs:374` | `NControllerCardPlay."SingleCreatureTargeting"` | 单体目标选择 |
| `CustomTargetType.cs:459` | `ActionTargetExtensions.IsSingleTarget` | 自定义目标是否单体 |
| `CustomTargetType.cs:474` | `NTargetManager.AllowedToTargetCreature` | 是否允许指向该生物 |
| `CustomTargetType.cs:498` | `NCardPlay.TryPlayCard` | 出牌校验 |
| `CustomTargetType.cs:549` | `CardModel.CanPlayTargeting` | 能否在指定目标下打出 |
| `CustomTargetType.cs:568` | `CardModel.IsValidTarget` | 目标合法性 |
| `ExhaustivePatch.cs:10/13/41` | `CardModel`（动态度量，`Prepare()` 探测） | 支持 `ExhaustiveVar`（消耗后去向） |
| `PersistPatch.cs:12` | `CardModel`（动态） | 支持 `PersistVar`（打出后不弃） |
| `PurgePatch.cs:10/13/44` | `CardModel`（动态） | 支持“永久移除”关键词 |

> **特例：`Patches\Features\ModInteropPatch.cs`（401 行）不 patch 游戏**。它是“mod 之间的 ABI 互操作”：你在自己 mod 里写一个带 `[ModInterop("OtherModId")]` 的 `InteropClassWrapper` 子类/方法/属性，BaseLib 在 `PostModInitPatch` 阶段（见 §2.5）通过运行时 `Type.GetType("Ns.Type, TheirAssembly")` 找到**另一个 mod** 的真实类型，然后用 transpiler 把你方法体里的 `ret` 前插入一段 IL，转发到对方实现上（`ModInteropPatch.cs:124-128` 构造转发、`:225` 方法转发、`:293/:315` 属性读写、`:348/:364` 字段读写）。由此实现：**一个 mod 可以在不引用另一个 mod 编译期类型的前提下调用它**。

### 5.13 `Patches\Fixes\`（约 12 条）

| 文件:行 | 目标 | 目的 |
|---|---|---|
| `AnyPlayerCardTargetingPatches.cs:36` | `CardModel.IsValidTarget` | 支持“指向任意玩家”的卡 |
| `AnyPlayerCardTargetingPatches.cs:60` | `NCardPlay."TryPlayCard"` | 同上（出牌） |
| `AnyPlayerCardTargetingPatches.cs:201` | `NMouseCardPlay."TargetSelection"` | 同上（鼠标） |
| `AnyPlayerCardTargetingPatches.cs:228` | `NControllerCardPlay.Start` | 同上（手柄） |
| `AnyPlayerCardTargetingPatches.cs:269` | `NControllerCardPlay."SingleCreatureTargeting"` | 同上 |
| `AnyPlayerCardTargetingPatches.cs:370` | `CardCmd.AutoPlay` | 同上（自动打出） |
| `CardRewardSerializationPatches.cs:131` | `CardReward.ToSerializable` | 卡牌奖励存档补全 |
| `CardRewardSerializationPatches.cs:242` | `CombatRoom.ToSerializable` | 战斗房间存档 |
| `CardRewardSerializationPatches.cs:260` | `CombatRoom.FromSerializable` | 读档 |
| `CardRewardSerializationPatches.cs:293` | `Reward.FromSerializable` | 奖励读档 |
| `SkipSentryShutdownPatch.cs:13` | `SentryService.Shutdown` | 跳过 Sentry 关停（避免 mod 环境崩溃） |

### 5.14 `Patches\Hooks\`（约 15 条）

| 文件:行 | 目标 | 目的 |
|---|---|---|
| `AfterCardPlayedPatch.cs:15` | `Hook.AfterCardPlayed`（Async） | 让自定义钩子也能收到“卡牌打出后” |
| `MaxHandSizePatches.cs:100` | `CardPileCmd.CheckIfDrawIsPossibleAndShowThoughtBubbleIfNot` | 手牌上限变化后的抽牌提示 |
| `MaxHandSizePatches.cs:124` | `CombatManager.SetupPlayerTurn` | 回合开始时重置手牌上限 |
| `MaxHandSizePatches.cs:148` | `CardConsoleCmd.Process` | 控制台指令支持手牌上限 |
| `MaxHandSizePatches.cs:172/175` | `CardPileCmd."DrawInternal"`/`"Draw"`（Async） | 抽牌时应用动态手牌上限 |
| `MaxHandSizePatches.cs:211/214` | `CardPileCmd.Add`（Async） | 加牌时校验上限 |
| `MaxHandSizePatches.cs:273/276` | `Scrawl`/`Dredge`/`CrashLanding`/`Pillage` 的 `OnPlay`（Async） | 这些卡会大量抽牌，需绕过上限检查 |
| `MaxHandSizePatches.cs:314` | `NPlayerHand.StartCardPlay` | UI 层手牌上限 |
| `MaxHandSizePatches.cs:351` | 动态 | 手牌布局 |
| `MaxHandSizePatches.cs:362` | `HandPosHelper.GetPosition` | 手牌位置随上限自适应 |
| `MaxHandSizePatches.cs:383` | `HandPosHelper.GetAngle` | 手牌角度 |
| `MaxHandSizePatches.cs:405` | `HandPosHelper.GetScale` | 手牌缩放 |
| `ModifyBaseBlockPatches.cs:22/28` | `Hook.ModifyBlock` | `IModifyBaseBlock` 钩子链 |
| `ModifyBaseBlockPatches.cs:67/70` | `BlockVar`/`CalculatedBlockVar.UpdateCardPreview` | 预览值时套用修饰器的格挡加成 |
| `ModifyBaseDamagePatches.cs:22/28` | `Hook.ModifyDamage` | `IModifyBaseDamage` 钩子链 |
| `ModifyBaseDamagePatches.cs:67/70` | `DamageVar`/`OstyDamageVar`/`CalculatedDamageVar.UpdateCardPreview` | 预览值时套用伤害加成 |
| `ModifyBaseDamagePatches.cs:166` | `ExtraDamageVar.UpdateCardPreview` | 额外伤害预览 |
| `ModifyHealAmountPatches.cs:16` | `CreatureCmd.Heal`（Async） | `IHealAmountModifier` 治疗量修正 |

### 5.15 `Patches\Localization\`（约 18 条）

| 文件:行 | 目标 | 目的 |
|---|---|---|
| `AddAncientDialogues.cs:9` | `AncientDialogueSet.PopulateLocKeys` | 自定义远古对白本地化 |
| `AutoKeywordText.cs:6` | `CardKeywordOrder`（静态构造） | 自定义关键词自动生成文本 |
| `CustomLocTablePatches.cs:20` | `LocManager."ListLocalizationFiles"` | 让游戏发现 mod 的自定义 json 表 |
| `CustomLocTablePatches.cs:31` | `LocManager."LoadTable"` | 加载自定义表 |
| `CustomTooltips.cs:14` | `HoverTipFactory.FromKeyword` | 自定义关键词提示 |
| `DefaultLoc.cs:7` | `ModManager.GetModdedLocTables` | 提供默认本地化 |
| `DescriptionOverrides.cs:15` | `CardModel.GetDescriptionForPile` | 描述改写总入口（`CustomizeDescription` / `CustomizeDescriptionPost` 事件） |
| `ExtraTooltips.cs:13/16` | `CardModel.HoverTips (get)` | 追加卡牌额外提示 |
| `ExtraTooltips.cs:34` | `RelicModel.HoverTips (get)` | 遗物额外提示 |
| `ExtraTooltips.cs:46` | `PotionModel.HoverTips (get)` | 药水额外提示 |
| `ExtraTooltips.cs:56` | `PowerModel.HoverTips (get)` | 能力额外提示 |
| `HoverTipFactoryPatch.cs:10` | `HoverTipFactory.Static` | 静态提示工厂扩展 |
| `ModelLocPatch.cs:11` | `ModelDb.Init` | 模型内嵌本地化（`ILocalizationProvider`）注入 |
| `PowerModelLocPatch.cs:17/20` | `PowerModel."AddDumbVariablesToDescription"` | 能力描述变量 |
| `SimpleLoc.cs:8` | `LocManager.LoadTable` | 简单本地化注入 |

### 5.16 `Patches\Networking\`（约 7 条）

| 文件:行 | 目标 | 目的 |
|---|---|---|
| `CustomMessagePatches.cs:10/13` | `NetHostGameService..ctor` | 主机注册自定义消息处理器 |
| `CustomMessagePatches.cs:25/28` | `NetClientGameService..ctor` | 客户端注册自定义消息处理器 |
| `CustomMessagePatches.cs:40/43` | `RunManager.InitializeShared` | 初始化共享状态时注册 |
| `CustomMessagePatches.cs:53` | `RunManager.CleanUp` | 清理 |
| `CustomMessagePatches.cs:62/84` | `MessageTypes`（动态） | 重排消息类型 id，避免与本体冲突 |
| `CustomMessagePatches.cs:121` | `MessageTypes.TryGetMessageType` | 自定义消息类型解析 |

### 5.17 `Patches\Saves\`（约 27 条）

几乎是一条“给每个可存档模型补挂自定义字段”的机械表。统一模式：`Xxx.ToSerializable/FromSerializable` + `SerializableXxx.Serialize/Deserialize` 成对。

| 文件:行 | 目标 |
|---|---|
| `ExtendedSaveHandlers.cs:310/321` | `CardModel.ToSerializable` / `FromSerializable` |
| `:339/350` | `SerializableCard.Serialize` / `Deserialize` |
| `:360/371` | `RelicModel.ToSerializable` / `FromSerializable` |
| `:389/399` | `SerializableRelic.Serialize` / `Deserialize` |
| `:409/420` | `PotionModel.ToSerializable` / `FromSerializable` |
| `:430/440` | `SerializablePotion.Serialize` / `Deserialize` |
| `:450/461` | `Player.ToSerializable` / `FromSerializable` |
| `:471/481` | `SerializablePlayer.Serialize` / `Deserialize` |
| `:491/502` | `Reward.ToSerializable` / `FromSerializable` |
| `:512/522` | `SerializableReward.Serialize` / `Deserialize` |
| `:532/543` | `EnchantmentModel.ToSerializable` / `FromSerializable` |
| `:553/563` | `SerializableEnchantment.Serialize` / `Deserialize` |
| `:573` | `RunManager.ToSave` |
| `:584` | `RunManager.CanonicalizeSave` |
| `:594` | `RunState.FromSerializable` |
| `:604` | `SerializableRun.Anonymized` |
| `:615/625` | `SerializableRun.Serialize` / `Deserialize` |
| `ExtendedSaveTypes.cs:15` | `MegaCritSerializerContext.GetTypeInfo`（显式接口实现） |

### 5.18 `Patches\UI\`（约 55 条）

| 文件:行 | 目标 | 目的 |
|---|---|---|
| `AddSubtypesToTypePlaquePatch.cs:14` | `NCard.UpdateTypePlaque` | 类型铭牌上追加子类型 |
| `AncientSourceLabel.cs:18` | `NAncientNameBanner."AnimateVfx"` | 远古名字条上标注来源 mod |
| `CharacterSelectStartingRelicsPatch.cs:14` | 动态 | 起始遗物展示接线 |
| `:26` | `NRelicBasicHolder."OnFocus"` | 遗物悬停说明 |
| `:41` | `NCharacterSelectScreen.SelectCharacter` | 选角时刷新起始遗物 |
| `:56/65` | `NCharacterSelectScreen.OnSubmenuOpened` | 打开子菜单时隐藏/恢复 |
| `:73` | `NCharacterSelectScreen.OnSubmenuClosed` | 关闭子菜单 |
| `:80/93` | `NCharacterSelectScreen."OnEmbarkPressed"` | 出发前校验 |
| `:103` | `NCharacterSelectScreen."OnUnreadyPressed"` | 取消准备 |
| `CustomAnimationPatch.cs:13/16` | `NCreature.StartDeathAnim` | 自定义死亡动画时长 |
| `:30` | `NCreature.AnimDie`（Async） | 死亡动画流程 |
| `:50` | `NCreature.AnimTempRevive` | 临时复活动画 |
| `:59` | `NCreature.SetAnimationTrigger` | 动画触发器映射 |
| `CustomCharacterSelectEntryPatch.cs:20/25` | `NCharacterSelectScreen."InitCharacterButtons"` | 注入自定义选择项按钮 |
| `:59/77` | `NCharacterSelectScreen.OnSubmenuOpened/Closed` | 自定义选择项场景的显示/隐藏 |
| `:84` | `NCharacterSelectScreen.SelectCharacter` | 选中自定义项 |
| `:92/104` | `NCharacterSelectScreen."OnEmbarkPressed"` | 要求先解析出角色才能出发 |
| `:117` | `NCharacterSelectScreen."OnUnreadyPressed"` | 取消 |
| `CustomCharacterStatsPatch.cs:19` | `NGeneralStatsGrid.LoadStats` | 自定义角色统计页 |
| `CustomCompendiumPatch.cs:19` | `NCardLibrary._Ready` | 百科里加自定义角色分页 |
| `CustomEnergyIconPatches.cs:14` | `EnergyIconHelper.GetPath(string)` | 自定义能量图标路径 |
| `CustomEnergyIconPatches.cs:26` | `EnergyIconsFormatter."TryEvaluateFormat"` | 文本里的能量符号格式化 |
| `CustomRunScreenScrollPatch.cs:9` | `NCustomRunScreen."InitCharacterButtons"` | 自定义模式（Custom Run）选角滚动 |
| `EventSourceLabel.cs:17` | `NEventLayout.SetEvent` | 事件页标注来源 mod |
| `ExtraCardUi.cs:13` | 动态 | 卡面额外 UI（第二数值等）接线 |
| `ExtraCardUi.cs:203` | `NCard.Reload` | 重载卡面时重绘 |
| `ExtraCardUi.cs:215` | `NCard._Ready` | 首次构建 |
| `ExtraCombatUi.cs:21` | 动态 | 战斗 UI 额外元素 |
| `ExtraCombatUi.cs:232` | `NCombatUi.Activate` | 战斗开始时挂载 |
| `HealthBarForecastPatch.cs:19/29` | `NHealthBar."RefreshForeground"` | 血条预测层（`IHealthBarForecastSource`） |
| `:36` | `NHealthBar."SetHpBarContainerSizeWithOffsetsImmediately"` | 容器尺寸 |
| `:49` | `NHealthBar."RefreshMiddleground"` | 中层 |
| `:56` | `NHealthBar."RefreshText"` | 文本 |
| `InRunCompendiumPatch.cs:11` | `NCardLibrary.OnSubmenuOpened` | 局内百科打开定位 |
| `MerchantCharacterAnimPatch.cs:10/13` | `NMerchantCharacter._Ready` | 商人处角色动画 |
| `:27` | `NMerchantCharacter.PlayAnimation` | 播放动画 |
| `ModelUiPatch.cs:34/44/57` | `NCard."Reload"` / `NRelic."Reload"` / `NPotion."Reload"` | 模型 UI 通用重载（贴图/提示） |
| `ModSourceTooltip.cs:17` | 动态 | 来源 mod 提示基类 |
| `:63/71/79/87/95/103/111` | `RelicModel` / `PotionModel` / `CardModel` / `PowerModel` / `OrbModel` / `EnchantmentModel` / `AfflictionModel` 的 `HoverTips (get)` | 给所有模型提示追加“来自哪个 mod” |
| `MonsterSourceLabel.cs:14` | `NCreatureStateDisplay."RefreshValues"` | 怪物状态栏标注来源 |
| `NCreditsScreenPatch.cs:15/19/24/29` | `NCreditsScreen._Ready` / `DefaultFocusedControl (get)` / `_ExitTree` | 制作人员名单页 |
| `RelicImageOverridePatch.cs:11/30/37/44` | `RelicModel.PackedIconPath` / `"PackedIconOutlinePath"` / `"BigIconPath"` getter | 按角色覆盖遗物图标（`YummyCookie` 用） |
| `RoomIconPathPatch.cs:12/37` | `ImageHelper.GetRoomIconPath` / `GetRoomIconOutlinePath` | 自定义房间图标 |
| `SceneConversionPatch.cs:18/21` | `PackedScene.Instantiate(GenEditState)` | **把纯 Godot 场景自动“升级”成游戏 `N*` 节点** |
| `ScrollCharSelectPatch.cs:12/20` | `NCharacterSelectScreen._Ready` + 可选 `NDreadScreen._Ready`、`NBlitzScreen._Ready` | 角色太多时选择界面可滚动 |
| `ShowModelIdCacheHash.cs:7` | `NDebugInfoLabelManager.UpdateText` | 调试信息里显示模型 Id 缓存哈希 |

### 5.19 `Patches\Utils\`（约 14 条）

| 文件:行 | 目标 | 目的 |
|---|---|---|
| `HarmonyPatchDumpMainMenuPatch.cs:11` | `NMainMenu._Ready` | 主菜单时触发 patch 清单导出（`Diagnostics\HarmonyPatchDump*`） |
| `LogPatch.cs:84` | `NMainMenu._Ready` | 日志窗口/日志桥接初始化 |
| `ModConfigPatch.cs:14` | `NMainMenuSubmenuStack.GetSubmenuType(Type)` | 把 mod 配置页接入设置菜单 |
| `ModConfigPatch.cs:36` | `NMainMenu._Ready` | 主菜单注入配置按钮 |
| `ModConfigPatch.cs:91` | `NSettingsScreen._Ready` | 设置页注入 |
| `ModConfigPatch.cs:168` | `NSettingsScreen."OnSubmenuShown"` | 子菜单显示时刷新 |
| `SavedSpireFieldPatch.cs:10/21/36` | `SavedProperties.FromInternal` / `FillInternal` | `SavedSpireField` 的存取挂钩 |
| `SelfApplyDebuffPatch.cs:18/21` | `PowerCmd."Apply"`（7 参或 6 参） | 修“给自己上 debuff”时错误地打给敌人的问题 |
| `TwoAmountPowers.cs:14/17` | `NPower."RefreshAmount"` | 双数值能力显示（`IHasSecondAmount`） |
| `TwoAmountPowers.cs:50/58` | `NPower.SubscribeToModelEvents` / `UnsubscribeFromModelEvents` | 订阅/退订模型事件 |
| `UpgradeInternalPatch.cs:9` | `CardModel.UpgradeInternal` | 让 `ConstructedCardModel.ConstructedUpgrade()` 生效 |

### 5.20 `Utils\` 内联（2 条）

| 文件:行 | 目标 | 目的 |
|---|---|---|
| `CustomCharacterUtils.cs:222` | `ModelDb.Init` | 角色相关工具初始化 |
| `SpireField.cs:35` | `AbstractModel.MutableClone` | 克隆模型时复制 `SpireField` 附加数据 |

---

## 6. 文件清单（按功能分组）

> 路径均相对 `_reference\BaseLib-StS2-master\`。★ 标记的是该目录的“主入口”文件。

### 6.1 根目录（构建 / 清单 / 入口）

| 文件 | 作用 |
|---|---|
| ★ `BaseLib.csproj` | MSBuild 工程：SDK、引用、打包、拷贝 Target |
| ★ `BaseLib.json` | mod manifest（§1.4） |
| ★ `BaseLibMain.cs` | `[ModInitializer]` 入口（§1.5） |
| `BaseLib.sln` | 解决方案 |
| `Sts2PathDiscovery.props` | 三平台路径自动探测（§1.2） |
| `local.props.template` | 本机路径配置模板 |
| `project.godot` | Godot 工程配置：`config/name="BaseLib"`、`config/features=PackedStringArray("4.5", "C#", "Mobile")`、`project/assembly_name="BaseLib"`、`renderer/rendering_method="mobile"` |
| `export_presets.cfg` | Godot 导出预设（`"BasicExport"`，被 `GodotPublish` Target 引用） |
| `build\BaseLib.props` | 随 nupkg 分发的 props（让下游工程自动部署到 mods 目录） |
| `Properties\launchSettings.json` | 调试启动配置 |
| `Properties\PublishProfiles\FolderProfile.pubxml(.user)` | 发布配置 |
| `README.md` / `LICENSE.txt` / `Notes.txt` / `.gitignore` / `.gitattributes` | 文档与元数据 |

### 6.2 `Abstracts\`（43 个文件，框架核心）

**模型基类（有内容注册语义）**

| 文件 | 一句话 |
|---|---|
| ★ `CustomCardModel.cs` | 卡牌基类（§3） |
| `ConstructedCardModel.cs` | 构造式卡牌（§3.6） |
| ★ `CustomCharacterModel.cs` | 角色基类（§4） |
| `PlaceholderCharacterModel.cs` | 复用原版资源的角色基类（§4.7） |
| `CustomCharacterSelectEntry.cs` | 自定义角色选择项（§4.8） |
| `CustomCardPoolModel.cs` | 卡池基类（§4.6） |
| `CustomRelicPoolModel.cs` | 遗物池基类 |
| `CustomPotionPoolModel.cs` | 药水池基类 |
| `CustomRelicModel.cs` | 遗物基类（`GetUpgradeReplacement`、`Localization`） |
| `CustomPotionModel.cs` | 药水基类（三套贴图路径） |
| `CustomPowerModel.cs` | 能力基类（`CustomPackedIconPath`/`CustomBigIconPath`/`CustomBigBetaIconPath`） |
| `CustomTemporaryPowerModel.cs` | 临时能力（回合结束自动移除） |
| `CustomTemporaryPowerModelWrapper.cs` | 上述的包装实现 |
| `CustomOrbModel.cs` | 充能球 |
| `CustomMonsterModel.cs` | 怪物 |
| `CustomPetModel.cs` | 宠物 |
| `CustomEncounterModel.cs` | 遭遇战 |
| `CustomEventModel.cs` | 事件 |
| `CustomAncientModel.cs` | 远古事件（`IsValidForAct`、`ShouldForceSpawn`） |
| `CustomActModel.cs` | 幕（Act） |
| `CustomModifierModel.cs` | 每日/自定义模式修饰符 |
| `CustomEnchantmentModel.cs` | 附魔 |
| `CustomRestSiteOption.cs` | 营火选项 |
| `CustomReward.cs` | 奖励类型 |
| `CustomBadge.cs` | 徽章 |
| `CustomMessage.cs` | 自定义网络消息 |
| `CustomTargetedMessage.cs` | 带目标的自定义网络消息 |
| `CustomPile.cs` | 自定义牌堆 |
| `CustomResource.cs` | 自定义资源（第二货币等，含 `CustomResources<T>`） |
| `CustomSingletonModel.cs` | 常驻 Hook 接收器（`HookType.None/Combat/Run`） |
| `CardModifier.cs` | 卡牌修饰器（§3.7 第 7 点） |
| `IAutoRegisterFormatSpecifier.cs` | SmartFormat 格式器自动注册标记 |

**纯接口（无实现）**

| 文件 | 成员/含义 |
|---|---|
| `ICustomModel.cs` | 空标记接口 → Id 前缀 + 来源标注 |
| `ICustomPower.cs` | `CustomPackedIconPath` / `CustomBigIconPath` / `CustomBigBetaIconPath` |
| `ICustomEnergyIconPool.cs` | `BigEnergyIconPath` / `TextEnergyIconPath` |
| `ILocalizationProvider.cs` | `LocTable` + `Localization`，**并定义全部 `*Loc` 记录类型** |
| `ISceneConversions.cs` | `RegisterSceneConversions()` |
| `IHasSecondAmount.cs` | 双数值能力（配合 `TwoAmountPowers.cs`） |
| `ICustomTypeTextCard.cs` | 卡牌类型文本可定制 |
| `ITomeCard.cs` | “巨著”类卡（配合 `DustyTomeCardPatch`） |
| `ITranscendenceCard.cs` | 可“超越升级”的卡（配合 `ArchaicToothTranscendenceUpgradesPatch`） |
| `ITrashHeapCard.cs` | 可出现在“垃圾堆”里的卡 |
| `ITrashHeapRelic.cs` | 可出现在“垃圾堆”里的遗物 |

### 6.3 `Hooks\`（12 个文件，公共钩子接口）

| 文件 | 钩子 |
|---|---|
| `BaseLibHooks.cs` | 钩子聚合/入口 |
| `CustomResourceHooks.cs` | 自定义资源相关钩子 |
| `HealthBarForecastRegistry.cs` / `HealthBarForecasts.cs` | 血条预测注册与数据结构 |
| `IHealthBarForecastSource.cs` | `GetHealthBarForecastSegments` |
| `IAfterCardDowngraded.cs` | 卡牌降级后 |
| `IAfterScryed.cs` | 占卜后 |
| `ICardTypeTextModifier.cs` | 卡牌类型文本 |
| `IHealAmountModifier.cs` | 治疗量修正 |
| `IMaxHandSizeModifier.cs` | 手牌上限修正 |
| `IModifyScryAmount.cs` | 占卜数量修正 |
| `IPlayCustomPowerSfx.cs` | 能力音效 |

### 6.4 `Patches\`（按子目录，共 20 个子目录）

| 子目录 | 文件 | 主题 |
|---|---|---|
| 根 | `BaseContent.cs`、`PostModInitPatch.cs` | 本体内容回退、post-mod 初始化 |
| `Audio\` | `PlayResourcePatch.cs`、`SetVolumePatches.cs` | 资源音频播放、音量同步 |
| `Compatibility\` | `MissingLocPatch.cs`、`OptionalFormNodePatch.cs`、`UnknownCharacterPatches.cs` | 缺失本地化/节点/未知角色容错 |
| `Content\` | `ArchaicToothTranscendenceUpgradesPatch.cs`、`ContentPatches.cs`、`CustomEnums.cs`、`CustomPilePatches.cs`、`CustomRewardPatches.cs`、`DustyTomeCardPatch.cs`、`PrefixIdPatch.cs`、`RewardSynchronizerPatches.cs`、`StarterUpgradePatches.cs`、`TrashHeapPatch.cs` | **内容注册主战场** |
| `Features\` | `AutoPlayCustomTargetPatch.cs`、`BetterConsoleAutocompletePatch.cs`、`CustomTargetType.cs`、`ExhaustivePatch.cs`、`PersistPatch.cs`、`PurgePatch.cs`、`ModInteropPatch.cs` | 目标类型、关键词、控制台、mod 互操作 |
| `Fixes\` | `AnyPlayerCardTargetingPatches.cs`、`CardRewardSerializationPatches.cs`、`SkipSentryShutdownPatch.cs` | 本体 bug 修补 |
| `Hooks\` | `AfterCardPlayedPatch.cs`、`MaxHandSizePatches.cs`、`ModifyBaseBlockPatches.cs`、`ModifyBaseDamagePatches.cs`、`ModifyHealAmountPatches.cs` | 扩展游戏 `Hook` 系统 |
| `Localization\` | `AddAncientDialogues.cs`、`AutoKeywordText.cs`、`CustomLocTablePatches.cs`、`CustomTooltips.cs`、`DefaultLoc.cs`、`DescriptionOverrides.cs`、`ExtraTooltips.cs`、`HoverTipFactoryPatch.cs`、`ModelLocPatch.cs`、`PowerModelLocPatch.cs`、`SimpleLoc.cs` | 本地化与提示 |
| `Networking\` | `CustomMessagePatches.cs` | 自定义网络消息 |
| `Saves\` | `ExtendedSaveHandlers.cs`、`ExtendedSaveTypes.cs` | 扩展存档字段 |
| `UI\` | `AddSubtypesToTypePlaquePatch.cs`、`AncientSourceLabel.cs`、`CharacterSelectStartingRelicsPatch.cs`、`CustomAnimationPatch.cs`、`CustomCharacterSelectEntryPatch.cs`、`CustomCharacterStatsPatch.cs`、`CustomCompendiumPatch.cs`、`CustomEnergyIconPatches.cs`、`CustomRunScreenScrollPatch.cs`、`EventSourceLabel.cs`、`ExtraCardUi.cs`、`ExtraCombatUi.cs`、`HealthBarForecastPatch.cs`、`InRunCompendiumPatch.cs`、`MerchantCharacterAnimPatch.cs`、`ModelUiPatch.cs`、`ModSourceTooltip.cs`、`MonsterSourceLabel.cs`、`NCreditsScreenPatch.cs`、`RelicImageOverridePatch.cs`、`RoomIconPathPatch.cs`、`SceneConversionPatch.cs`、`ScrollCharSelectPatch.cs`、`ShowModelIdCacheHash.cs` | UI 全领域 |
| `Utils\` | `HarmonyPatchDumpMainMenuPatch.cs`、`LogPatch.cs`、`ModConfigPatch.cs`、`SavedSpireFieldPatch.cs`、`SelfApplyDebuffPatch.cs`、`TwoAmountPowers.cs`、`UpgradeInternalPatch.cs` | 工具/调试/配置 UI |

### 6.5 `Utils\`（约 45 个文件 + 3 个子目录）

| 分组 | 文件 |
|---|---|
| 通用工具 | `GeneralExtensions`（在 Extensions）、`CommonActions.cs`、`Holder.cs`、`WeightedList.cs`、`ChainedEnumerable.cs`、`ReflectionUtils.cs`、`DynamicVarSource.cs`、`WhatMod.cs`、`ModCredits.cs`、`BaseLibTip.cs`、`TooltipSource.cs`、`OptionPools.cs`、`GodotUtils.cs`、`GodotMethod.cs`、`ShaderUtils.cs`、`SavePatchUtils.cs`、`SpireField.cs`、`PoolAttribute.cs`、`HookUtils.cs` |
| 角色/内容 | `CustomCharacterUtils.cs`、`CustomBackgroundAssets.cs`、`AncientDialogueUtil.cs`、`AncientOption.cs`、`CustomAnimation.cs`、`CustomLocTableManager.cs`、`MonsterActions.cs`、`MoveBuilder`（在 `Monsters\`） |
| 音频 | `FmodAudio.cs` |
| 兼容 | `BetaMainCompatibility.cs` |
| `Attributes\` | `CustomIDAttribute.cs` |
| `ModInterop\` | `InteropClassWrapper.cs`、`ModInteropAttributes.cs` |
| `NodeFactories\` | `NodeFactory.cs`、`ControlFactory.cs`、`NCreatureVisualsFactory.cs`、`NCustomTreasureRoomChestFactory.cs`、`NEnergyCounterFactory.cs`、`NMerchantCharacterFactory.cs`、`NRestSiteCharacterFactory.cs` |
| `Patching\` | `InstructionPatcher.cs`、`InstructionMatcher.cs`、`CallMatcher.cs`、`IMatcher.cs`、`AsyncMethodCall.cs`、`AsyncMethodSections\`（`AsyncMethodContext.cs`、`BranchingStateSection.cs`、`BranchSection.cs`、`EndingSection.cs`、`IAsyncMethodSection.cs`、`LoadStateSection.cs`、`MoveNextSection.cs`、`StateInfo.cs`、`StateParamInfo.cs`） |

### 6.6 `Extensions\`（27 个文件，全部是扩展方法）

`ActModelExtensions`、`AttackCommandExtensions`、`AudioStreamPlayerExtensions`、`CardExtensions`、`CardSelectorPrefsExtensions`、`CodeInstructionExtensions`、`ControlExtensions`、`DynamicVarExtensions`、`DynamicVarSetExtensions`、`FieldInfoExtensions`、`FloatExtensions`、`GeneralExtensions`、`HarmonyExtensions`、`IComparableExtensions`、`IEnumerableExtensions`、`ImageHelperExtensions`、`IntExtensions`、`ListExtensions`、`MethodBaseExtensions`、`MethodInfoExtensions`、`ModelDbExtensions`、`ModelExtensions`、`NodeExtensions`、`PlayerCombatStateExtensions`、`PlayerExtensions`、`PowerExtensions`、`PublicPropExtensions`、`RelicModelExtensions`、`StringExtensions`、`TypeExtensions`、`TypePrefix`

其中最常用的两个：`ModelDbExtensions`（`ModelDb.CardModifier<T>()`）、`TypePrefix`（Id 前缀）。

### 6.7 `Cards\`（变量与关键词）

| 文件 | 作用 |
|---|---|
| `BaseLibKeywords.cs` | 框架级自定义关键词定义 |
| `Variables\CustomCalculatedVar.cs` | 自定义计算变量基类 |
| `Variables\CustomCalculatedBlockVar.cs` | 自定义计算格挡 |
| `Variables\CustomCalculatedDamageVar.cs` | 自定义计算伤害 |
| `Variables\CustomExtraDamageVar.cs` | 额外伤害变量 |
| `Variables\DisplayVar.cs` | 只用于显示、不参与结算的变量 |
| `Variables\ExhaustiveVar.cs` | “消耗后去向”变量（配 `ExhaustivePatch`） |
| `Variables\PersistVar.cs` | “打出后不弃”变量（配 `PersistPatch`） |
| `Variables\RefundVar.cs` | 返还资源变量 |
| `Variables\ScryVar.cs` | 占卜数量变量 |
| `Variables\SelfPowerVar.cs` | 给自己上能力的变量 |

### 6.8 `Commands\`（3 个）

| 文件 | 作用 |
|---|---|
| `BaseLibCardSelectCmd.cs` | 卡牌选择指令 |
| `MultiPileCardSelect.cs` | 跨牌堆选牌 |
| `ScryCmd.cs` | 占卜指令 |

### 6.9 `Common\Rewards\`（6 个）

| 文件 | 作用 |
|---|---|
| `CardTransformReward.cs` | 卡牌变换奖励 |
| `CardUpgradeReward.cs` | 卡牌升级奖励 |
| `RandomCardUpgradeReward.cs` | 随机卡牌升级奖励 |
| `LinkedRewardSet\CustomLinkedRewardSet.cs` | 连锁奖励集合 |
| `LinkedRewardSet\CustomLinkedRewardChoiceMessage.cs` | 连锁奖励选择消息（多人同步） |
| `LinkedRewardSet\LinkedRewardType.cs` | 连锁奖励类型枚举 |

### 6.10 `Config\`（7 + 11 个）

| 文件 | 作用 |
|---|---|
| `ModConfig.cs` | 配置基类（含存档/UI 接线） |
| `SimpleModConfig.cs` | 简化配置基类（含 `[ConfigVisibleIf]` 等条件显示逻辑） |
| `ConfigAttributes.cs` | 配置特性 |
| `ModConfigRegistry.cs` | 配置注册表（`ModConfigRegistry.Register(ModId, config)`） |
| `BaseLibConfig.cs` | BaseLib 自身配置项 |
| `GodotColorConverter.cs` | 颜色 JSON 转换 |
| `NativeFileDialogChrome.cs` | 原生文件对话框 |
| `UI\` | `NConfigButton`、`NConfigCollapsibleSection`、`NConfigColorPicker`、`NConfigDropdown`、`NConfigDropdownItem`、`NConfigLineEdit`、`NConfigOptionRow`、`NConfigSlider`、`NConfigTickbox`、`NModConfigSubmenu`、`NModListButton`、`NNativeScrollableContainer`、`ISelectionReticle` |

### 6.11 `BaseLibScenes\`（9 个 Godot 节点脚本）

`NAdditionalCostDisplay`、`NAdditionalResourceDisplay`、`NCustomCharacterSelectEntryButton`、`NCustomLinkedRewardSet`、`NHorizontalScrollContainer`、`NLogWindow`、`NRewardHighlight`、`Acts\NCustomTreasureRoomChest`、`Acts\NDynamicCombatBackground`

### 6.12 其它目录

| 目录 | 文件 | 作用 |
|---|---|---|
| `Audio\` | `ModAudio.cs` | FMOD 音频封装 |
| `ConsoleCommands\` | `LogWindowPlacement.cs`、`OpenLogWindow.cs` | 控制台指令：打开日志窗口 |
| `Diagnostics\` | `HarmonyPatchDumpCoordinator.cs`、`HarmonyPatchDumpWriter.cs` | 把已生效的 Harmony patch 清单导出成文件（排查冲突神器） |
| `Monsters\` | `MoveBuilder.cs` | 怪物招式声明的流畅构造器 |

### 6.13 `BaseLib\`（随 `.pck` 打包的资源）

| 子目录 | 内容 |
|---|---|
| `images\config\` | `collapse_expand.png`、`configbutton.png` |
| `images\powers\` | `baselib-power_temp_up.png`、`baselib-power_temp_down.png` + `big\` 两个大图 |
| `images\ui\reward_screen\` | `reward_icon_card_transform.png`、`reward_icon_card_upgrade.png`、`reward_icon_card_upgrade_random.png` |
| `localization\<lang>\` | 8 种语言：`deu`、`eng`、`fra`、`ita`、`jpn`、`kor`、`rus`、`zhs`；每语言含 `card_keywords.json`、`card_selection.json`、`gameplay_ui.json`、`main_menu_ui.json`、`powers.json`、`settings_ui.json`、`static_hover_tips.json`（各语言覆盖度不同，`eng` 最全，还有 `credits.json`；`deu`/`jpn` 等有全 7 个） |
| `scenes\` | `dynamic_background.tscn`、`linked_reward_set.tscn`、`LogWindow.tscn` |
| 根 | `mod_image.png`（mod 列表封面） |

### 6.14 `docs\`（仓库自带文档，仅 2 个）

`docs\auto_conversion.md`（场景自动转换说明）、`docs\FmodAudio.md`（FMOD 音频接入说明）。

---

## 7. 未确认项与踩坑提示

### 7.1 明确标注的未确认项

1. **⚠️ 未确认**：`ModelDb` 扫描 mod 程序集并实例化模型原型的精确实现（`sts2_decompiled\MegaCrit.Sts2.Core.Models\ModelDb.cs` 未逐行通读）。本文“谁 new 出原型由游戏负责”的结论基于 `ModHelper.ConcatModelsFromMods` 里 `ModelDb.GetById<TModelType>(ModelDb.GetId(t))` 的用法反推。
2. **⚠️ 未确认**：`CustomEncounterModel` / `CustomAncientModel` / `CustomEventModel` / `CustomActModel` / `CustomPotionModel` 的构造函数是否**确实**在自己的 ctor 里调用 `AddEncounter/AddAncient/AddEvent/AddAct`（只在 `ContentPatches.cs` 看到这些方法定义，未逐文件确认调用点）。
3. **⚠️ 未确认**：`CardModifier` 是否有自动注册（未在其文件中看到 `CustomContentDictionary` 调用）。
4. **⚠️ 未确认**：`Steamworks.NET` 引用在 BaseLib 内的具体使用点。
5. **⚠️ 未确认**：`baseCost = -1` 是否就是 X 费的约定（未在源码中找到硬编码说明）。
6. **⚠️ 未确认**：manifest 是否还有 BaseLib 未使用的可选字段（如 `homepage`、`update_keys`）。
7. **⚠️ 未确认**：`IsValidPool` 从 `poolType.BaseType` 起走，导致 `Pool` 直接指向 `CardPoolModel` 时会抛 "not a valid pool type" 是否是有意设计。

### 7.2 踩坑提示（从源码直接可证的）

1. **`PoolAttribute` 是卡/遗物/药水的硬性要求**。忘了标 → 该模型第一次被实例化时抛 `"Model ... must be marked with a PoolAttribute to determine which pool to add it to."`。
2. **注册时机必须早于池子冻结**。游戏侧 `AddModelToPool` 在 `isFrozen` 后抛 `"...but it's too late! You must add content before the game is initialized."`。这就是 BaseLib 把注册写在构造函数里的原因——**不要试图在 `Initialize()` 里手工注册**。
3. **`affects_gameplay` 会影响 BaseLib 给你开的功能**。写成 `false` 时 `CanModifyGameplay` 不会置位，`CardModifier` 的存档注册（`CardModifier.RegisterSave()`）不会执行。
4. **Id 前缀看命名空间第一段**，不是程序集名。`namespace Foo.Bar` → 前缀 `FOO-`。想固定 Id 就用 `[CustomID("...")]`。
5. **`LangVersion=14` 不可降级**：`field` 关键字（`BaseLibMain.cs:29`）与 `extension(ModelDb)` 块（`ModelDbExtensions.cs:9`）都依赖它。
6. **`Private=false` 不能改成 `true`**：`0Harmony` / `sts2` 必须由游戏加载，复制一份到 mod 目录会造成两份 Harmony/两份游戏类型，几乎必崩。
7. **`Potions` / `Relics` / `Cards` 池内容不要 override `GenerateAll*`**：保留 `[]` 才能让 `ModHelper.ConcatModelsFromMods` 自动注入；一旦 override 成硬编码列表，标了 `[Pool]` 的内容就**不会**进池。
8. **`ConstructedCardModel` 的 `Canonical*` 是 `sealed`**：想加变量只能用 `With*`，override 会编译失败。
9. **本体 `CalculatedBlockVar`/`CalculatedDamageVar` 全卡只能有一个**（`ConstructedCardModel` 会显式抛异常）；要多个就用品名重载走 `CustomCalculated*Var`。
10. **`TryPatchAll` 吞异常**：patch 失败只写日志（`Patch {FullName} failed`），不会崩游戏也不会提示用户——调试时务必看日志里 `Applied N patches successfully, M failed`。
11. **`.pck` 不导出就缺资源**：不设 `GodotPath` 时 `GodotPublish` Target 被跳过，只拷 DLL；此时 `res://BaseLib/...` 全部加载失败。manifest 的 `has_pck: true` 必须与真实产物一致。

