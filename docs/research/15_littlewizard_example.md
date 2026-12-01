# 示例 Mod 解剖：LittleWizard（小巫师）

> 研究对象：`G:\DeepSeek Harness\STS2_ModMake\_reference\LittleWizard_src\`
> 规模：334 个文件（含代码 195 个 `.cs`，其中 `LittleWizardCode\` 下实际参与编译的类约 160 个）
> 技术栈：Godot 4.5.1 Mono + .NET 9 + BaseLib 3.4.8 + Harmony + Spine
> 作者：iouter, w_s_L, AOShiRo（`LittleWizard.csproj:11`、`LittleWizard.json:4`）
> 许可证：**代码 MIT，资源 All Rights Reserved**（`README.md:7-22`，`LittleWizard/`、`materials/`、`scenes/`、`shaders/` 四个目录不开放）
>
> 本文所有代码均为原样摘录（未改写），块前标注 `文件名:行号`。凡源码中无法确认的，标注 ⚠️ 未确认。

---

## 0. 阅读范围

| 类别 | 已读文件 |
| --- | --- |
| 工程根 | `LittleWizard.csproj`（296 行）、`LittleWizard.sln`、`LittleWizard.json`、`project.godot`、`export_presets.cfg`（141 行）、`nuget.config`、`.gitignore`、`.gitattributes`、`README.md`（91 行） |
| 模板/CI | `.config\dotnet-tools.json`、`.template.config\template.json`、`.github\workflows\build.yml`、`release.yml`、`release-manual.yml` |
| 主入口 | `LittleWizardCode\MainFile.cs` |
| 角色 | `LittleWizardCode\Character\LittleWizard.cs`、`LittleWizardCardPool.cs`、`LittleWizardRelicPool.cs`、`LittleWizardPotionPool.cs` |
| 卡牌基类 | `LittleWizardCode\Api\Cards\LittleWizardCard.cs` |
| 卡牌样例 | `Cards\Basic\StrikeLittleWizard.cs`、`StrikeFireLittleWizard.cs`、`ColorfulBalls.cs`、`Callback.cs`、`DefendLittleWizard.cs`；`Cards\Common\Extract.cs`、`Whim.cs`、`Fireball.cs`；`Cards\Uncommon\ElementBurst.cs`；`Cards\Others\PassOver.cs` |
| 能力 | `Api\Powers\LittleWizardPower.cs`、`BaseElement.cs`、`ElementHelper.cs`、`AfterElementReactPower.cs`、`BaseBannedPower.cs`、`BaseMoreElementGivenPower.cs`、`BaseMoreElementReceivedPower.cs`；`Powers\Elements\FireElement.cs`、`EarthElement.cs`、`Reacts\FireWaterReactor.cs`、`Powers\Cards\GatherElementsPower.cs`、`Powers\StunPower.cs` |
| 遗物/附魔 | `Api\Relics\LittleWizardRelics.cs`、`AfterElementReactRelics.cs`、`Relics\ElementalOre.cs`、`UndeadEssence.cs`、`Api\Enchantments\LittleWizardEnchantment.cs`、`Enchantments\FireEnchantment.cs` |
| 基础设施 | `Api\Actions\*.cs`、`Api\Animation\*.cs`、`Api\Audios\AudioHelper.cs`、`Api\Nodes\*.cs`、`Api\DynamicVars\*.cs`、`Api\Extensions\*.cs`、`Api\Interface\*.cs`、`Api\Patches\*.cs`、`Api\Utils.cs`、`Api\HoverTipsValue.cs`、`Api\VfxPaths.cs` |
| 资源 | `LittleWizard\scenes\LittleWizard\*.tscn`、`LittleWizard\animations\characters\LittleWizard_skel_data.tres`、`localization\{eng,jpn,kor,zhs}\*.json` |

**注**：任务书提到的 `Directory.Build.props` 与 `Sts2PathDiscovery.props` **在仓库里并不存在**（`.gitignore` 明确忽略 `Directory.Build.props`，README 要求用户手工创建）。见 §1.6。

---

## 1. 工程骨架

### 1.1 目录树（资源根 + 代码根）

工程根同时是 **Godot 项目根**（`project.godot` 所在）与 **csproj 目录**，所以 `res://` 与 MSBuild 相对路径重合。资源被拆成**两个根**（这是本项目最需要理解的一点）：

```text
LittleWizard_src\                          ← 工程根 = Godot 项目根 = csproj 目录
├─ LittleWizard.csproj                     ← Godot.NET.Sdk/4.5.1, net9.0
├─ LittleWizard.sln
├─ LittleWizard.json                       ← mod manifest（版本号为占位符）
├─ project.godot                           ← Godot 4.5 / C# / assembly_name
├─ export_presets.cfg                      ← 导出预设 BasicExport / Windows Desktop
├─ nuget.config                            ← globalPackagesFolder = packages
├─ icon.svg  README.md  .gitignore  .gitattributes
├─ .config\dotnet-tools.json               ← local tool: csharpier 1.2.6
├─ .github\workflows\                      ← build.yml / release.yml / release-manual.yml
├─ .template.config\template.json          ← `dotnet new` 模板元数据（残留）
│
├─ LittleWizardCode\                       ← ★ 代码根（唯一被 Compile 的目录）
│  ├─ MainFile.cs                          ← [ModInitializer] 入口
│  ├─ Api\                                 ← 自建基础设施（41 个文件）
│  │  ├─ Actions\        DrawCardsAction.cs, NetDrawCardsAction.cs
│  │  ├─ Animation\      AnimationHelper.cs, SNSpineAutoPlayer.cs, SNVfxSpine.cs
│  │  ├─ Audios\         AudioHelper.cs
│  │  ├─ Cards\          LittleWizardCard.cs
│  │  ├─ DynamicVars\    DiscardsVar.cs, RandomElementVar.cs, ThresholdVar.cs
│  │  ├─ Enchantments\   LittleWizardEnchantment.cs
│  │  ├─ Extensions\     CardTagExtensions.cs, DynamicVarSetExtension.cs, StringExtensions.cs
│  │  ├─ Interface\      IElementEnchantment.cs
│  │  ├─ Nodes\          ElementWheel.cs, SMegaLabel.cs, SNCardTrail.cs, … (11 个)
│  │  ├─ Patches\        ColorfulPhilosophersPatch.cs, DreadNameColorPatch.cs
│  │  ├─ Powers\         LittleWizardPower.cs, BaseElement.cs, ElementHelper.cs, …
│  │  ├─ Relics\         LittleWizardRelics.cs, AfterElementReactRelics.cs
│  │  ├─ HoverTipsValue.cs  Utils.cs  VfxPaths.cs
│  ├─ Cards\               ← Basic 7 / Common 22 / Uncommon 39 / Rare 28 / Others 4 = 100
│  ├─ Character\           ← 4 个文件（角色 + 三池）
│  ├─ Enchantments\        ← 3 个
│  ├─ Powers\              ← StunPower 1 + Cards 30 + Elements 3 + Elements\Reacts 3 = 37
│  └─ Relics\              ← 9 个
│
├─ LittleWizard\                           ← ★ Godot 资源根 A（res://LittleWizard/...）
│  ├─ animations\
│  │  ├─ characters\LittleWizard_skel_data.tres + LittleWizard\{.atlas,.skel,.png}
│  │  ├─ character_select\LittleWizard_select_skel_data.tres + LittleWizard\
│  │  ├─ merchant\LittleWizard_merchant_skel_data.tres + LittleWizard\
│  │  ├─ rest_site\LittleWizard_rest_site_skel_data.tres + LittleWizard\
│  │  └─ vfx\   vfx_erosion_ray / vfx_fire_ball / vfx_fire_element / vfx_fire_mo / vfx_hail
│  ├─ fonts\kreon_bold.ttf
│  ├─ images\atlases\{card,ui_atlas.sprites}\   + images\relics\tres\ (12 组 .tres)
│  ├─ localization\{eng,jpn,kor,zhs}\*.json
│  ├─ materials\{cards\frames, ui, vfx_*}\
│  ├─ scenes\LittleWizard\                  ← 13 个 .tscn（角色/商人/篝火/图标/能量/选人背景/card_trail/vfx）
│  ├─ shaders\ (hsv / vfx_grayscale_particle)
│  └─ themes\ (kreon_bold_shared.tres, canvas_item_material_additive_shared.tres)
│
└─ 顶层资源根 B（不在 LittleWizard\ 之内，但同样 res:// 前缀）
   ├─ materials\cards\frames\card_frame_purple_mat.tres
   ├─ materials\vfx\{bar,common,fire_impact}\*.tres
   ├─ scenes\LittleWizard\*.tscn             ← 与 LittleWizard\scenes\ 里同名文件的**第二份副本**
   ├─ scenes\vfx\{vfx_erosion_ray,vfx_fire_ball,vfx_fire_element,vfx_fire_mo,vfx_hail}.tscn
   ├─ scenes\vfx\{common,fire_impact}\*.tscn
   └─ shaders\{hsv.gdshader, vfx\bar, vfx\common}\
```

**两个资源根是被代码同时硬编码引用的**，不是历史残留：

- 代码里写 `res://LittleWizard/scenes/LittleWizard/...`（`LittleWizardCode\Character\LittleWizard.cs:54,64,67,70,73,98`）
- 代码里也写 `res://scenes/vfx/vfx_fire_burning.tscn`（`LittleWizardCode\Api\Nodes\SNFireBurningVfx.cs:7`）、`res://materials/vfx/bar/vfx_fire_bar.tres`（`LittleWizardCode\Powers\Elements\FireElement.cs:28-30`）

### 1.2 csproj 关键片段（原文）

**SDK 与基础属性**（`LittleWizard.csproj:1-14`）：

```xml
<Project Sdk="Godot.NET.Sdk/4.5.1">
    <PropertyGroup>
        <TargetFramework>net9.0</TargetFramework>
        <ImplicitUsings>true</ImplicitUsings>
        <Nullable>enable</Nullable>
        <!--Makes code analysis regarding null values stricter.-->
        <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
        <DefaultItemExcludes>packages/**</DefaultItemExcludes>
        <AppOutputBase>$(MSBuildProjectDirectory)\</AppOutputBase>
        <PathMap>$(AppOutputBase)=.\</PathMap>
        <Authors>iouter, w_s_L, AOShiRo</Authors>
        <PlatformTarget>AnyCPU</PlatformTarget>
        <Prefer32Bit>false</Prefer32Bit>
    </PropertyGroup>
```

**版本号铁律**（`LittleWizard.csproj:26`，注释原文）：

```xml
<!-- // NOTE: Megadot is version 4.5.1, and the game won't load your .pck if the Godot version used is newer. -->
```

即：**必须用 Godot 4.5.1 打包**，更高版本的 Godot 导出的 `.pck` 游戏不加载。

**三平台路径探测**（`LittleWizard.csproj:17-93`），Windows 段原文（`29-52`）：

```xml
<!-- Windows -->
<PropertyGroup Condition="'$(IsWindows)' == 'true'">
    <AutoSteamPath>$(registry:HKEY_CURRENT_USER\Software\Valve\Steam@SteamPath)\steamapps</AutoSteamPath>
    <SteamLibraryPath
        Condition="'$(SteamLibraryPath)' == '' and Exists('$(AutoSteamPath)/common/Slay the Spire 2')"
        >$(AutoSteamPath)
    </SteamLibraryPath>

    <GodotPath Condition="'$(GodotPath)' == ''"
        >C:/megadot/MegaDot_v4.5.1-stable_mono_win64.exe
    </GodotPath>
    <!-- If on Windows and Slay the Spire 2 is not installed in your default steam library, adjust the following.-->
    <SteamLibraryPath Condition="'$(SteamLibraryPath)' == ''"
        >C:/Program Files (x86)/Steam/steamapps
    </SteamLibraryPath>

    <!-- The below should not need to be changed. -->
    <Sts2Path Condition="'$(Sts2Path)' == ''"
        >$(SteamLibraryPath)/common/Slay the Spire 2</Sts2Path
    >
    <ModsPath Condition="'$(ModsPath)' == ''">$(Sts2Path)/mods/</ModsPath>
    <Sts2DataDir Condition="'$(Sts2DataDir)' == ''"
        >$(Sts2Path)/data_sts2_windows_x86_64
    </Sts2DataDir>
</PropertyGroup>
```

三个平台（Windows / Linux / macOS）各自定义 `GodotPath`、`SteamLibraryPath`、`Sts2Path`、`ModsPath`、`Sts2DataDir`，Linux 数据目录为 `data_sts2_linuxbsd_x86_64`，macOS 为 `SlayTheSpire2.app/Contents/Resources/data_sts2_macos_x86_64`（`69-71`、`90-92`）。

**NuGet 依赖**（`LittleWizard.csproj:101-110`）：

```xml
<ItemGroup>
    <PackageReference Include="Alchyr.Sts2.BaseLib" Version="3.4.8" PrivateAssets="All" />
    <PackageReference Include="Alchyr.Sts2.ModAnalyzers" Version="0.2.1" />
    <AdditionalFiles Include="LittleWizard/localization/**/*.json" />
    <PackageReference Include="Book.StS2.RefLib" Version="0.114.0-beta" />
    <PackageReference Include="CSharpier.MsBuild" Version="1.2.6">
        <PrivateAssets>all</PrivateAssets>
        <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
    </PackageReference>
</ItemGroup>
```

要点：
- `BaseLib` 用 `PrivateAssets="All"` —— **不把 BaseLib 打进自己的 dll 依赖链**，运行时靠 manifest 的 `dependencies` 让游戏先加载 BaseLib。
- `ModAnalyzers` 0.2.1 + `AdditionalFiles` 把本地化 json 喂给分析器（这就是 `STS001:Symbol missing localization` 的来源）。
- `Book.StS2.RefLib` 是**引用程序集**（compile-only），用于对着游戏 dll 编译但不复制。
- `CSharpier.MsBuild` 让**每次 build 自动格式化**。

**资源目录不参与编译**（`LittleWizard.csproj:112-128`）：

```xml
<ItemGroup>
    <Compile Remove="LittleWizard/**" />
    <Compile Remove="materials/**" />
    <Compile Remove="shaders/**" />
    <Compile Remove="images/**" />
    <EmbeddedResource Remove="LittleWizard/**" />
    <EmbeddedResource Remove="materials/**" />
    <EmbeddedResource Remove="shaders/**" />
    <EmbeddedResource Remove="images/**" />
</ItemGroup>

<ItemGroup>
    <None Include=".gitignore" />
    <None Include="LittleWizard.json" />
    <None Include="project.godot" />
    <None Include="LittleWizard/**" />
</ItemGroup>
```

这是 Godot 项目 + C# 混排的标准收尾：**资源目录既不编译也不嵌资源，只作为 `None` 存在**，否则 Godot 的 `.cs.uid`/`.tres` 会被 MSBuild 当源码扫。

**版本号 = git describe**（`LittleWizard.csproj:134-199`），核心原文：

```xml
<Target Name="GetGitVersion" BeforeTargets="GenerateVersionedManifest">
    <Exec
        Command="git describe --tags --long --match &quot;v*&quot; --always --dirty"
        ConsoleToMSBuild="true"
        StandardOutputImportance="high"
        IgnoreExitCode="true"
    >
        <Output TaskParameter="ConsoleOutput" PropertyName="GitDescribe" />
        <Output TaskParameter="ExitCode" PropertyName="GitExitCode" />
    </Exec>
```

后续用多条正则把 `git describe` 输出规范化：

```xml
<PropertyGroup Condition="'$(IsDirty)' != 'true' and '$(_IsCleanTag)' == 'true'">
    <RawVersion>$([System.Text.RegularExpressions.Regex]::Match('$(GitDescribe)', '$(_CleanPattern)').Groups[1].Value)</RawVersion>
</PropertyGroup>
```

干净 tag 时 `_CleanPattern` = `^(v[0-9]+\.[0-9]+\.[0-9]+)-0-g[a-f0-9]+$`（`161`），提取出 `v1.3.5`；脏工作区或非 tag 则保留完整 `v1.3.5-2-g123abcd`；非 SemVer 时把非法字符替换成 `-` 并前缀 `0.0.0-`（`177-180`）。最后：

```xml
<PropertyGroup>
    <Version>$(JsonVersion.TrimStart('v'))</Version>
    <FileVersion>$(Version)</FileVersion>
</PropertyGroup>
```

**manifest 版本注入**（`LittleWizard.csproj:201-255`）：内联 Roslyn 任务，把 json 里的 `"version": "VERSION_PLACEHOLDER"` 字符串替换掉：

```xml
<Target
    Name="GenerateVersionedManifest"
    BeforeTargets="BeforeBuild"
    DependsOnTargets="GetGitVersion"
>
    <PropertyGroup>
        <GeneratedJsonPath>$(OutputPath)LittleWizard.json</GeneratedJsonPath>
    </PropertyGroup>

    <GenerateJsonWithVersion
        SourceFile="LittleWizard.json"
        DestFile="$(GeneratedJsonPath)"
        NewVersion="$(JsonVersion)"
    />
</Target>
```

```xml
<UsingTask
    TaskName="GenerateJsonWithVersion"
    TaskFactory="RoslynCodeTaskFactory"
    AssemblyFile="$(MSBuildToolsPath)\Microsoft.Build.Tasks.Core.dll"
>
```

任务体（`230-253`）做的就是 `content.Replace("\"version\": \"VERSION_PLACEHOLDER\"", ...)`，**纯字符串替换，不是 JSON 解析**——所以源文件里那一行的空格/引号格式不能改。

**拷贝到 mods 目录**（`LittleWizard.csproj:257-271`）：

```xml
<Target Name="CopyToModsFolderOnBuild" AfterTargets="PostBuildEvent">
    <Message Text="Copying .dll and manifest to mods folder." Importance="high" />
    <Copy SourceFiles="$(TargetPath)" DestinationFolder="$(ModsPath)$(MSBuildProjectName)/" />

    <Copy
        SourceFiles="$(OutputPath)LittleWizard.json"
        DestinationFolder="$(ModsPath)$(MSBuildProjectName)/"
    />

    <Copy
        Condition="'$(Configuration)' != 'ExportRelease'"
        SourceFiles="$(TargetDir)$(TargetName).pdb"
        DestinationFolder="$(ModsPath)$(MSBuildProjectName)/"
    />
</Target>
```

即 **`dotnet build` 就已经部署**：dll + 生成后的 manifest（+ pdb，Release 配置除外）落到 `$(Sts2Path)/mods/LittleWizard/`。

**pck 只在 Publish 时生成**（`LittleWizard.csproj:273-284`）：

```xml
<Target
    Name="GodotPublish"
    AfterTargets="Publish"
    Condition="'$(GodotPath)' != '' and Exists('$(GodotPath)') and '$(IsInnerGodotExport)' != 'true'"
>
    <Message Text="Exporting Godot .pck to mods folder" Importance="high" />
    <Exec
        Command="&quot;$(GodotPath)&quot; --headless --no-csharp-build --export-pack &quot;BasicExport&quot; &quot;$(ModsPath)$(MSBuildProjectName)/$(MSBuildProjectName).pck&quot;"
        EnvironmentVariables="IsInnerGodotExport=true;MSBUILDDISABLENODEREUSE=1"
        ContinueOnError="WarnAndContinue"
    />
</Target>
```

配套的 `GodotPublishSkipped`（`286-295`）只是打一条“GodotPath 未配置，跳过 pck”的提示，保证没有 Godot 也能 build 成功。

### 1.3 manifest 字段实值（`LittleWizard.json:1-12`，原文）

```json
{
  "id": "LittleWizard",
  "name": "LittleWizard",
  "author": "iouter, w_s_L, AOShiRo",
  "description": "Add a new character",
  "version": "VERSION_PLACEHOLDER",
  "min_game_version": "0.111.1",
  "has_pck": true,
  "has_dll": true,
  "dependencies": [{ "id": "BaseLib", "min_version": "3.4.8" }],
  "affects_gameplay": true
}
```

| 字段 | 值 | 说明 |
| --- | --- | --- |
| `id` | `LittleWizard` | 同时是 `MainFile.ModId`、Logger 分类名、Harmony id、资源根目录名 |
| `name` | `LittleWizard` | 显示名（与 id 相同） |
| `author` | `iouter, w_s_L, AOShiRo` | 注意小写 `w_s_L`，与 `README` 的 `wsl114514` 不是同一个写法 ⚠️ |
| `description` | `Add a new character` | 极简 |
| `version` | `VERSION_PLACEHOLDER` | **构建时被 MSBuild 替换成 `v1.3.5` 这类带 v 的值** |
| `min_game_version` | `0.111.1` | 比编译用的 RefLib（0.114.0-beta）低 → 需要 §8 的兼容补丁 |
| `has_pck` / `has_dll` | `true` / `true` | 双产物 |
| `dependencies` | `[{ "id": "BaseLib", "min_version": "3.4.8" }]` | 与 csproj 的 `Alchyr.Sts2.BaseLib 3.4.8` 严格对齐 |
| `affects_gameplay` | `true` | 联机存档兼容性标记 |

### 1.4 `project.godot` 与 `export_presets.cfg`

`project.godot`（全文 19 行，关键段）：

```ini
config_version=5

[application]

config/name="LittleWizard"
config/features=PackedStringArray("4.5", "C#", "Mobile")
config/icon="res://icon.svg"

[dotnet]

project/assembly_name="LittleWizard"
```

注意 `config/features` 里有 `"Mobile"`，但 `export_presets.cfg` 只定义了 Windows 预设 —— 这是从模板继承来的残留，不影响 Mod 产物。

`export_presets.cfg` 有两个预设：

- `[preset.0] name="BasicExport"`，`platform="Windows Desktop"`，`runnable=true`，`export_filter="all_resources"`，`encrypt_pck=false`，`script_export_mode=2`（`1-19`）
- `[preset.1] name="Windows Desktop"`，`runnable=false`（`72-90`）

`GodotPublish` 调用的正是 `"BasicExport"`（`LittleWizard.csproj:280`）。因为 `export_filter="all_resources"`，**整个 `res://` 都会被塞进 pck**，包括源码目录里的 `.cs`（`dotnet/include_scripts_content=false`，`export_presets.cfg:68` — 不导出脚本内容，只导出资源）。

### 1.5 构建 / 部署链路

```text
dotnet restore                    →  packages/ （nuget.config 把 globalPackagesFolder 指到本地 packages）
dotnet build                      →  GetGitVersion → GenerateVersionedManifest（替换 version）
                                  →  Roslyn 编译（CSharpier 自动格式化）
                                  →  CopyToModsFolderOnBuild：dll + LittleWizard.json (+pdb) → mods/
dotnet publish -c ExportRelease   →  以上 + GodotPublish：godot --headless --export-pack BasicExport → mods/LittleWizard.pck
```

三者对应的“产物齐全”判定：`mods\LittleWizard\` 下应有 `LittleWizard.dll`、`LittleWizard.json`、`LittleWizard.pck`（`README.md:66-68` 有说明）。

`README.md:68` 写的是 “Use `dotnet release`”，但仓库里**没有名为 `release` 的自定义 target**（csproj 只有 `GetGitVersion` / `GenerateVersionedManifest` / `CopyToModsFolderOnBuild` / `GodotPublish` / `GodotPublishSkipped`），⚠️ 未确认，推测是 `dotnet publish -c ExportRelease` 的口误；`LittleWizard.sln` 定义了 `Debug` / `ExportDebug` / `ExportRelease` 三个配置（`LittleWizard.sln:8-12`）。

CI 完全外置，三个 workflow 都只有一行 `uses:`（`build.yml:11-13`、`release.yml:19-27`）：

```yaml
      - name: Build STS2 Mod
        uses: iouter/iouter_actions/sts2/build@master
        with:
          project-name: ${{ github.event.repository.name }}
```

发布时额外传 `workshop-item-id: 3747560296` 与 `STEAM_USERNAME` / `STEAM_CONFIG_VDF`（`release.yml:24-30`）—— **作者把 Steam 创意工坊发布也做成了 action**。

### 1.6 缺失/未提供的关键文件

| 文件 | 状态 | 影响 |
| --- | --- | --- |
| `Directory.Build.props` | **不存在**，`.gitignore:11` 明确忽略 | 必须在根目录手建并填 `GodotPath` / `SteamLibraryPath`，否则只能 build 不能部署（`README.md:49-59` 给了模板） |
| `Sts2PathDiscovery.props` | **不存在** | 本项目不需要它；路径探测逻辑直接写在 csproj 里（§1.2） |
| `packages/` | 不存在（被 ignore） | 需 `dotnet restore` |
| `bin/` / `obj/` / `publish/` | 不存在（被 ignore） | 正常 |
| Spine 插件 `bin/` | 不存在 | `README.md:44-47` 要求把 spine-godot-extension 4.2-4.5.1 的 `bin` 拷到工程根 |
| 全部图片/音频/`.skel` 二进制 | **未下载** | `images/` 下只剩 26 个 `.tres` 描述文件与图集定义；`.atlas` 里引用的 `.png`、`.skel`、`audios/` 均缺失 |

---

## 2. 角色是怎么做出来的

### 2.1 入口：`[ModInitializer]`

`LittleWizardCode\MainFile.cs:1-30`（全文）：

```csharp
using System.Reflection;
using Godot;
using Godot.Bridge;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using Logger = MegaCrit.Sts2.Core.Logging.Logger;

namespace LittleWizard.LittleWizardCode;

[ModInitializer(nameof(Initialize))]
public partial class MainFile : Node
{
    public const string ModId = "LittleWizard"; //At the moment, this is used only for the Logger and harmony names.

    public static Logger Logger { get; } = new(ModId, LogType.Generic);

    private static void InitializeTools()
    {
        var assembly = Assembly.GetExecutingAssembly();
        ScriptManagerBridge.LookupScriptsInAssembly(assembly);
    }

    public static void Initialize()
    {
        Harmony harmony = new(ModId);
        InitializeTools();
        harmony.PatchAll();
    }
}
```

四件事：
1. `ModId` 常量（`MainFile.cs:14`）—— 全项目所有资源路径都用它拼（`$"res://{MainFile.ModId}/..."`），改 id 只改这一处。
2. 静态 `Logger`（`16`）—— 用游戏 `Logger` 分类，日志进游戏日志文件。
3. `ScriptManagerBridge.LookupScriptsInAssembly(assembly)`（`21`）—— **必须**：C# 里的 `[GlobalClass]` / `partial class : Node` 要让 `.tscn` 能用，得先向 Godot 注册脚本类型。不调用则所有 `res://LittleWizardCode/.../*.cs` 的 `ExtResource` 在场景加载时报“脚本找不到”。
4. `harmony.PatchAll()`（`28`）—— 扫描本程序集所有 `[HarmonyPatch]`。

注意 `: Node` 是必须的（BaseLib 的 `[ModInitializer]` 要求宿主是 Node 类型）。

### 2.2 角色类完整源码

`LittleWizardCode\Character\LittleWizard.cs:1-101`（全文，原样）：

```csharp
using System.Diagnostics.CodeAnalysis;
using BaseLib.Abstracts;
using BaseLib.Patches.UI;
using Godot;
using LittleWizard.LittleWizardCode.Api.Extensions;
using LittleWizard.LittleWizardCode.Cards.Basic;
using LittleWizard.LittleWizardCode.Relics;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;

namespace LittleWizard.LittleWizardCode.Character;

[SuppressMessage("Localization", "STS001:Symbol missing localization")]
public class LittleWizard : PlaceholderCharacterModel
{
    public const string InnerName = "little_wizard";
    public static readonly Color CharacterColor = new("384A61");

    public override Color NameColor => CharacterColor;

    public static readonly Color MapDarwColor = new(1.0f, 0.8f, 0.0f);
    public override Color MapDrawingColor => MapDarwColor;

    public override CharacterGender Gender => CharacterGender.Feminine;
    public override int StartingHp => 76;

    public override CardPoolModel CardPool => ModelDb.CardPool<LittleWizardCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<LittleWizardRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<LittleWizardPotionPool>();
    public override RelicIconData CustomYummyCookie =>
        new(
            "little_wizard_cookie.png".BigRelicImagePath(),
            "little_wizard_cookie.tres".TresRelicImagePath(),
            "little_wizard_cookie_outline.tres".TresRelicImagePath()
        );

    public override IEnumerable<CardModel> StartingDeck =>
        [
            ModelDb.Card<StrikeLittleWizard>(),
            ModelDb.Card<StrikeFireLittleWizard>(),
            ModelDb.Card<StrikeWaterLittleWizard>(),
            ModelDb.Card<StrikeEarthLittleWizard>(),
            ModelDb.Card<ColorfulBalls>(),
            ModelDb.Card<DefendLittleWizard>(),
            ModelDb.Card<DefendLittleWizard>(),
            ModelDb.Card<DefendLittleWizard>(),
            ModelDb.Card<DefendLittleWizard>(),
            ModelDb.Card<Callback>(),
        ];

    public override IReadOnlyList<RelicModel> StartingRelics => [ModelDb.Relic<ElementalOre>()];

    public override string CustomEnergyCounterPath =>
        "res://LittleWizard/scenes/LittleWizard/LittleWizard_energy_counter.tscn";
    public override Color EnergyLabelOutlineColor => new(0x552262FF);

    public override string CustomAttackSfx => "res://";
    public override string CustomCastSfx => "res://";
    public override string CustomDeathSfx => "res://";

    /* public override string CustomTrailPath =>
         "res://LittleWizard/scenes/LittleWizard/card_trail_LittleWizard.tscn";*/
    public override string CustomVisualPath =>
        "res://LittleWizard/scenes/LittleWizard/LittleWizard.tscn";

    public override string CustomMerchantAnimPath =>
        "res://LittleWizard/scenes/LittleWizard/LittleWizard_merchant.tscn";

    public override string CustomRestSiteAnimPath =>
        "res://LittleWizard/scenes/LittleWizard/LittleWizard_rest_site.tscn";

    public override string CustomIconPath =>
        "res://LittleWizard/scenes/LittleWizard/LittleWizard_icon.tscn";

    public override string CustomIconTexturePath =>
        "res://LittleWizard/images/LittleWizard/character_icon_LittleWizard.png";

    public override string CustomIconOutlineTexturePath =>
        "res://LittleWizard/images/ui/top_panel/character_icon_LittleWizard_outline.png";

    public override string CustomCharacterSelectLockedIconPath =>
        "res://LittleWizard/images/LittleWizard/char_select_LittleWizard_locked.png";

    public override string CustomCharacterSelectIconPath =>
        "res://LittleWizard/images/LittleWizard/char_select_LittleWizard.png";
    public override string CustomArmPointingTexturePath =>
        "res://LittleWizard/images/LittleWizard/hands/multiplayer_hand_LittleWizard_point.png";

    public override string CustomArmRockTexturePath =>
        "res://LittleWizard/images/LittleWizard/hands/multiplayer_hand_LittleWizard_rock.png";

    public override string CustomArmPaperTexturePath =>
        "res://LittleWizard/images/LittleWizard/hands/multiplayer_hand_LittleWizard_paper.png";

    public override string CustomArmScissorsTexturePath =>
        "res://LittleWizard/images/LittleWizard/hands/multiplayer_hand_LittleWizard_scissors.png";
    public override string CustomCharacterSelectBg =>
        "res://LittleWizard/scenes/LittleWizard/LittleWizard_select_bg.tscn";
    public override string CustomMapMarkerPath =>
        "res://LittleWizard/images/packed/map/icons/map_marker_LittleWizard.png";
}
```

### 2.3 逐段解读

| 行 | 内容 | 作用 |
| --- | --- | --- |
| `:13` | `[SuppressMessage("Localization", "STS001:Symbol missing localization")]` | 压掉 ModAnalyzers 的“符号缺本地化”告警。因为角色类名 `LittleWizard` 会被推断出本地化 key `LITTLEWIZARD-LITTLE_WIZARD.*`，分析器无法确认（实际在 `localization\*\characters.json` 里） |
| `:14` | `: PlaceholderCharacterModel` | **BaseLib 提供的角色基类**。名字里的 “Placeholder” 指“非官方角色占位”，它替开发者完成：注册到 `ModelDb`、插入选人界面、解锁进度、卡池/遗物池/药水池绑定、默认立绘回退 |
| `:16` | `InnerName = "little_wizard"` | 内部名。**同时是 3 个池的 `Title` / `EnergyColorName`、以及本地化 key 的中间段**（`LITTLEWIZARD-LITTLE_WIZARD.*`）。改它要同步改 4 个 json |
| `:17,19` | `CharacterColor = new("384A61")` / `NameColor` | 名字颜色，取自立绘主色（深蓝灰）。`new("384A61")` 是 Godot 的 6 位 hex 构造 |
| `:21-22` | `MapDarwColor` / `MapDrawingColor` | 地图上画路线时的笔迹色。注意字段名拼写 **`MapDarwColor`（Darw 而非 Draw）**，是源码里的真实拼写错误，但它只是私有字段，不影响 API |
| `:24` | `Gender => Feminine` | 影响代词本地化 key（`pronounSubject`/`pronounObject` 等），见 §6 |
| `:25` | `StartingHp => 76` | 初始生命 |
| `:27-29` | 三个 Pool 属性 | 通过 `ModelDb.CardPool<T>()` 等**从模型数据库取已注册的池实例**（不是 `new`） |
| `:30-35` | `CustomYummyCookie` | 选人界面“角色饼干”图标（3 张：大图 / tres / outline tres），走 `StringExtensions` 的路径 helper |
| `:37-49` | `StartingDeck` | 10 张：1 打击 + 3 元素打击 + 缤纷彩球 + 4 防御 + 回拨。**用 `ModelDb.Card<T>()` 拿 canonical 实例**，不是 `new` |
| `:51` | `StartingRelics` | 1 个起始遗物 `ElementalOre` |
| `:53-55` | 自定义能量计数器 + 能量数字描边色 | `CustomEnergyCounterPath` 指向 `.tscn`；`EnergyLabelOutlineColor => new(0x552262FF)` 是 **ARGB** 写法（对比 `:17` 的 RGB 字符串） |
| `:57-59` | 三个 SFX 全设成 `"res://"` | **这是“禁用默认音效”的绕路写法**（见 §8.1） |
| `:61-62` | `CustomTrailPath` 被注释掉 | 卡牌拖尾功能做了资源（`card_trail_LittleWizard.tscn`）但**未启用** |
| `:63-64` | `CustomVisualPath` | 战斗中的 Spine 立绘场景 |
| `:66-70` | 商人 / 篝火场景 | 每个都需要单独一套 Spine 动画 |
| `:72-73` | `CustomIconPath` | 顶栏头像场景（是 `.tscn`，不是 png） |
| `:75-79` | 头像 png + 描边 png | 两套 |
| `:81-85` | 选人界面锁定/解锁图标 | 两套 |
| `:86-96` | 四种多人手势（石头/剪刀/布/指）| **联机模式必需**，缺了多人表情轮会露默认手 |
| `:97-98` | `CustomCharacterSelectBg` | 选人界面背景（整屏 Spine 动画） |
| `:99-100` | `CustomMapMarkerPath` | 地图上的角色标记 |

### 2.4 Spine 动画接入

角色不是一张静态图，而是 **Spine 骨骼动画**。链路是三层：

**第 1 层：`.tres` 骨架数据**（`LittleWizard\animations\characters\LittleWizard_skel_data.tres:1-8`）：

```ini
[gd_resource type="SpineSkeletonDataResource" load_steps=3 format=3 uid="uid://dg6y6ftx4fk20"]

[ext_resource type="SpineAtlasResource" uid="uid://cpkelruhiabm6" path="res://LittleWizard/animations/characters/LittleWizard/LittleWizard.atlas" id="1_22a3w"]
[ext_resource type="SpineSkeletonFileResource" uid="uid://bxonk3yobf7mr" path="res://LittleWizard/animations/characters/LittleWizard/LittleWizard.skel" id="2_lhv1h"]

[resource]
atlas_res = ExtResource("1_22a3w")
skeleton_file_res = ExtResource("2_lhv1h")
```

即 **`.atlas` + `.skel` 两个二进制 → 一个 `SpineSkeletonDataResource`**。四套动画各有一份 `_skel_data.tres`：`characters`、`character_select`、`merchant`、`rest_site`，同名但内容不同（`merchant` 的 atlas 有 2487 字节，`character_select` 只有 759 字节，说明选人界面那套骨骼极简）。

**第 2 层：`.tscn` 场景**（`LittleWizard\scenes\LittleWizard\LittleWizard.tscn:1-53` 关键段）：

```ini
[gd_scene load_steps=4 format=3 uid="uid://1sb3yjut1s62"]

[ext_resource type="SpineSkeletonDataResource" uid="uid://dg6y6ftx4fk20" path="res://LittleWizard/animations/characters/LittleWizard_skel_data.tres" id="1_7laj3"]
[ext_resource type="Script" uid="uid://r76yxryr850g" path="res://LittleWizardCode/Api/Nodes/SNCreatureVisuals.cs" id="1_ifk35"]
[ext_resource type="PackedScene" uid="uid://bgwa4cw8uquj1" path="res://scenes/LittleWizard/LittleWizard_Energy_A.tscn" id="3_ifk35"]

[node name="LittleWizard" type="Node2D"]
script = ExtResource("1_ifk35")
metadata/_edit_group_ = true

[node name="Visuals" type="SpineSprite" parent="."]
skeleton_data_res = ExtResource("1_7laj3")
preview_skin = "default"
preview_animation = "low_health_loop"
preview_frame = false
preview_time = 0.0
unique_name_in_owner = true
position = Vector2(-1.9999999, -13.999999)
scale = Vector2(0.32, 0.32)

[node name="SpineBoneNode" type="SpineBoneNode" parent="Visuals"]
bone_name = "WE"
show_behind_parent = true
position = Vector2(-48.552532, -385.51096)
rotation = -1.5463328
scale = Vector2(0.68670255, 0.68670255)

[node name="LittleWizardEnergyA" parent="Visuals/SpineBoneNode" instance=ExtResource("3_ifk35")]
scale = Vector2(2.45, 2.45)

[node name="Bounds" type="Control" parent="."]
unique_name_in_owner = true
layout_mode = 3
anchors_preset = 0
offset_left = -121.0
offset_top = -280.0
offset_right = 121.0
mouse_filter = 2

[node name="CenterPos" type="Marker2D" parent="."]
unique_name_in_owner = true
position = Vector2(13, -113)

[node name="IntentPos" type="Marker2D" parent="."]
unique_name_in_owner = true
position = Vector2(0, -317)

[node name="FormVfx" type="Control" parent="."]
unique_name_in_owner = true
layout_mode = 3
anchors_preset = 0
offset_right = 40.0
offset_bottom = 40.0
```

**这个场景有 4 个游戏引擎要求的契约节点**，缺一不可：

| 节点 | 类型 | 契约 |
| --- | --- | --- |
| 根节点 | `Node2D` + `SNCreatureVisuals` 脚本 | `NCreatureVisuals` 子类，战斗系统按类型找它 |
| `Bounds` | `Control`，`unique_name_in_owner` | 点击/受击包围盒（`mouse_filter = 2` 忽略鼠标） |
| `CenterPos` | `Marker2D`，`unique_name_in_owner` | 特效/飘字/受击的视觉中心 |
| `IntentPos` | `Marker2D`，`unique_name_in_owner` | 敌人意图图标锚点 |
| `FormVfx` | `Control`，`unique_name_in_owner` | 形态特效挂点 |

**“能量球挂骨骼”是这个小 mod 最巧的一手**：`SpineBoneNode`（`bone_name = "WE"`，即 Spine 里名为 WE 的挂点骨骼）下实例化了 `LittleWizard_Energy_A.tscn`，于是能量球跟着手部骨骼动。商家场景（`LittleWizard_merchant.tscn:19-27`）用了同一套技巧，只是 scale 不同（2.25 vs 2.45）。

**第 3 层：`.atlas` 文本**（如 `LittleWizard\animations\characters\LittleWizard\LittleWizard.atlas`，2478 字节）—— Spine 的图集描述，指向未下载的 png 切片。

### 2.5 角色选择界面

`CustomCharacterSelectBg` → `LittleWizard_select_bg.tscn`（177 行，`load_steps=4`）：

```ini
[ext_resource type="SpineSkeletonDataResource" uid="uid://c7q25rly7cd1t" path="res://LittleWizard/animations/character_select/LittleWizard_select_skel_data.tres" id="1_hym5c"]
[ext_resource type="Script" uid="uid://bsy0tym6hvq7t" path="res://LittleWizardCode/Api/Animation/SNSpineAutoPlayer.cs" id="2_6vr46"]

[node name="LittleWizardBg" type="Control"]
layout_mode = 3
anchors_preset = 8
anchor_left = 0.5
...
offset_left = -1280.0
offset_top = -600.0
offset_right = 1280.0
offset_bottom = 1200.0...
```

（`LittleWizard_select_bg.tscn:1-21`）

末尾挂自动播放器（`176-177`）：

```ini
[node name="NSpineAutoPlayer" type="Node" parent="SpineSprite"]
script = ExtResource("2_6vr46")
```

即：**整屏 2560×1200 的 `Control`，内嵌一个 `SpineSprite`，再用一个 `NSpineAutoPlayer` 子节点循环播放默认动画**。`SNSpineAutoPlayer` 在代码里是纯空壳（`Api\Animation\SNSpineAutoPlayer.cs:6-7`），作用只是让 `.tscn` 能引用“我自己的类型”而不是游戏内部类型（避免跨程序集脚本引用问题）。

选人界面的其余部分（角色格、锁、名字、描述、饼干图标）**全部由 BaseLib 的 `PlaceholderCharacterModel` 自动生成**，开发者只提供图片路径。

### 2.6 三个池

`LittleWizardCode\Character\LittleWizardCardPool.cs:1-24`（全文）：

```csharp
using BaseLib.Abstracts;
using Godot;

namespace LittleWizard.LittleWizardCode.Character;

public class LittleWizardCardPool : CustomCardPoolModel
{
    public override string Title => LittleWizard.InnerName;

    public override string BigEnergyIconPath =>
        "res://LittleWizard/images/ui/combat/LittleWizard_energy_icon.png";

    public override string TextEnergyIconPath =>
        "res://LittleWizard/images/ui/combat//text_LittleWizard_energy_icon.png";

    public override string CardFrameMaterialPath => "card_frame_purple";

    public override Color ShaderColor => new("384A61");
    public override float H => 0.75f;
    public override float S => 0.6f;
    public override float V => 1.0f;
    public override Color DeckEntryCardColor => new("4E437F");
    public override Color EnergyOutlineColor => new("4E437F");
    public override bool IsColorless => false;
}
```

要点：
- `Title` 直接复用 `LittleWizard.InnerName`（`little_wizard`）→ 本地化 key 由它拼。
- `CardFrameMaterialPath => "card_frame_purple"` —— **只给资源名字，不给路径**，BaseLib 去 `res://materials/cards/frames/{name}_mat.tres` 找（对应 `materials\cards\frames\card_frame_purple_mat.tres`）。⚠️ 具体查找规则未在源码中确认，属推断。
- `ShaderColor` + `H/S/V` 一起决定卡框染色（这里是“变暗的紫”）。`DeckEntryCardColor` / `EnergyOutlineColor` 是配套色。
- `:14` 的 `"combat//text_..."` 有**双斜杠拼写错误**，Godot 路径归一化后能跑，属小瑕疵。

`LittleWizardRelicPool.cs:1-11` 与 `LittleWizardPotionPool.cs:1-11`（全文）：只有 `EnergyColorName` + `LabOutlineColor` 两个 override，复用 `LittleWizard.InnerName` 与 `CharacterColor`。

⚠️ **注意：药水池是空壳**。全项目 grep `Potion` 只找到 pool 定义、`PotionReward`（`Powers\Cards\BrewPotionsPower.cs:18`）和 `PackedPotionImagePath` helper，**没有任何 `CustomPotionModel` 子类** —— 即“有池无药水”。

### 2.7 它比模板多做了什么

| 增量 | 证据 |
| --- | --- |
| **Spine 动画 4 套**（战斗 / 选人 / 商人 / 篝火），且能量球绑到手部骨骼 | `LittleWizard\animations\` 四个子目录；`LittleWizard.tscn:21-29` |
| **完全自定义能量计数器**（5 层轨道贴图 + 元素轮盘 + 自绘字体） | `LittleWizard_energy_counter.tscn`（240 行、`load_steps=20`、20 个 ext_resource）；`CustomEnergyCounterPath` |
| **元素轮盘 Hover UI**（6 个高亮区域各自的悬浮说明） | `Api\Nodes\ElementWheel.cs`；`LittleWizard_energy_counter.tscn:13-20` |
| **多人手势 4 张图** | `CustomArmPointing/Rock/Paper/ScissorsTexturePath`（`LittleWizard.cs:86-96`） |
| **角色饼干图标 3 件套** | `CustomYummyCookie`（`:30-35`）+ `images\relics\tres\little_wizard_cookie*.tres` |
| **地图标记 / 顶栏头像 / 描边** | `:75-79, 99-100` |
| **自定义卡框材质**（紫框 + HSV 染色） | `LittleWizardCardPool.cs:16-22` + `materials\cards\frames\card_frame_purple_mat.tres` |
| **自定义字体**（Kreon Bold，用于能量数字） | `LittleWizard\fonts\kreon_bold.ttf`、`themes\kreon_bold_shared.tres`；`LittleWizard_energy_counter.tscn:11,22-24` |
| **5 个自定义 VFX 场景 + 专属 shader** | `LittleWizard\animations\vfx\`、`scenes\vfx\`、`shaders\vfx\` |
| **修游戏内事件**（让“缤纷哲学家”事件把新卡池列进去） | `Api\Patches\ColorfulPhilosophersPatch.cs` |
| **为角色写专属事件对话**（Neow 等古人 259 条） | `localization\{eng,zhs}\ancients.json` |

---

## 3. 卡牌的做法

卡牌总数 100：Basic 7 / Common 22 / Uncommon 39 / Rare 28 / Others 4。

### 3.1 卡牌基类

`LittleWizardCode\Api\Cards\LittleWizardCard.cs:1-28`（全文）：

```csharp
using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using LittleWizard.LittleWizardCode.Character;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace LittleWizard.LittleWizardCode.Api.Cards;

[Pool(typeof(LittleWizardCardPool))]
public abstract class LittleWizardCard(
    int baseCost,
    CardType type,
    CardRarity rarity,
    TargetType target,
    bool showInCardLibrary = true,
    bool autoAdd = true
) : CustomCardModel(baseCost, type, rarity, target, showInCardLibrary, autoAdd)
{
    public override string? CustomPortraitPath =>
        $"res://{MainFile.ModId}/images/card_portraits/{Id.Entry.RemovePrefix().ToLowerInvariant()}.png";

    /* public override Task BeforeCardPlayed(CardPlay cardPlay)
     {
         if (cardPlay.Card.Type == CardType.Attack)
             AudioHelper.PlayOnAttack(cardPlay.Card);
         return base.BeforeCardPlayed(cardPlay);
     }*/
}
```

三个设计点：
1. **`[Pool(typeof(LittleWizardCardPool))]` 打在抽象基类上** → 所有子类自动归入本角色卡池，子类里一句都不用写。
2. **`CustomCardModel` 的构造参数被提升为基类主构造参数** → 子类写法极短：`class X() : LittleWizardCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)`。
3. **立绘路径自动推导**：`Id.Entry.RemovePrefix().ToLowerInvariant()` → `StrikeFireLittleWizard` → `strikefirelittlewizard`（注意**没有下划线**，`ToLowerInvariant` 不会插 `_`），所以图片文件名必须是 `strikefirelittlewizard.png`，与本地化 key 的 `STRIKE_FIRE_LITTLE_WIZARD` **不是同一套规则**（见 §8.5）。

`:22-27` 被注释掉的 `BeforeCardPlayed` 是“每次攻击牌打出前播音效”的钩子 —— 因为音频资源没做，整段废弃。

### 3.2 样例 A：最简普通攻击卡（无自定义）

`LittleWizardCode\Cards\Basic\StrikeLittleWizard.cs:1-25`（全文）：

```csharp
using BaseLib.Utils;
using LittleWizard.LittleWizardCode.Api.Cards;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace LittleWizard.LittleWizardCode.Cards.Basic;

public class StrikeLittleWizard()
    : LittleWizardCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await CommonActions.CardAttack(this, play).Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
    }
}
```

逐行：
- `:10-11` 构造：`1` 费、Attack、Basic、单体敌人。
- `:13` `CanonicalTags` — 打上 `CardTag.Strike` 让“打击”相关遗物/事件能识别。返回 `HashSet<CardTag>`，用集合表达式。
- `:14` `CanonicalVars` — 唯一数值 `DamageVar(6, ValueProp.Move)`。`ValueProp.Move` 表示这是“位移/攻击”类伤害（影响格挡、荆棘、反伤判定）。
- `:16-19` `OnPlay` — 全部逻辑就一句 `CommonActions.CardAttack(this, play).Execute(choiceContext)`。这是 BaseLib 的**链式动作构造器**：`CardAttack` 返回 action，可 `.WithHitFx(...)`、`.WithSound(...)`，最后 `.Execute`。
- `:21-24` `OnUpgrade` — 升级只改数值，用 `DynamicVars.Damage.UpgradeValueBy(3m)`（`6 → 9`）。`3m` 是 `decimal` 字面量，因为 var 底层是 `decimal`。

### 3.3 样例 B：带元素与自定义 VFX 的攻击卡

`LittleWizardCode\Cards\Basic\StrikeFireLittleWizard.cs:1-38`（全文）：

```csharp
using BaseLib.Utils;
using LittleWizard.LittleWizardCode.Api;
using LittleWizard.LittleWizardCode.Api.Cards;
using LittleWizard.LittleWizardCode.Api.Extensions;
using LittleWizard.LittleWizardCode.Powers.Elements;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace LittleWizard.LittleWizardCode.Cards.Basic;

public class StrikeFireLittleWizard()
    : LittleWizardCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags =>
        [CardTag.Strike, CardTagExtensions.LittleWizardElement];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(6, ValueProp.Move), new PowerVar<FireElement>(1)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipsValue.Fire];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await CommonActions
            .CardAttack(this, play)
            .WithHitFx(VfxPaths.FireElement)
            .Execute(choiceContext);
        await CommonActions.Apply<FireElement>(choiceContext, this, play);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
    }
}
```

相比样例 A，多了 4 样东西，每一样都是**可直接照抄的范式**：

| 行 | 增量 | 说明 |
| --- | --- | --- |
| `:17-18` | 双 Tag（含自定义 Tag） | `CardTagExtensions.LittleWizardElement` 是 `[CustomEnum]` 注入的自定义标签（§5） |
| `:20-21` | `PowerVar<FireElement>(1)` | **直接用能力类型做数值变量**，自动绑定能力图标与本地化 key `{FireElement:diff()}`，不需要自己定义 DynamicVar |
| `:23` | `ExtraHoverTips => [HoverTipsValue.Fire]` | 卡面额外悬浮说明，指向能力的 tooltip |
| `:27-30` | `.WithHitFx(VfxPaths.FireElement)` | 命中特效。`VfxPaths.FireElement = "vfx/vfx_fire_element"`（`Api\VfxPaths.cs:5`）是**相对路径**，由框架补前缀 |
| `:31` | `CommonActions.Apply<FireElement>(choiceContext, this, play)` | **从卡上的 `PowerVar<T>` 自动取层数**并施加到 play.Target —— 所以 OnPlay 里没有硬编码 `1` |

`:34-37` 升级只加伤害不加元素层数（与 `ColorfulBalls` 不同）。

### 3.4 样例 C：自定义 DynamicVar（`RandomElementVar`）

**自定义 var 定义**（`LittleWizardCode\Api\DynamicVars\RandomElementVar.cs:1-8` 全文）：

```csharp
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace LittleWizard.LittleWizardCode.Api.DynamicVars;

public class RandomElementVar(decimal baseValue) : DynamicVar(DefaultName, baseValue)
{
    public const string DefaultName = "RandomElement";
}
```

**这就是自定义 DynamicVar 的全部成本**：一个 `const string` 名字 + 一个主构造转发。名字 `"RandomElement"` 直接对应本地化占位符 `{RandomElement:diff()}`。

同目录另外两个：`ThresholdVar`（`"Threshold"`，`ThresholdVar.cs:7`）、`DiscardsVar`（`"Discards"`，`DiscardsVar.cs:7`），结构完全一样。

**强类型访问器**（`LittleWizardCode\Api\Extensions\DynamicVarSetExtension.cs:1-22` 全文）：

```csharp
using LittleWizard.LittleWizardCode.Api.DynamicVars;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace LittleWizard.LittleWizardCode.Api.Extensions;

public static class DynamicVarSetExtension
{
    public static RandomElementVar RandomElement(this DynamicVarSet varSet)
    {
        return (RandomElementVar)varSet[RandomElementVar.DefaultName];
    }

    public static DiscardsVar Discards(this DynamicVarSet varSet)
    {
        return (DiscardsVar)varSet[DiscardsVar.DefaultName];
    }

    public static ThresholdVar Threshold(this DynamicVarSet varSet)
    {
        return (ThresholdVar)varSet[ThresholdVar.DefaultName];
    }
}
```

有了它就能写 `DynamicVars.RandomElement().UpgradeValueBy(1m)`，而不是 `((RandomElementVar)DynamicVars["RandomElement"])`。

**使用方 1：`ColorfulBalls`**（`LittleWizardCode\Cards\Basic\ColorfulBalls.cs:1-41` 全文）：

```csharp
using BaseLib.Utils;
using LittleWizard.LittleWizardCode.Api.Animation;
using LittleWizard.LittleWizardCode.Api.Cards;
using LittleWizard.LittleWizardCode.Api.DynamicVars;
using LittleWizard.LittleWizardCode.Api.Extensions;
using LittleWizard.LittleWizardCode.Api.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace LittleWizard.LittleWizardCode.Cards.Basic;

public sealed class ColorfulBalls()
    : LittleWizardCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTagExtensions.LittleWizardElement];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(6, ValueProp.Move), new RandomElementVar(3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await CommonActions.CardAttack(this, play).Execute(choiceContext);
        await ElementHelper.RandomElement(
            choiceContext,
            play.Target,
            DynamicVars.RandomElement().BaseValue,
            Owner.Creature,
            this
        );
        await AnimationHelper.TriggerCastAnimationOwner(this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1m);
        DynamicVars.RandomElement().UpgradeValueBy(1m);
    }
}
```

注意 `:29` 用的是 **`.BaseValue` 而不是 `.IntValue`** —— 因为要传给 `decimal amount` 参数；升级时数值改的是 `BaseValue`，卡面显示才正确。

**使用方 2：`Extract`**（`LittleWizardCode\Cards\Common\Extract.cs:1-36` 全文）：

```csharp
using BaseLib.Utils;
using LittleWizard.LittleWizardCode.Api.Cards;
using LittleWizard.LittleWizardCode.Api.DynamicVars;
using LittleWizard.LittleWizardCode.Api.Extensions;
using LittleWizard.LittleWizardCode.Api.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace LittleWizard.LittleWizardCode.Cards.Common;

public class Extract() : LittleWizardCard(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new RandomElementVar(2), new CardsVar(1)];

    public override IEnumerable<CardTag> Tags => [CardTagExtensions.LittleWizardElement];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await ElementHelper.RandomElement(
            choiceContext,
            cardPlay.Target!,
            DynamicVars.RandomElement().BaseValue,
            Owner.Creature,
            this
        );
        await CommonActions.Draw(this, choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.RandomElement().UpgradeValueBy(1);
        DynamicVars.Cards.UpgradeValueBy(1);
    }
}
```

**这里有个容易踩的细节**：`Extract` 用的是 `public override IEnumerable<CardTag> Tags`（运行时可变集合，`:17`），而其他卡用 `protected override HashSet<CardTag> CanonicalTags`（canonical 集合）。两者语义不同 —— `CanonicalTags` 是“这张卡天生算什么”，`Tags` 是“当前实际标签”（可被附魔/效果动态改）。同一个元素标签，两种写法并存 ⚠️ 作者意图未在代码中注释。

### 3.5 样例 D：多变量计算卡（`CalculatedVar` + `StringVar`）

`LittleWizardCode\Cards\Uncommon\ElementBurst.cs:1-73`（全文）：

```csharp
using LittleWizard.LittleWizardCode.Api.Animation;
using LittleWizard.LittleWizardCode.Api.Cards;
using LittleWizard.LittleWizardCode.Api.DynamicVars;
using LittleWizard.LittleWizardCode.Api.Extensions;
using LittleWizard.LittleWizardCode.Api.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace LittleWizard.LittleWizardCode.Cards.Uncommon;

public class ElementBurst()
    : LittleWizardCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    private const string AnyElement = "AnyElement";
    private const string ElementName = "ElementName";
    protected override HashSet<CardTag> CanonicalTags => [CardTagExtensions.LittleWizardElement];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new CalculationBaseVar(4),
            new CalculationExtraVar(3),
            new ThresholdVar(8),
            new CalculatedVar(AnyElement).WithMultiplier(
                (card, target) =>
                {
                    var stringVar = (StringVar)card.DynamicVars[ElementName];
                    if (target == null)
                    {
                        stringVar.StringValue = "???";
                        return 0;
                    }

                    var element = ElementHelper.GetElement(target);
                    if (element == null)
                    {
                        stringVar.StringValue = "???";
                        return 0;
                    }
                    stringVar.StringValue = element.Title.GetRawText();
                    var threshold = card.DynamicVars.Threshold().BaseValue;
                    return Math.Floor(element.Amount / threshold);
                }
            ),
            new StringVar(ElementName, "???"),
        ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var element = ElementHelper.GetElement(cardPlay.Target!);
        if (element == null)
        {
            ((StringVar)DynamicVars[ElementName]).StringValue = "";
            return;
        }
        await PowerCmd.Apply(
            choiceContext,
            element,
            cardPlay.Target!,
            ((CalculatedVar)DynamicVars[AnyElement]).Calculate(cardPlay.Target),
            Owner.Creature,
            this
        );
        await AnimationHelper.TriggerCastAnimationOwner(this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(1);
        DynamicVars.CalculationExtra.UpgradeValueBy(1);
    }
}
```

这是**最值得学的一张卡**，因为它展示了自定义机制的完整闭环：

1. `:22-24` 用官方三件套 `CalculationBaseVar` / `CalculationExtraVar` / `CalculatedVar` 构造“基础值 + 每单位额外值 × 计算值”的模式。
2. `:25-45` `WithMultiplier((card, target) => ...)` **在 lambda 里读写另一个 var**（`StringVar`），把“目标身上有几层元素”变成卡面文字与伤害。
3. `:46` `StringVar(ElementName, "???")` 在目标没有元素时显示 `???`。
4. `:57-64` `PowerCmd.Apply` **直接传一个已存在的 power 实例 `element`**（不是泛型 `Apply<T>`）—— 因为要把“目标身上那种元素”原样加倍，而不是施加某种指定元素。
5. `:61` `.Calculate(cardPlay.Target)` 是 `CalculatedVar` 的求值入口，**传 target 才能在打牌时算出正确数值**（卡面预览用 `null`）。

对应本地化串里有 `{CalculatedAnyElement:diff()}` 与 `{ElementName}`（`localization\zhs\cards.json` 中 `LITTLEWIZARD-ELEMENT_BURST.*`）。

### 3.6 样例 E：带弃牌变量的 `Whim`（对照）

`LittleWizardCode\Cards\Common\Whim.cs:12-37` 关键段：

```csharp
public class Whim() : LittleWizardCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DiscardsVar(1), new CardsVar(4)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var card = await CommonActions.SelectSingleCard(
            this,
            CardSelectorPrefs.DiscardSelectionPrompt,
            choiceContext,
            PileType.Hand
        );
        if (card != null)
            await CardCmd.DiscardAndDraw(choiceContext, [card], DynamicVars.Cards.IntValue);
        else
            await CommonActions.Draw(this, choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(1);
    }
}
```

注意 `DiscardsVar(1)` **声明了却没被读取** —— 只用于卡面文字（`{Discards}`），逻辑里写死“弃 1 张”。这是常见的“变量只为文案服务”的用法。

### 3.7 特殊池卡（Token / Event）

`LittleWizardCode\Cards\Others\PassOver.cs:11-13`：

```csharp
[Pool(typeof(TokenCardPool))]
public class PassOver() : CustomCardModel(0, CardType.Skill, CardRarity.Token, TargetType.Self)
```

`LittleWizardCode\Cards\Others\ManagerMaster.cs:14`：`[Pool(typeof(EventCardPool))]`。

即：**派生牌/事件牌不继承 `LittleWizardCard`，而是直接继承 `CustomCardModel` 并显式指定别的池**，否则会污染角色卡池。`PassOver` 的立绘路径也不再走自动推导，而是硬编码 `.../pass_over.png`（`:14-15`）。

---

## 4. 能力（Power）的做法

### 4.1 能力基类：`LittleWizardPower`

`LittleWizardCode\Api\Powers\LittleWizardPower.cs:1-43`（全文）：

```csharp
using BaseLib.Abstracts;
using BaseLib.Extensions;
using LittleWizard.LittleWizardCode.Api.Audios;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;

namespace LittleWizard.LittleWizardCode.Api.Powers;

public abstract class LittleWizardPower : CustomPowerModel
{
    protected virtual string GetBaseName() => Id.Entry.RemovePrefix().ToLowerInvariant();

    public override string CustomPackedIconPath =>
        $"res://{MainFile.ModId}/images/powers/{GetBaseName()}.png";

    public override string CustomBigIconPath =>
        $"res://{MainFile.ModId}/images/powers/{GetBaseName()}.png";

    protected virtual bool HasCustomAudio => false;

    protected virtual string CustomAudioName => $"{GetBaseName()}.wav";

    private string CustomAudioPath => $"res://{MainFile.ModId}/audios/powers/{CustomAudioName}";

    public override async Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        if (applier is { Side: CombatSide.Player })
        {
            PlaySound();
        }
        await base.AfterApplied(applier, cardSource);
    }

    protected void PlaySound()
    {
        if (!HasCustomAudio)
        {
            return;
        }
        AudioHelper.PlaySound(CustomAudioPath);
    }
}
```

设计要点：
- **图标路径由类名自动推导**：`FireElement` → `fireelement.png`（`ToLowerInvariant` 无下划线），**与本地化 key 的 `FIRE_ELEMENT` 不同规则**（§8.5）。
- 小图标和大图标**指向同一个 png**（`:14-18`）—— 省一张图，靠 UI 缩放。
- 音效是 opt-in：`HasCustomAudio` 默认 `false`，子类 `override` 才播；`AfterApplied` 里还判断 `applier.Side == CombatSide.Player`，避免敌人身上挂能力时也响。
- `audios/powers/` 目录在资源里**不存在**（音频未下载，也没有该目录）。

### 4.2 完整例子：`FireElement`（燃烧 debuff）

`LittleWizardCode\Powers\Elements\FireElement.cs:1-86`（全文）：

```csharp
using BaseLib.Cards.Variables;
using BaseLib.Hooks;
using Godot;
using LittleWizard.LittleWizardCode.Api;
using LittleWizard.LittleWizardCode.Api.Powers;
using LittleWizard.LittleWizardCode.Powers.Cards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace LittleWizard.LittleWizardCode.Powers.Elements;

public class FireElement : BaseElement
{
    private const string FireDamage = "FireDamage";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new(FireDamage + "Base", 0),
            new(FireDamage + "Extra", 1),
            new CustomCalculatedVar(FireDamage).WithMultiplier((power, _) => GetDamage(power)),
        ];

    private static readonly Material? FireBarMaterial = GD.Load<Material>(
        "res://materials/vfx/bar/vfx_fire_bar.tres"
    );

    public override async Task AfterSideTurnStart(
        CombatSide side,
        IReadOnlyList<Creature> creatures,
        ICombatState combatState
    )
    {
        if (side != Owner.Side)
            return;
        PlaySound();

        var damage = GetDamage(this);

        if (damage > 0)
        {
            VfxCmd.PlayOnCreatureCenter(Owner, VfxPaths.FireElement);
            await CreatureCmd.Damage(
                new ThrowingPlayerChoiceContext(),
                Owner,
                damage,
                ValueProp.Unblockable | ValueProp.Unpowered,
                null,
                null
            );
        }

        if (!Owner.IsAlive)
            await Cmd.CustomScaledWait(0.1f, 0.25f);
    }

    public override IEnumerable<HealthBarForecastSegment> GetHealthBarForecastSegments(
        HealthBarForecastContext context
    )
    {
        var damage = GetDamage(this);
        if (damage <= 0)
            yield break;
        yield return new HealthBarForecastSegment(
            amount: damage,
            color: new Color("ECAB1C"),
            direction: HealthBarForecastDirection.FromRight,
            order: 10,
            overlayMaterial: FireBarMaterial
        );
    }

    private static int GetDamage(PowerModel powerModel)
    {
        var playerCreatures = powerModel.Owner.CombatState?.PlayerCreatures;
        var hasSkyfire =
            playerCreatures != null
            && playerCreatures.Any(creature => creature.HasPower<SkyfirePower>());
        var amount = hasSkyfire ? powerModel.Amount * 2 : powerModel.Amount;
        return amount == 1 ? 1 : amount / 2;
    }
}
```

逐段解释：

| 行 | 内容 | 作用 |
| --- | --- | --- |
| `:17` | `: BaseElement` | 元素类共享抽象基类（§4.3） |
| `:21-26` | 三个 var：`FireDamageBase=0` / `FireDamageExtra=1` / `CustomCalculatedVar("FireDamage")` | 这是 **BaseLib 的 `CustomCalculatedVar`**：名字 `FireDamage` 直接对应文案 `{FireDamage}`，值由 `WithMultiplier` 给出的 lambda 算。即“卡面上显示 3 点”和“实际造成 3 点”用**同一份逻辑**，不可能对不上 |
| `:28-30` | `static readonly Material FireBarMaterial = GD.Load<Material>("res://materials/vfx/bar/vfx_fire_bar.tres")` | 血条预测条的自定义材质。**静态字段 + GD.Load** = 整个进程只加载一次 |
| `:32-59` | `AfterSideTurnStart` | 每回合开始：先 `PlaySound()`，再算伤害，`>0` 才播 VFX + 扣血。伤害用 `ValueProp.Unblockable \| ValueProp.Unpowered`（**无视格挡、不吃力量加成**），这是 DoT 的标准写法 |
| `:42` | `var damage = GetDamage(this)` | 注意 **power 自己作为参数**传给静态方法，方法内部读 `powerModel.Amount` |
| `:46` | `VfxCmd.PlayOnCreatureCenter(Owner, VfxPaths.FireElement)` | 视觉中心播特效 |
| `:57-58` | `if (!Owner.IsAlive) await Cmd.CustomScaledWait(0.1f, 0.25f);` | **烧死人后等一下**，让死亡动画播完再继续 —— 这是“别在死亡瞬间结束回合”的经验 |
| `:61-75` | `GetHealthBarForecastSegments` | 往血条上叠“下一回合会掉多少”的预测条，`direction: FromRight`、`order: 10` 决定叠放顺序，颜色 `#ECAB1C`（橙） |
| `:77-85` | `GetDamage` | 核心公式：有 `SkyfirePower` 则层数 ×2；**`amount == 1 ? 1 : amount / 2`** —— 1 层烧 1 点，2 层烧 1 点，3 层烧 1 点，4 层烧 2 点。注意这里**没有取整问题**（整数除法），但边界特意单列 1 |

对应本地化（`localization\eng\powers.json:2,6`）：

```json
"LITTLEWIZARD-FIRE_ELEMENT.description": "At the begining of the turn, deal [blue]1[/blue] damage per [blue]2[/blue] [img height=25]res://LittleWizard/images/powers/fire_element.png[/img] to the affected creatures.",
"LITTLEWIZARD-FIRE_ELEMENT.smartDescription": "At the start of turn, take [blue]{FireDamage}[/blue] damage.",
```

`description` 是写死的通用文案（带内联图片 `[img]`），`smartDescription` 才是用 `{FireDamage}` 的动态文案。**一个能力可以有多套描述**，游戏按上下文选。

### 4.3 元素共享基类与“元素反应”

`LittleWizardCode\Api\Powers\BaseElement.cs:11-77` 关键段：

```csharp
public abstract class BaseElement : LittleWizardPower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override bool HasCustomAudio => true;

    public override async Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext,
        PowerModel power,
        decimal amount,
        Creature? applier,
        CardModel? cardSource
    )
    {
        if (power.Owner != Owner || power is not BaseElement)
        {
            return;
        }

        var fire = Owner.GetPower<FireElement>();
        var water = Owner.GetPower<WaterElement>();
        var earth = Owner.GetPower<EarthElement>();

        if (fire != null && water != null)
        {
            var amountReactor = fire.Amount + water.Amount;
            await PowerCmd.Remove(fire);
            await PowerCmd.Remove(water);
            await PowerCmd.Apply<FireWaterReactor>(
                choiceContext,
                Owner,
                amountReactor,
                applier,
                null
            );
            return;
        }
        ...
```

机制：**任意两种元素同时存在于一个生物身上 → 立刻互相抵消并合成一个“反应”debuff**（`FireWaterReactor` / `FireEarthReactor` / `WaterEarthReactor`）。三元素共 6 种组合，代码只写了 3 对（火水/火土/水土），顺序检查、先命中先生效。

反应体本身也是一个 Power。`LittleWizardCode\Powers\Elements\Reacts\FireWaterReactor.cs:17-48`：

```csharp
public class FireWaterReactor : LittleWizardPower
{
    private const string ElementThreshold = "ElementThreshold";

    public override LocString Description
    {
        get
        {
            var description = base.Description;
            description.Add(ElementThreshold, ElementHelper.GetElementThreshold());
            return description;
        }
    }

    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath =>
        "res://LittleWizard/images/powers/fire_and_water_element_reactor_power.png";
    public override string CustomBigIconPath =>
        "res://LittleWizard/images/powers/big/fire_and_water_element_reactor_power.png";

    private const string FireWater = "FireWater";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new(FireWater + "Base", 0),
            new(FireWater + "Extra", 1),
            new CustomCalculatedVar(FireWater).WithMultiplier(
                (power, _) => power.CalculateElementAmount()
            ),
        ];
```

**`override LocString Description` 里动态 `.Add(key, value)` 是“文案里有运行时才能算出的数字”的标准解法** —— 因为多人模式下阈值 = `基础阈值 × 玩家人数`，静态 json 写不出来。

### 4.4 一个更简单的对照：`GatherElementsPower`

`LittleWizardCode\Powers\Cards\GatherElementsPower.cs:14-43`（全文）：

```csharp
public class GatherElementsPower : LittleWizardPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task BeforeHandDraw(
        Player player,
        PlayerChoiceContext choiceContext,
        ICombatState combatState
    )
    {
        if (player != Owner.Player)
            return;

        var cards = CardFactory
            .GetDistinctForCombat(
                player,
                ModelDb
                    .CardPool<LittleWizardCardPool>()
                    .GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint)
                    .Where(ElementHelper.IsElementCard),
                Amount,
                player.RunState.Rng.CombatCardSelection
            )
            .ToList();

        foreach (var card in cards)
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, Owner.Player);
    }
}
```

这是**“从本角色卡池随机抽 N 张带某标签的牌塞手牌”**的完整范式：
- `GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint)` —— **必须传解锁状态与多人约束**，否则会把未解锁卡/多人禁用卡抽出来 → 联机不同步。
- `CardFactory.GetDistinctForCombat(..., Amount, player.RunState.Rng.CombatCardSelection)` —— 用战斗卡池的 RNG 流（保证联机一致），并去重。
- `CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, Owner.Player)` —— 加“生成牌”而不是普通加牌。

---

## 5. 自定义机制：`Api\` 里自建的基础设施

`Api\` 共 41 个文件，按用途分 8 类。**这一节是“我们做自己的 Mod 时最该抄的部分”**。

### 5.1 类型基类（4 个）

| 文件 | 定义 | 作用 |
| --- | --- | --- |
| `Api\Cards\LittleWizardCard.cs:9-17` | `[Pool(typeof(LittleWizardCardPool))] abstract class LittleWizardCard : CustomCardModel` | 卡牌基类；把构造参数提升、自动推导立绘路径、自动归池 |
| `Api\Powers\LittleWizardPower.cs:10` | `abstract class LittleWizardPower : CustomPowerModel` | 能力基类；自动推导图标路径 + opt-in 音效 |
| `Api\Relics\LittleWizardRelics.cs:9-19` | `[Pool(typeof(LittleWizardRelicPool))] abstract class LittleWizardRelics : CustomRelicModel` | 遗物基类；**三张图**（大图 png / packed tres / outline tres）路径自动推导 |
| `Api\Enchantments\LittleWizardEnchantment.cs:5` | `abstract class LittleWizardEnchantment : CustomEnchantmentModel { }` | 附魔基类，**空实现**——只为了统一类型层次，方便 `is LittleWizardEnchantment` 判定 |

### 5.2 抽象行为层（4 个）

| 文件 | 类 | 作用 |
| --- | --- | --- |
| `Api\Powers\BaseElement.cs:11` | `BaseElement : LittleWizardPower` | 元素 debuff 的公共基类：设 Debuff/Counter、开音效、**在 `AfterPowerAmountChanged` 里做元素反应合成** |
| `Api\Powers\AfterElementReactPower.cs:8-32` | `AfterElementReactPower : LittleWizardPower` | 模板方法：把 `power is FireWaterReactor or FireEarthReactor or WaterEarthReactor` 统一成一个 `AfterElementReact(ctx, owner, amount, applier, cardSource)` 钩子，子类只写反应后要做什么 |
| `Api\Powers\BaseBannedPower.cs:10-43` | `BaseBannedPower<T> : LittleWizardPower` | 泛型“禁用某能力”诅咒：`TryModifyPowerAmountReceived` 里把目标能力的 `modifiedAmount = 0`；敌方回合结束 `Decrement` |
| `Api\Powers\BaseMoreElementGivenPower / BaseMoreElementReceivedPower` | 同上 | 一对“给予/受到元素时加量”的基类，分别改 `ModifyPowerAmountGivenAdditive` 与 `TryModifyPowerAmountReceived` |
| `Api\Relics\AfterElementReactRelics.cs:8-32` | `AfterElementReactRelics : LittleWizardRelics` | 遗物版的“元素反应后触发”模板方法 |

**模板方法 + `is` 模式匹配**是这套代码的核心复用手法：3 个反应 Power、6 个遗物都只写一个方法。

### 5.3 自定义 DynamicVar（3 个，见 §3.4）

`Api\DynamicVars\RandomElementVar.cs`、`ThresholdVar.cs`、`DiscardsVar.cs` —— 各 8 行，只有名字常量。配套 `Api\Extensions\DynamicVarSetExtension.cs` 提供强类型访问器。

### 5.4 自定义 CardTag

`Api\Extensions\CardTagExtensions.cs:1-10`（全文）：

```csharp
using BaseLib.Patches.Content;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace LittleWizard.LittleWizardCode.Api.Extensions;

public static class CardTagExtensions
{
    [CustomEnum]
    public static CardTag LittleWizardElement;
}
```

**`[CustomEnum]` 打在 `static` 字段上，就能往游戏的 enum 里追加一个值** —— 这是 BaseLib 最“黑魔法”也最实用的功能。有了 `CardTagExtensions.LittleWizardElement` 才能写 `.Where(ElementHelper.IsElementCard)` 这类筛选。

⚠️ 注意：`[CustomEnum]` 的注入时机在 `Initialize()` 之后，所以 `CardTagExtensions.LittleWizardElement` 在静态初始化里读写是安全的，但不能在 `Initialize()` 之前用 —— ⚠️ 具体时序未在源码确认，属推断。

### 5.5 自定义节点（`Api\Nodes\`，11 个）

全部是**“把游戏内部 Node 类包一层”**，目的只有一个：让 `.tscn` 能引用**自己程序集里**的脚本类型。

| 文件 | 基类 | 用途 |
| --- | --- | --- |
| `SNCreatureVisuals.cs:7` | `NCreatureVisuals` | 战斗立绘根节点（`LittleWizard.tscn` 挂的就是它） |
| `SNMerchantCharacter.cs:7` | `NMerchantCharacter` | 商店里的角色 |
| `SNRestSiteCharacter.cs:7` | `NRestSiteCharacter` | 篝火旁的角色 |
| `SNEnergyCounter.cs:5` | `NEnergyCounter` | 自定义能量计数器根 |
| `SNSpineAutoPlayer.cs:7` | `NSpineAutoPlayer` | Spine 自动播放 |
| `SNCardTrail.cs` / `SNCardTrailVfx.cs` | `NCardTrail` / `NCardTrailVfx` | 卡牌拖尾（**已写好但未启用**，见 `LittleWizard.cs:61-62` 注释） |
| `SNSelectionReticle.cs:7` | `NSelectionReticle` | 篝火选择框 |
| `SMegaLabel.cs:5` | `MegaLabel` | 游戏自制字体标签（能量数字） |
| `SNFireBurningVfx.cs:5-8` | `NFireBurningVfx` | **唯一改了内容的**：`public static new readonly string scenePath = "res://scenes/vfx/vfx_fire_burning.tscn";` 把基类的场景路径重指到自己的副本 |
| `SNParticlesContainer.cs:8-56` | `NParticlesContainer` | **反射补私有字段**（见下） |
| `ElementWheel.cs:7-40` | `Control`（原生） | 唯一真正写逻辑的：6 个高亮贴图各自的 `MouseEntered/Exited` → `NHoverTipSet.CreateAndShow/Remove` |

`SNParticlesContainer` 值得单说（`Api\Nodes\SNParticlesContainer.cs:24-55`）：

```csharp
    private void EnsureInitialized()
    {
        if (_initialized)
            return;

        var field = typeof(NParticlesContainer).GetField(
            "_particles",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        if (field == null)
        {
            GD.PushError("SNParticlesContainer: Failed to find _particles field via reflection.");
            return;
        }

        var particles = field.GetValue(this) as Array<GpuParticles2D>;
        if (particles != null && particles.Count > 0)
        {
            _initialized = true;
            return;
        }

        particles = new Array<GpuParticles2D>();
        foreach (var child in GetChildren())
        {
            if (child is GpuParticles2D gp)
                particles.Add(gp);
        }

        field.SetValue(this, particles);
        _initialized = true;
    }
```

**为什么需要**：`NParticlesContainer` 的 `_particles` 列表只在 `_Ready` 里从“编辑器导出的节点列表”填充；而场景是**代码实例化**的（不是从编辑器里拖出来的），所以列表是空的，粒子不播。这段在 `_EnterTree` 和 `_Ready` 各调一次，手动扫子节点补齐。这是**典型的“游戏类没暴露接口 → 反射填私有字段”绕路**，也是最脆的地方（字段改名就静默失效，只 `PushError`）。

### 5.6 动画与音频

| 文件 | 内容 |
| --- | --- |
| `Api\Animation\AnimationHelper.cs:6-30` | 三个静态封装：`TriggerAnimationOwner(card, triggerName, waitTime)`、`TriggerCastAnimationOwner(card, waitTime)`、`TriggerCastAnimationOwner(card)`（用 `card.Owner.Character.CastAnimDelay` 当等待时间）。**所有卡牌都在 OnPlay 末尾调它**，保证“放牌 → 角色施法动作”有统一节奏 |
| `Api\Animation\SNSpineAutoPlayer.cs` / `Api\Nodes\SNSpineAutoPlayer.cs` | **同名两份、内容几乎一样**（一份在 `Api\Animation\`，一份在 `Api\Nodes\`），都是 `[GlobalClass] partial class SNSpineAutoPlayer : NSpineAutoPlayer { }`。这是重复文件 ⚠️（可能是重构未清理），实际被 `.tscn` 引用的是 `Api\Animation\` 那份（`LittleWizard_select_bg.tscn:4`） |
| `Api\Animation\SNVfxSpine.cs:8-19` | `[GlobalClass] SNVfxSpine : NVfxSpine`，构造函数里**反射**把私有字段 `_animation` 设成 `"animation"` |
| `Api\Audios\AudioHelper.cs:7-29` | 手动 `new AudioStreamPlayer()` → 挂到 `SceneTree.Root` → `Play()` → `Finished += QueueFree`。开头 `if (NonInteractiveMode.IsActive) return;`（无头/自动化模式不播）。`PlayOnAttack(CardModel card)` 是**空实现**（`PlaySound("")`），死代码 |

`SNVfxSpine` 的反射（`Api\Animation\SNVfxSpine.cs:10-18`）：

```csharp
    public SNVfxSpine()
    {
        var field = typeof(NVfxSpine).GetField(
            "_animation",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        if (field != null)
            field.SetValue(this, "animation");
    }
```

**为什么需要**：Spine 特效场景里动画名不统一（有的叫 `animation`、有的叫 `idle`），游戏内部类把默认名写死在私有字段里；这段在**构造函数**（不是 `_Ready`）就覆盖，保证 `.tscn` 实例化后立刻用对名字。

### 5.7 动作（Action）——联机同步

| 文件 | 内容 |
| --- | --- |
| `Api\Actions\DrawCardsAction.cs:9-40` | `sealed class DrawCardsAction : GameAction`：`OwnerId => _player.NetId`、`ActionType => GameActionType.Combat`、`ExecuteAction()` 里 `CardPileCmd.Draw(new GameActionPlayerChoiceContext(this), _count, _player)`、`ToNetAction()` 返回 `NetDrawCardsAction` |
| `Api\Actions\NetDrawCardsAction.cs:8-25` | `struct NetDrawCardsAction : INetAction`：只有一个 `uint Count`，`Serialize/Deserialize` 各 `WriteUInt(Count, 4)` / `ReadUInt(4)` |

**这是“自定义需要多人同步的游戏动作”的最小完整模板**：`GameAction`（本地执行）+ `INetAction`（网络包）+ `ToNetAction/ToGameAction` 双向转换。注意 `DrawCardsAction` 有两个构造函数（`15-25`），第二个带 `bool fromNet` 但**参数没用到**（`_player`、`_count` 赋值与第一个完全一样）—— 是为了让 `ToGameAction` 能区分来源而留的签名位，实际等价 ⚠️。

⚠️ 这两个类在当前代码里**没有被任何地方调用**（grep `DrawCardsAction` 只有自身），属预留基础设施。

### 5.8 工具与常量

| 文件 | 内容 |
| --- | --- |
| `Api\Utils.cs:17-87` | `Apply<T>(ctx, target, DynamicVarSet, applier, card)` —— 从 var 集合取 `Power<T>().BaseValue` 再 `PowerCmd.Apply`；4 个重载覆盖单/多目标 × card/relic；`SelectSingleCard(player, prompt, ctx, pileType)`（抽牌堆会按稀有度+Id 排序，保证联机 UI 一致）；`GetThresholdMultiplier<T>` |
| `Api\HoverTipsValue.cs:9-14` | 6 个 `IHoverTip` 静态属性，全部 `HoverTipFactory.FromPower<T>()` —— 卡面/遗物/轮盘共用同一份 tooltip |
| `Api\VfxPaths.cs:5` | `public const string FireElement = "vfx/vfx_fire_element";` —— 只有 1 条，其余特效直接写字面量（不一致 ⚠️） |
| `Api\Interface\IElementEnchantment.cs:3` | 纯标记接口 `interface IElementEnchantment { }`，让 `ElementHelper.IsElementCard` 能识别“附魔后算元素牌”的卡 |
| `Api\Extensions\StringExtensions.cs:6-54` | 10 个路径拼接 helper（`ImagePath` / `CardImagePath` / `BigCardImagePath` / `PowerImagePath` / `BigPowerImagePath` / `RelicImagePath` / `BigRelicImagePath` / `TresRelicImagePath` / `PackedPotionImagePath` / `CharacterUiPath`），全部返回**不带 `res://` 前缀**的 `ModId/...` 相对路径，由 BaseLib 补全 ⚠️（补全逻辑在 BaseLib 内，未在源码确认） |
| `Api\Powers\ElementHelper.cs:14-147` | 元素系统的总闸：`RandomElement`（用 `Rng.CombatOrbGeneration` 随机三选一）、`IsElementCard`、`HasElement`、`GetElement`、`RemoveElementAtMost`、`CalculateElementAmount`（多人阈值换算）、`GetElementThreshold`、`GetCurrentPlayerCount` |

`StringExtensions` 有个**易错点**：它用的是 `Path.Join(...)`（`System.IO.Path`），在 Windows 上产生 `\` 分隔符，但结果不带 `res://` —— Godot 路径最终由 BaseLib 拼，所以能跑；但如果在别处直接 `GD.Load` 这个返回值会失败。⚠️ 未确认 BaseLib 的拼接细节。

---

## 6. 本地化组织

### 6.1 文件分布（共 20 个 json，4 种语言）

| 语言 | 文件数 | 明细（key 数） |
| --- | --- | --- |
| `eng` | 7 | ancients 259 / cards 210 / characters 15 / enchantments 0 / events 2 / powers 120 / relics 29 |
| `zhs` | 7 | ancients 259 / cards 210 / characters 15 / events 2 / powers 111 / relics 29（**无 enchantments.json**） |
| `kor` | 4 | cards 210 / characters 15 / powers 111 / relics 28（无 ancients / events / enchantments） |
| `jpn` | 3 | cards 200 / powers 111 / relics 28（无 characters / ancients / events / enchantments） |

规律：
- **`eng` 是唯一 100% 覆盖的语言**（含 `enchantments.json`，虽然内容是空对象 `{}`）。`zhs` 是第二完整。
- `jpn` 缺 `characters.json` → 日文下角色名会回退到英文（或显示 key）⚠️ 未确认回退行为。
- 单文件 key 数巨大（`ancients.json` 259 条 = 古人对话树；`cards.json` 210 条 ≈ 100 张卡 × 2 条）。

### 6.2 key 命名规律

**统一格式**：

```text
<MODID大写>-<模型ID的UPPER_SNAKE>.<字段名>
```

实例（`localization\zhs\characters.json:2,10`）：

```json
"LITTLEWIZARD-LITTLE_WIZARD.titleObject": "小巫师",
"LITTLEWIZARD-LITTLE_WIZARD.title": "小巫师",
```

（`LittleWizard` → `LITTLEWIZARD`，`little_wizard` → `LITTLE_WIZARD`）

`localization\zhs\cards.json:2-8`：

```json
"LITTLEWIZARD-CALLBACK.description": "获得{Block:diff()}点[gold]格挡[/gold]。\n将弃牌堆中的1张能给予[gold]元素[/gold]的牌放入你的[gold]手牌[/gold]。",
"LITTLEWIZARD-CALLBACK.title": "回拨",
"LITTLEWIZARD-CALLBACK.selectionScreenPrompt": "将1张牌放回你的手牌。",
"LITTLEWIZARD-OCEANUS_FORM.title": "水神形态",
"LITTLEWIZARD-OCEANUS_FORM.description": "每打出一张[gold]攻击牌[/gold]，随机给予一名目标{OceanusFormPower:diff()}层[gold]水元素[/gold]。",
"LITTLEWIZARD-COLORFUL_BALLS.description": "造成{Damage:diff()}点伤害。\n给予{RandomElement:diff()}层随机的一种[gold]元素[/gold]。",
"LITTLEWIZARD-COLORFUL_BALLS.title": "缤纷彩球",
```

**字段名清单**（按内容类型）：

| 内容类型 | 字段 |
| --- | --- |
| 卡牌 | `.title`、`.description`、`.selectionScreenPrompt` |
| 能力 | `.title`、`.description`、`.smartDescription` |
| 遗物 | `.title`、`.description`、`.flavor`、`.selectionScreenPrompt` |
| 角色 | `.title`、`.shortTitle`、`.titleObject`、`.description`、`.pronounSubject`、`.pronounPossessive`、`.pronounObject`、`.possessiveAdjective`、`.goldMonologue`、`.aromaPrinciple`、`.eventDeathPrevention`、`.cardsModifierTitle`、`.cardsModifierDescription`、`.banter.alive.endTurnPing`、`.banter.dead.endTurnPing` |
| 古人对话 | `NEOW.talk.<MODEL>.0-0.char` / `.0-0.next` / `.0-0.ancient` / `.0-visit`（`localization\zhs\ancients.json:2-10`） |

**占位符语法**（游戏富文本，非本项目发明）：

| 写法 | 含义 |
| --- | --- |
| `{Damage:diff()}` | 动态数值，`diff()` 表示升级前后显示差异（`5→8`） |
| `{RandomElement:diff()}` | 自定义 DynamicVar，名字必须与 `RandomElementVar.DefaultName` **完全一致** |
| `{OceanusFormPower:diff()}` | `PowerVar<T>` 的 key 是**类名**（不是 snake） |
| `{Cards}` / `{Cards:plural:card|cards}` | 无 `:diff()` 的裸值 / 复数形式 |
| `[gold]…[/gold]`、`[blue]…[/blue]`、`[orange]`、`[jitter]`、`[i]` | 富文本标签 |
| `[img height=25]res://…png[/img]` | 内联图片（**能力描述里直接引用图片绝对路径**，见 `eng\powers.json:2`） |
| `{energyPrefix:energyIcons(1)}` | 能量图标前缀 |
| `\n` | 换行 |

**卡面描述与实际效果的一致性靠“同一个 var 名字”保证** —— 这就是为什么 `RandomElementVar.DefaultName` 必须是 `"RandomElement"` 且不能改。

### 6.3 跨 Mod / 覆盖原版 key

`localization\zhs\relics.json:31`：

```json
"SEA_GLASS.LITTLEWIZARD-LITTLE_WIZARD.title": "元素玻璃"
```

**格式 `<原版模型ID>.<本Mod的模型ID>.<字段>`** —— 给“原版遗物在特定角色身上的显示名”做覆盖（Sea Glass 是原版遗物，这里给小巫师版改了名）。

`localization\eng\events.json:2-4`（全文 5 行）：

```json

{
    "COLORFUL_PHILOSOPHERS.pages.INITIAL.options.CARD_POOL∴LITTLEWIZARD-LITTLE_WIZARD_CARD_POOL.description": "Obtain [blue]{Cards}[/blue] Little Wizard {Cards:plural:card|cards}.",
    "COLORFUL_PHILOSOPHERS.pages.INITIAL.options.CARD_POOL∴LITTLEWIZARD-LITTLE_WIZARD_CARD_POOL.title": "Blue-Purple"
}
```

**格式 `<事件ID>.pages.<页>.options.<选项组>∴<本Mod的池ID>.<字段>`** —— 这个 `∴`（U+2234）分隔符是“给动态生成的选项补文案”的约定。配合 `Api\Patches\ColorfulPhilosophersPatch.cs`（把新卡池 append 进 `CardPoolColorOrder`）一起用。

### 6.4 分析器校验

csproj 的 `<AdditionalFiles Include="LittleWizard/localization/**/*.json" />`（`LittleWizard.csproj:104`）把所有 json 喂给 `Alchyr.Sts2.ModAnalyzers`，所以：

- 代码里出现一个新模型类 → 分析器报 `STS001:Symbol missing localization`；
- 两个语言文件 key 不一致 → 会有对应告警（⚠️ 具体规则号未确认）。

`LittleWizard.cs:13` 用 `[SuppressMessage("Localization", "STS001:Symbol missing localization")]` 在**类级**压掉告警 —— 因为角色类的 key 是 `LITTLEWIZARD-LITTLE_WIZARD.*`（下划线化后与原类名 `LittleWizard` 对不上），分析器推不出来。

---

## 7. 可复用的模式清单（可直接照抄）

按“投入产出比”从高到低排。**前 5 条是本文最推荐的**。

### 7.1 ★★★ `[Pool]` 打在抽象基类上，子类忘写也不会漏池

```csharp
[Pool(typeof(LittleWizardCardPool))]
public abstract class LittleWizardCard(int baseCost, CardType type, CardRarity rarity, TargetType target, ...) 
    : CustomCardModel(baseCost, type, rarity, target, showInCardLibrary, autoAdd)
```

- 出处：`LittleWizardCode\Api\Cards\LittleWizardCard.cs:9-17`
- 同理：`Api\Relics\LittleWizardRelics.cs:9-10`（`[Pool(typeof(LittleWizardRelicPool))]`）
- 收益：100 张卡一行 `[Pool]` 都不用写。

### 7.2 ★★★ 用 `PowerVar<T>` 代替自定义 DynamicVar

```csharp
protected override IEnumerable<DynamicVar> CanonicalVars =>
    [new DamageVar(6, ValueProp.Move), new PowerVar<FireElement>(1)];

...
await CommonActions.Apply<FireElement>(choiceContext, this, play);  // 自动从 var 取层数
```

- 出处：`LittleWizardCode\Cards\Basic\StrikeFireLittleWizard.cs:20-21,31`
- 收益：卡面 `{FireElement:diff()}`、能力图标、施加层数**三处同源**，改数值只改一个地方。

### 7.3 ★★★ 资源路径用 `ModId` 常量拼 + `StringExtensions` helper

```csharp
public override string? CustomPortraitPath =>
    $"res://{MainFile.ModId}/images/card_portraits/{Id.Entry.RemovePrefix().ToLowerInvariant()}.png";
```

- 出处：`LittleWizardCode\Api\Cards\LittleWizardCard.cs:19-20`；`Api\Extensions\StringExtensions.cs:6-54`；`MainFile.cs:14`
- 收益：改 mod id 只改 1 处；新增卡不用写路径。

### 7.4 ★★★ 自定义 DynamicVar 的“8 行成本”

```csharp
public class ThresholdVar(decimal baseValue) : DynamicVar(DefaultName, baseValue)
{
    public const string DefaultName = "Threshold";
}
```

- 出处：`LittleWizardCode\Api\DynamicVars\ThresholdVar.cs:5-8`
- 配套：`Api\Extensions\DynamicVarSetExtension.cs:8-21` 加强类型访问器 `DynamicVars.Threshold()`。
- 收益：文案 `{Threshold:diff()}` 立刻可用，且升级逻辑统一。

### 7.5 ★★★ 模板方法 + `is` 模式匹配做“事件族”

```csharp
public override async Task AfterPowerAmountChanged(PlayerChoiceContext ctx, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
{
    if (power.Owner != Owner) return;
    if (power is FireWaterReactor or FireEarthReactor or WaterEarthReactor)
        await AfterElementReact(ctx, Owner, amount, applier, cardSource);
    await base.AfterPowerAmountChanged(ctx, power, amount, applier, cardSource);
}

protected abstract Task AfterElementReact(PlayerChoiceContext ctx, Creature owner, decimal amount, Creature? applier, CardModel? cardSource);
```

- 出处：`LittleWizardCode\Api\Powers\AfterElementReactPower.cs:10-31`；遗物版 `Api\Relics\AfterElementReactRelics.cs:10-31`
- 收益：6 个反应遗物、3 个反应能力各只写一个方法。

### 7.6 ★★☆ 卡牌三件套的极简写法

```csharp
public class StrikeLittleWizard()
    : LittleWizardCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play) { ... }
    protected override void OnUpgrade() { DynamicVars.Damage.UpgradeValueBy(3m); }
}
```

- 出处：`LittleWizardCode\Cards\Basic\StrikeLittleWizard.cs:10-25`
- 4 个 override 覆盖 95% 的卡。

### 7.7 ★★☆ `CustomCalculatedVar` 让“显示值”和“实际值”同源

```csharp
new(FireDamage + "Base", 0),
new(FireDamage + "Extra", 1),
new CustomCalculatedVar(FireDamage).WithMultiplier((power, _) => GetDamage(power)),
```

- 出处：`LittleWizardCode\Powers\Elements\FireElement.cs:21-26`
- 收益：血条预测、卡面数字、实际伤害全用 `GetDamage()` 一个函数。

### 7.8 ★★☆ 运行时动态文案用 `override LocString Description`

```csharp
public override LocString Description
{
    get
    {
        var description = base.Description;
        description.Add(ElementThreshold, ElementHelper.GetElementThreshold());
        return description;
    }
}
```

- 出处：`LittleWizardCode\Powers\Elements\EarthElement.cs:21-29`、`Reacts\FireWaterReactor.cs:21-29`
- 用途：文案里需要“玩家人数 × 阈值”这类运行时值。

### 7.9 ★★☆ 从卡池随机生成牌到手上（联机安全）

```csharp
var cards = CardFactory
    .GetDistinctForCombat(
        player,
        ModelDb.CardPool<LittleWizardCardPool>()
            .GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint)
            .Where(ElementHelper.IsElementCard),
        Amount,
        player.RunState.Rng.CombatCardSelection)
    .ToList();

foreach (var card in cards)
    await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, Owner.Player);
```

- 出处：`LittleWizardCode\Powers\Cards\GatherElementsPower.cs:28-41`
- 关键：`GetUnlockedCards(...)` + `Rng.CombatCardSelection`，缺一个就联机不同步。

### 7.10 ★★☆ 自定义需要同步的 GameAction

```csharp
public sealed class DrawCardsAction : GameAction
{
    public override ulong OwnerId => _player.NetId;
    public override GameActionType ActionType => GameActionType.Combat;
    protected override async Task ExecuteAction() { ... }
    public override INetAction ToNetAction() => new NetDrawCardsAction { Count = _count };
}

public struct NetDrawCardsAction : INetAction
{
    public uint Count;
    public GameAction ToGameAction(Player player) => new DrawCardsAction(player, Count, true);
    public void Serialize(PacketWriter writer) => writer.WriteUInt(Count, 4);
    public void Deserialize(PacketReader reader) => Count = reader.ReadUInt(4);
}
```

- 出处：`LittleWizardCode\Api\Actions\DrawCardsAction.cs:9-40` + `NetDrawCardsAction.cs:8-25`

### 7.11 ★★☆ 自定义 CardTag

```csharp
public static class CardTagExtensions
{
    [CustomEnum]
    public static CardTag LittleWizardElement;
}
```

- 出处：`LittleWizardCode\Api\Extensions\CardTagExtensions.cs:6-9`

### 7.12 ★☆☆ 反射填游戏类的私有字段

```csharp
var field = typeof(NParticlesContainer).GetField("_particles", BindingFlags.NonPublic | BindingFlags.Instance);
```

- 出处：`LittleWizardCode\Api\Nodes\SNParticlesContainer.cs:29-32`；`Api\Animation\SNVfxSpine.cs:12-15`
- 用途：游戏类没暴露 setter，但场景是代码拼的。

### 7.13 ★☆☆ 版本兼容的 Harmony 补丁

```csharp
private static bool Prepare() =>
    AccessTools.PropertyGetter(typeof(CharacterModel), "DreadNameColor") != null;
```

- 出处：`LittleWizardCode\Api\Patches\DreadNameColorPatch.cs:12-13`
- 收益：**同一份 dll 能同时跑 0.111.x 与 0.114.0+**，属性不存在时补丁自动跳过，不报错。

### 7.14 ★☆☆ Spine 挂点绑游戏对象

```ini
[node name="SpineBoneNode" type="SpineBoneNode" parent="Visuals"]
bone_name = "WE"

[node name="LittleWizardEnergyA" parent="Visuals/SpineBoneNode" instance=ExtResource("3_ifk35")]
scale = Vector2(2.45, 2.45)
```

- 出处：`LittleWizard\scenes\LittleWizard\LittleWizard.tscn:21-29`
- 收益：能量球/武器/特效可以跟着骨骼动，不用代码算位置。

### 7.15 ★☆☆ 构建期版本注入 + 自动部署

- 出处：`LittleWizard.csproj:134-284`
- 三个 Target：`GetGitVersion` → `GenerateVersionedManifest` → `CopyToModsFolderOnBuild`；pck 只在 `Publish` 时由 `GodotPublish` 生成。**`dotnet build` 即部署**，开发循环极短。
- 防递归关键：`EnvironmentVariables="IsInnerGodotExport=true"`（`LittleWizard.csproj:281`）+ Target 条件 `'$(IsInnerGodotExport)' != 'true'`（`:276`）。

### 7.16 ★☆☆ `[SuppressMessage]` 精准压分析器告警

```csharp
[SuppressMessage("Localization", "STS001:Symbol missing localization")]
public class LittleWizard : PlaceholderCharacterModel
```

- 出处：`LittleWizardCode\Character\LittleWizard.cs:13`

---

## 8. 它踩过的坑 / 绕路（从代码里能看出来的）

### 8.1 用 `"res://"` 空路径禁用默认音效

```csharp
public override string CustomAttackSfx => "res://";
public override string CustomCastSfx => "res://";
public override string CustomDeathSfx => "res://";
```

（`LittleWizardCode\Character\LittleWizard.cs:57-59`）

框架把这三个属性当“音效路径”，返回空字符串可能被当成“没配 → 用默认”，返回**一个合法前缀但不是文件**的 `"res://"` 才能让 `GD.Load` 返回 null 从而静默。**音频资源确实一个都没提供**（`audios/` 目录不存在），所以这是“我没录音、但也不想听默认音效”的妥协写法。

> 教训：自定义角色如果暂时没音效，照抄这三行可以静音；但更好的做法是确认框架是否支持 `null`。

### 8.2 反射填私有字段（2 处）

| 位置 | 反射目标 | 失效后果 |
| --- | --- | --- |
| `Api\Nodes\SNParticlesContainer.cs:29-32` | `NParticlesContainer._particles` | 粒子完全不播，只 `GD.PushError` 一条日志 |
| `Api\Animation\SNVfxSpine.cs:12-15` | `NVfxSpine._animation` | Spine 特效播错动画或不动 |

两处都**没有版本判断**，字段改名就静默降级。这是本项目最脆的两个点。

### 8.3 版本探测补丁（正确示范）

`LittleWizardCode\Api\Patches\DreadNameColorPatch.cs:8-13`：

```csharp
// DreadNameColor only exists on 0.114.0+; Prepare() skips this class on 0.111.x.
[HarmonyPatch(typeof(CharacterModel))]
public static class DreadNameColorPatch
{
    private static bool Prepare() =>
        AccessTools.PropertyGetter(typeof(CharacterModel), "DreadNameColor") != null;
```

原因：manifest 写 `min_game_version: 0.111.1`，但编译用的是 `Book.StS2.RefLib 0.114.0-beta` —— **对着新 API 编译，却要兼容旧游戏**。凡是新增 API 都必须这样门控。

### 8.4 用 `DebugOnlyGetState()` 拿“静态描述里需要的人数”

`LittleWizardCode\Api\Powers\ElementHelper.cs:139-146`：

```csharp
    // 因为要在静态描述中获取玩家人数，所以这里使用了官方不推荐使用的 DebugOnlyGetState 方法
    // 不过这个方法官方自己也在 dev 外的场景中用了
    private static int GetCurrentPlayerCount()
    {
        return CombatManager.Instance.DebugOnlyGetState()?.Players.Count
            ?? RunManager.Instance.DebugOnlyGetState()?.Players.Count
            ?? 1;
    }
```

**作者自己写了中文注释解释为什么违规**：能力描述是静态算的，拿不到正常的 `CombatState`，只能用 `DebugOnly` 的全局入口；并加了两级回退 + 默认 1。这是“**明知不推荐但别无他法**”的典型，抄的时候要保留注释（否则后人会当 bug 改掉）。

### 8.5 三套命名规则不一致（最大的“隐形坑”）

同一个模型，三种字符串形式：

| 用途 | 规则 | 例子（`StrikeFireLittleWizard`） |
| --- | --- | --- |
| 本地化 key | UPPER_SNAKE | `LITTLEWIZARD-STRIKE_FIRE_LITTLE_WIZARD.title` |
| 图片文件名（卡/能力/遗物） | UPPER_SNAKE 转小写（**下划线保留**） | `strike_fire_little_wizard.png` |

代码里三处都是同一个表达式：
- 卡：`$"...card_portraits/{Id.Entry.RemovePrefix().ToLowerInvariant()}.png"`（`Api\Cards\LittleWizardCard.cs:20`）
- 能力：`Id.Entry.RemovePrefix().ToLowerInvariant()`（`Api\Powers\LittleWizardPower.cs:12`）
- 遗物：`Id.Entry.RemovePrefix().ToLowerInvariant()`（`Api\Relics\LittleWizardRelics.cs:18`）

**已核对（2026-12-01，用户实际安装的 `LittleWizard.pck` 内路径原文）**：`images/card_portraits/big/colorful_balls.png`、`images/card_portraits/big/anvil_transfer.png`、`images/relics/tres/elemental_ore.tres` —— **下划线保留，不是"无分隔连写"**。链路是：
`类名 ElementalOre` → `StringHelper.Slugify`（CamelCase 插 `_` 再全大写）→ `ELEMENTAL_ORE` → BaseLib 前缀 → `LITTLEWIZARD-ELEMENTAL_ORE` → `RemovePrefix()`（截到第一个 `-` 之后）→ `ELEMENTAL_ORE` → `.ToLowerInvariant()` → `elemental_ore`。

> 更正记录：本节初稿曾断言图片名"全小写无分隔（`strikefirelittlewizard.png`）"，与 pck 内实际文件名矛盾，已按实测更正。

### 8.6 双资源根导致同名文件两份

| 文件 | `LittleWizard\scenes\` 版本 | `scenes\` 版本 | 差异 |
| --- | --- | --- | --- |
| `LittleWizard.tscn` | 1786 B | 1474 B | 根 `scenes\` 版少了 `FormVfx`/`IntentPos` 等节点 ⚠️ |
| `LittleWizard_Energy_A.tscn` | 4603 B | 4603 B | 相同 |
| `LittleWizard_merchant.tscn` | 1181 B | 1175 B | 微差 |
| `LittleWizard_rest_site.tscn` | 1896 B | 1909 B | 微差 |
| `card_trail_LittleWizard.tscn` | 5206 B | 5205 B | 微差 |
| `selection_reticle.tscn` | 2913 B | 2913 B | 相同 |

代码引用的是 **`res://scenes/LittleWizard/...`**（不是 `LittleWizard/scenes/`）—— 见 `LittleWizard.tscn:5`、`LittleWizard_merchant.tscn:5`、`LittleWizard_rest_site.tscn:5`。而 `CustomVisualPath` 引用的是 `res://LittleWizard/scenes/LittleWizard/LittleWizard.tscn`（`Character\LittleWizard.cs:64`）。

**这意味着顶层 `scenes\` 才是“实际被加载的那一套”，`LittleWizard\scenes\` 里的同名文件是过期副本**。改错了就“改了没效果”，是本项目最容易浪费时间的坑。

### 8.7 Godot 版本锁定 + pck 不加载

`LittleWizard.csproj:26` 的注释是血泪教训：

```xml
<!-- // NOTE: Megadot is version 4.5.1, and the game won't load your .pck if the Godot version used is newer. -->
```

而 `GodotPath` 默认硬编码 `C:/megadot/MegaDot_v4.5.1-stable_mono_win64.exe`（`:37`）—— 作者团队内部用的“MegaDot”发行版，路径写死，别人克隆必须改。

### 8.8 构建期递归调用 Godot 的防护

`GodotPublish` 会调 `godot --export-pack`，而 Godot 导出又会触发 `dotnet build` → `Publish` → `GodotPublish` → **无限递归**。解法（`LittleWizard.csproj:276,281`）：

```xml
Condition="'$(GodotPath)' != '' and Exists('$(GodotPath)') and '$(IsInnerGodotExport)' != 'true'"
...
EnvironmentVariables="IsInnerGodotExport=true;MSBUILDDISABLENODEREUSE=1"
```

用环境变量做重入锁。`MSBUILDDISABLENODEREUSE=1` 是防止长驻的 MSBuild 节点持有文件锁。

### 8.9 拼写/遗留问题

| 位置 | 问题 |
| --- | --- |
| `Character\LittleWizard.cs:21` | `MapDarwColor`（应为 `MapDrawColor`） |
| `Character\LittleWizardCardPool.cs:14` | `"res://LittleWizard/images/ui/combat//text_..."` 双斜杠 |
| `Api\Audios\AudioHelper.cs:25-28` | `PlayOnAttack(CardModel card)` 空实现（`PlaySound("")`），死代码；对应 `LittleWizardCard.cs:22-27` 被注释的调用 |
| `Api\Actions\DrawCardsAction.cs:21-25` | 第二个构造函数带 `bool fromNet` 但完全没用 |
| `Api\Animation\SNSpineAutoPlayer.cs` 与 `Api\Nodes\SNSpineAutoPlayer.cs` | 同名同类，**重复定义**（不同命名空间，能编译，但容易引错） |
| `Character\LittleWizard.cs:61-62` | `CustomTrailPath` 整段注释 —— 拖尾做完了没启用 |
| `Character\LittleWizardRelicPool.cs` + `LittleWizardPotionPool.cs` | 药水池存在但**零个药水模型** |
| `.template.config\template.json` | 定义了 `{ModAuthor}`、`{NullableChecks}` 占位符，但仓库里已无这些占位符 → 模板化残留，`dotnet new` 会替换不到东西 |

### 8.10 本地化覆盖率不均

`jpn` 只有 3 个 json、`kor` 只有 4 个，缺 `characters.json` / `ancients.json` / `events.json`。因为 `eng`、`zhs` 各 7 个，**新加内容时如果只补 zhs/eng，日韩会静默显示英文或 key**。分析器（`ModAnalyzers`）是否会报“语言间 key 不一致”，⚠️ 未确认。

### 8.11 `ElementHelper.CalculateElementAmount` 的多人阈值补偿

`LittleWizardCode\Api\Powers\ElementHelper.cs:94-132` 这段是整个项目最难的逻辑：

```csharp
    public static int CalculateElementAmount(
        this PowerModel powerModel,
        int threshold = 1,
        bool isPositive = true,
        int amount = 0,
        ICombatState? combatState = null
    )
    {
        var isBeforeApplied = combatState is not null;
        int playerAmount;
        if (isBeforeApplied)
        {
            playerAmount = combatState!.Players.Count;
        }
        else
        {
            playerAmount =
                powerModel.Owner.CombatState != null
                    ? powerModel.Owner.CombatState.Players.Count
                    : 1;
        }
        threshold *= playerAmount;
        var calculatedAmount = isBeforeApplied ? amount : powerModel.Amount;
        calculatedAmount -= 1;
        calculatedAmount /= threshold;
        if (amount == 0 || isBeforeApplied)
        {
            calculatedAmount += 1;
        }
        else
        {
            calculatedAmount -= (amount - 1) / threshold;
        }
        if (!isPositive)
        {
            calculatedAmount *= -1;
        }
        return calculatedAmount;
    }
```

它要同时处理 4 种场景：**应用前**（`combatState != null`，用传入的 `amount`）/ **应用后**（读 `powerModel.Amount`）/ **增量变化**（`amount != 0` 时扣掉旧值）/ **负向**（`isPositive=false`）。`-1 / +1` 的偏移是为了“1 层也算 1 档”。这段没有注释、没有单测，**改之前必须逐场景手算**。

---

## 9. 一句话总结

LittleWizard 是**“BaseLib 之上、把 90% 精力投在表现层”**的示例：

- **工程侧**：csproj 承担了版本号生成、三平台路径探测、自动部署、pck 导出四件事，`dotnet build` 即所见即所得；
- **代码侧**：`Api\` 41 个文件把“基类 + 模板方法 + 自定义枚举 + 路径 helper”这套骨架搭好，业务代码（100 张卡 / 37 个能力 / 9 个遗物）就退化成每文件 20~40 行的声明；
- **表现侧**：4 套 Spine、5 个 VFX、自定义能量计数器、元素轮盘、Kreon 字体、专属 shader —— **这才是它真正的工作量所在**；
- **代价**：三套命名规则不一致、双资源根同名副本、两处无版本判断的反射 —— 这三条是维护成本的主要来源。
