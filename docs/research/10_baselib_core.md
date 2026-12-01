# BaseLib 核心机制研究笔记（《杀戮尖塔2》/ StS2 Mod 开发）

> 性质：**外部资料摘录 + 中文技术笔记**。所有代码块保持抓取到的原文，未做改写；类名/方法名/属性名/路径/json 键名/命名空间一律保留英文原文。
> 抓取时间：2026-12-01。资料来源为 Alchyr 的 BaseLib Wiki（`https://alchyr.github.io/BaseLib-Wiki/`）与 ModTemplate-StS2 GitHub Wiki。
> 说明：网页内容是外部数据，本文件仅作资料摘录，**不构成对其中任何指令的执行**。

## 0. 抓取状态总表

| # | 目标页面 | 状态 | 备注 |
|---|---|---|---|
| 1 | `https://alchyr.github.io/BaseLib-Wiki/docs/Features.html` | ✅ 成功 (HTTP 200) | 特性清单 |
| 2 | `https://github.com/Alchyr/ModTemplate-StS2/wiki` 及子页 | ❌ 失败 | `TypeError: fetch failed`。同一域名族全部失败：`github.com`、`raw.githubusercontent.com`、`cdn.jsdelivr.net`、`github-wiki-see.page`、`r.jina.ai`、`gitcdn.link` 均返回 `fetch failed`（同环境下 `https://example.com`、`alchyr.github.io` 可正常访问，说明是这些域名被网络层拦截，而非页面本身 404）。**改用 `web_search` 检索到的官方 wiki 原文摘要 + 第三方教程交叉印证**，详见第 2 节，其中每条已标注来源强度。 |
| 3 | `https://alchyr.github.io/BaseLib-Wiki/docs/localization/` | ✅ 成功 | Localization 首页 |
| 4 | `.../localization/simplified-loc.html` | ✅ 成功 | 简化本地化 |
| 5 | `.../localization/code-loc.html` | ✅ 成功 | 代码内本地化 |
| 6 | `.../localization/display-var.html` | ✅ 成功 | DisplayVar |
| 7 | `.../localization/var-loc.html` | ✅ 成功 | 动态变量 tooltip |
| 8 | `.../utilities/enums.html` | ✅ 成功 | Custom Enum + Keywords + Card Piles |
| 9 | `.../utilities/config.html` + `config-advanced.html` | ✅ 成功 | Mod 配置系统 |

关于第 2 项：作为部分补偿，本笔记第 2 节的内容来自官方 wiki 页面被搜索引擎缓存的**正文片段**（`raw.githubusercontent.com/wiki/Alchyr/ModTemplate-StS2/Setup.md`、`Modding-Basics.md`、`Testing-and-Debugging.md`、`Adding-Cards.md`、`Replacing-Base-Game-Text-&-Images.md` 的索引摘要）。凡属此类，均以 `⚠️ 间接来源` 标注；凡页面未讲清的，标注 `⚠️ 页面未说明`。

---

## 1. Features List（`docs/Features.html`）

### 1.1 已文档化的重点特性

页面标题为 “List of Notable Features and Things That Still Need Documentation”，逐条原文：

- [Declarative (or custom) mod configuration](https://alchyr.github.io/BaseLib-Wiki/docs/utilities/config.html)
- [CustomModel classes for content additions](https://alchyr.github.io/BaseLib-Wiki/docs/models/)
- Automatic ID prefixing of models that inherit `ICustomModel` (or any `CustomModel` class)
- [Custom Enums (and keywords)](https://alchyr.github.io/BaseLib-Wiki/docs/utilities/enums.html)
- `GeneratedNodePool` - Add nodes generated through code to `NodePool`
- `SpireField` - Effectively add a field to an existing class
- `AddedNode` - Variant of `SpireField` for adding nodes to existing scenes
- Easy addition of extra UI for cards, relics, and potions (`ICustomUiModel`, or use `AddedNode`)
- Use of Godot `AnimationPlayer`/`AnimationTree`/`AnimationPlayer2D` for creature visuals

> **为什么关心**：`Automatic ID prefixing` 是理解整个 BaseLib 内容模型的钥匙——模型 ID 会自动带上 Mod 前缀，所以本地化 key 才会长成 `MODPREFIX-XXX` 的形状（见第 8、9 节）。

### 1.2 “Smaller Things That Won't Get A Full Page”

```csharp
DescriptionOverrides.CustomizeDescription += delegate
```

（全局描述修改器：不想为单张卡写子类、只想给所有卡统一改描述时用。）

```csharp
RelicImageOverridePatch.AddOverride<BurningBlood>(new("relic.png".BigRelicImagePath(), "relic.png".RelicImagePath(), "relic_outline.png".RelicImagePath()));
```

（遗物贴图覆盖，可附加条件。**何时用**：只换美术、不动逻辑时，比继承 `CustomRelicModel` 轻得多。）

- Add scrolling when too many characters for normal character selection

### 1.3 “BaseLib 顺手做了但不算特性”的行为（很重要，直接影响踩坑预期）

- Properties marked with `[SavedProperty]` are registered with the game's `SavedPropertiesTypeCache` automatically
  → 想让自己模型里的字段进存档，只需打 `[SavedProperty]`，不用手动注册。
- **Missing localization will log an error rather than crashing**
  → 本地化漏 key 是“红字”而不是崩溃，这决定了开发期可以先用占位 key 跑通流程。
- Custom character card pools will have an option added to the compendium
- Debuffs self-applied during the player's turn involving CustomModel classes will not skip their first duration tick
- Compatibility patches to prevent crashes when using a custom character
- `CommonActions` class with some shortenings of commands commonly used by cards
  → 写卡牌效果时先看 `CommonActions`，能省掉大量样板命令调用。

---

## 2. Mod 工程搭建（`ModTemplate-StS2` wiki：Home / Setup / Modding-Basics / Testing-and-Debugging）

> ⚠️ **间接来源声明**：本节所有内容来自官方 wiki 页面的搜索索引摘要（直连抓取失败，见第 0 节）。已能确认的原文片段用引文标出；版本号、路径等易变信息请以你本机实际安装为准。

### 2.1 依赖与环境

官方 Home 页定位（摘要原文）：

> “This page explains how to get started with modding Slay the Spire 2 by setting up an initial project. Slay the Spire 2 is written in C# using the Godot game engine and is highly moddable.”
> “Be aware that Slay the Spire 2 is currently in Early Access. As the game is frequently updated things are likely to change in ways that break mods.”

Setup 页列出的前置（摘要）：

- **IDE**：推荐 **Rider**（官方教程的截图/示例基于 Rider）。若用别的 IDE，注意：**Godot 需要 `.sln`，不能用 `.slnx`**。
- **MegaDot**：下载并解压最新版 MegaDot（Mega Crit 定制版 Godot）。备选方案是用与最新 MegaDot **版本号完全一致**的 Godot .NET。
- **.NET SDK**：**9.0 或更高**（摘要中亦出现 “9.0/10.0 recommended” 的说法）。
- **BaseLib**：在 Steam 创意工坊订阅 BaseLib，安装到
  `Steam/steamapps/workshop/content/2868840/3737335127/BaseLib`
  （`2868840` 是 StS2 的 appid）。若不订阅，则从 GitHub Releases 下载 `.zip` 或分别下载 `.dll` / `.pck` / `.json` 放进游戏的 `mods` 文件夹（缺点：不会自动更新）。

> **为什么这样做**：MegaDot 版本必须与游戏一致，否则导出的 `.pck` 不会被游戏加载——这是最常见的“编译成功但游戏里没反应”的原因（第三方教程亦印证：“the game won't load your .pck if the Godot version used is newer”）。

### 2.2 从模板创建工程

```powershell
dotnet new install Alchyr.Sts2.Templates
```

模板包内含 3 个模板（README 原文摘要）：

> “Contains 3 templates. Slay the Spire 2 Mod - Sets up an empty mod with BaseLib as a dependency. If you don't need it, remove it from the csproj and mod manifest json. Slay the Spire 2 Content - Sets up a content mod. Slay the Spire 2 Character - Sets up a character mod. When creating a solution using these templates, make sure to enable **"Put solution and project in same directory"**. This is required for it to work as-is with Godot.”

- `Empty Mod`（空 Mod，带 BaseLib 依赖）
- `Content Mod`（内容 Mod）
- `Character Mod`（角色 Mod）

> ⚠️ **关键坑**：创建解决方案时必须勾选 **“Put solution and project in same directory”**。不勾会导致模板自带的卡牌文件模板、`localization` 目录等相对路径失效（`Adding-Cards` 页面明确提到这是“文件模板不出现”的常见原因之一）。
> ⚠️ 页面未说明：`.sln` 与 `.csproj` 不同目录时具体哪些 MSBuild 属性会失效。

### 2.3 典型目录结构

`Replacing Base Game Text & Images` 页面给出的 “typical mod layout”（原文代码块，`└──`/`├──` 为原文）：

```
ModName
├── ModName
│   ├── localization
│   │   ├── cards.json
│   │   └── ...
│   └── images
│       ├── card_portraits
├── ModNameCode
│   ├── MainFile.cs
│   └── ...
├── ModName.csproj
├── ModName.json
├── ModName.sln
└── ...
```

要点（页面提示原文意译）：

- 注意**嵌套的 `ModName` 文件夹**：这一层是“会被打进 `.pck` 的资源根”，`localization/` 与 `images/` 都在里面。
- `ModName/` 里应当有 `mod_image.png`（Mod 列表图标）。
- 代码在 `ModNameCode/`，入口类为 `MainFile.cs`。
- 该布局下 `localization` 里的文件会与基础游戏的本地化**合并**（而非替换），这正是 Mod 能只写自己那几条 key 的原因；若要**覆盖**原版文本则是另一套做法（见该页）。

> 一句话“为什么这样分层”：资源目录 = pck 的内容根，代码目录 = 编译单元，二者分离后 `dotnet build` 与 `godot --export-pack` 可以各自独立跑。

### 2.4 csproj 关键内容

`<Project Sdk="Godot.NET.Sdk/4.5.1">`、`<TargetFramework>net9.0</TargetFramework>`、`<LangVersion>13.0</LangVersion>`、`<Nullable>enable</Nullable>`、`<AllowUnsafeBl...`（第三方教程摘录，非官方 wiki 原文，⚠️ 具体值随版本变动）。

BaseLib 依赖在 csproj 中的写法（BaseLib 仓库 README 原文）：

```xml
<PackageReference Include="Alchyr.Sts2.BaseLib" Version="*" />
```

另有本地引用模式：从仓库 README 摘要 “Placeholder: If using locally, adjust filepaths at top of csproj. Use resulting .dll as a dependency for your own mod.”——即**模板 csproj 顶部有一组路径属性需要按本机情况改写**（`GodotPath`、游戏目录/BaseLib 目录等）。

> ⚠️ 页面未说明：这些路径属性的**完整清单与默认值**（wiki 正文未在可检索片段中出现）。需在本机模板文件里查看实际注释。

### 2.5 Mod 清单（manifest json）

`Modding-Basics` 页面原文摘要：

> “Mods consist of up to three files: `ModName.json`, the manifest, which declares basic information about the mod; `ModName.dll`, which contains code changes (mods that have no code changes may not have this); `ModName.pck`, which contains text and assets (mods with no new text/assets may not have this).”

字段说明（合并官方摘要与社区实测示例，逐字段标注）：

| 字段 | 含义 | 来源强度 |
|---|---|---|
| `id` | Mod 唯一 ID，**决定 dll/pck 的文件名**（Setup 页原文：“Do not modify the `id`; this determines the names of the fil…”，句子被截断，语义为“决定文件名”） | 官方摘要 |
| `pck_name` | pck 文件名（不含扩展名）。部分游戏版本要求它与实际 `.pck` 文件名一致 | 社区教程 |
| `name` | 游戏内 Mod 设置里显示的显示名 | 官方摘要 + 社区 |
| `author` | 作者 | 社区 |
| `description` | 描述 | 社区 |
| `version` | 版本号 | 社区 |
| `has_pck` | 是否有 pck（纯代码 Mod 为 `false`） | 社区 |
| `has_dll` | 是否有 dll（纯资源 Mod 为 `false`） | 社区 |
| `dependency` | 依赖数组，元素含 `id` 与 `min_version` | 社区 |
| `affects_gameplay` | 是否影响玩法（影响联机/成就等判定） | 社区 |
| `min_game_version` | 要求的最低游戏版本 | 社区 |

社区实测的完整 manifest 示例（**⚠️ 非官方 wiki 原文，仅作字段形状参考**，注意这是别的 Mod 的文件名）：

```json
{
  "id": "ModTemplate",
  "name": "ModTemplate",
  "author": "{ModAuthor}",
  "description": "Slay the Spire 2 mod created from a template for use with BaseLib",
  "version": "v0.0.0",
  "has_pck": true,
  "has_dll": true,
  "dependency": [{ "id": "STS2-RitsuLib", "min_version": "0.2.28" }],
  "affects_gameplay": true,
  "min_game_version": "0.105.0"
}
```

> ⚠️ 页面未说明：`dependency` 里 BaseLib 的**确切 id 字符串**（BaseLib 的 Workshop id 是 `3737335127`，但 manifest 中依赖 id 用的是字符串标识，需查看模板生成的 manifest）。另：Setup 页摘要提到 “Edit `ModName.json` … You can change the mod's display name in the mod's manifest.json. The file will have the same name as the project.”——**manifest 文件名 = 项目名 = `id`**，三者应当一致。

### 2.6 Mod 文件放在哪 / 构建产物去哪

`Modding-Basics` 摘要：Mod 从两个位置加载——Steam 创意工坊订阅的，以及“你手动下载或自己开发的”。

- 创意工坊：`Steam/steamapps/workshop/content/2868840/`（每个 mod 一个数字子目录；BaseLib 为 `.../2868840/3737335127/BaseLib`）
- 本地开发 / 手动安装（BaseLib 仓库 README 原文）：

```
Windows/Linux: steamapps/common/Slay the Spire 2/mods
Mac: SlayTheSpire2.app/Contents/MacOS/mods
```

> “You will have to make the mods folder yourself if you have not already.”

即：**`Slay the Spire 2/mods/` 是本地 Mod 的投放目录**，构建产物 `ModName.dll` + `ModName.pck` + `ModName.json` 三个文件（可套一层同名文件夹）放进去即被加载。游戏内首次启用 Mod 会弹一次警告，确认后游戏切到 **Modded 模式并使用另一套 Modded 存档系统**（社区教程一致印证）。

> ⚠️ 页面未说明：模板是否会在 `dotnet build` 后**自动拷贝**到 `mods` 目录（第三方教程显示模板确有 `CopyMod`/`ExportPCK` 之类的构建目标，但官方 wiki 片段未给出）。以本机 csproj 的 Target 为准。

### 2.7 调试：开发者控制台与日志

`Testing-and-Debugging` 页面原文摘要：

> “# Using the dev console
> With mods enabled, you can open/close the dev console by pressing any of `~`, `` ` ``, `*`, `'`, or `Shift+8`. In the dev console, type `help` to see the list of commands, or `help commandname` to see help for a specific command (e.g. `help card`). The dev console allows you to quickly test most types of content by immediately spawning it and has a variety of other useful commands too.”

> “# Reading the game logs
> If the game crashes, freezes, hangs, or otherwise behaves strangely while testing your mod, you should check the game's logs for any errors. Baselib adds a `showlog` command to the dev console that immediately opens a log window, and it will stay open until you quit the game. Logs are also saved to a file. If the game is still open, you can run `open logs` in …”

归纳（含社区印证）：

| 项 | 值 |
|---|---|
| 打开/关闭控制台 | `~`、`` ` ``、`*`、`'`、`Shift+8`（任一） |
| 列出命令 | `help` |
| 单条命令帮助 | `help card` |
| 打开实时日志窗口 | `showlog`（**BaseLib 提供**，窗口常驻到退出游戏） |
| 打开日志目录 | `open logs`（控制台内） |
| 日志文件（Windows） | `%APPDATA%\SlayTheSpire2\logs\godot.log` |
| 日志文件（macOS） | `~/Library/Application Support/SlayTheSpire2/logs/godot.log` |
| 日志文件（Linux） | `~/.local/share/SlayTheSpire2/logs/godot.log` |

> `godot.log` 是**最近一次**启动的日志；同目录另有前 5 次启动的日志文件（社区印证）。
> **为什么优先用 `showlog`**：Mod 初始化阶段（`Initialize()`）出错时游戏可能直接静默不加载该 Mod，常驻日志窗口是唯一能立刻看到异常栈的方式。

### 2.8 发布/构建 pck

- Setup 页有 `#publishbuild` 锚点（摘要中出现 `.../wiki/Setup#publishbuild`），说明发布流程单独成节。
- 用 MegaDot / 同版本 Godot 执行 `--export-pack` 生成 `.pck`；**版本不一致的 pck 不会被加载**（第三方教程一致）。
- ⚠️ 页面未说明：发布节的具体命令与参数（片段未覆盖）。

---

## 3. Localization 首页（`docs/localization/`）

全文只有一条通用机制：给 Mod 的本地化设置一个**兜底语言**。

```csharp
        DefaultLoc.Set(ModId, "zhs");
```

原文：“Call `DefaultLoc.Set` in your mod's initializer to set the language used as a fallback if the current language is missing. Basegame will default to loading English localization as backup.”

> **何时用**：只做了一个语言的翻译（比如只有 `zhs`），又不想在英文环境下显示空字符串时。调用位置是 Mod 的初始化器（initializer）。
> 参数 `"zhs"` 是**语言文件夹/语言码**（ISO 639-2 三字母码，见 2.3 与 `Adding-Cards` 摘要）。

本地化子页清单：Ancient Dialogue、DisplayVar、Dynamic Variable Tooltips、In-Code Localization、Simplified Localization。

---

## 4. Simplified Localization（`docs/localization/simplified-loc.html`）

### 4.1 开关方式（两种）

原文：“Mods can use simplified localization shortcuts by either opting their entire mod's localization in or by starting a localization entry with `#`. If you want to start a description with `#`, use `##` which will disable SimpleLoc and leave just one `#`.”

整个 Mod 全量开启：

```csharp
SimpleLoc.EnableSimpleLoc(ModId);
```

> 原文明确 **不推荐**：“but this is not _recommended_. It will result in many strings being processed unnecessarily.”
> **实践建议**：**逐条**用 `#` 前缀开启，只让需要简写的字符串走 SimpleLoc；全局开启会让所有字符串都过一遍解析器。

### 4.2 格式化语法（原文逐条）

- `!Var!` → `{Var:diff()}`
- `@Var@` → `{Var:inverseDiff()}`
- 简写变量名映射（原文代码块）：

```csharp
        { "D", "Damage" },
        { "CD", "CalculatedDamage" },
        { "B", "Block" },
        { "CB", "CalculatedBlock" },
        { "C", "Cards" },
        { "E", "Energy" },
        { "H", "Heal" }
```

- `*Word` → `[gold]Word[/gold]`。高亮在空白或“词”（符号）结束时终止；可用 `*Wo*rd` → `[gold]Wo[/gold]rd` 显式控制高亮范围。
- `(plural)`：若最近的变量为复数则显示该内容。例：`Draw !C! card(s).` → `Draw {Cards:diff()} card{Cards:plural:|s}.`
- `-text-`：卡牌**升级时移除**；`+text+`：卡牌**升级时加入**；两者合用 `-old-+new+` 生成合并描述。
- `[EEE]`：按 `E` 的个数生成**固定数量**的能量图标；`[E?]`：按 `Energy` 变量生成能量图标。

> **为什么用/什么时候用**：写卡牌描述时，`!D!`、`*Word`、`-old-+new+`、`[E?]` 能覆盖 90% 的样板；手写 `{Damage:diff()}` 容易拼错且升级文本要写两份。代价是**可读性**——过量的简写会让译者（以及未来的自己）难以维护，所以官方推荐逐条 `#` 开启。

---

## 5. In-Code Localization（`docs/localization/code-loc.html`）

原文要点：

- 在模型类上实现 `ILocalizationProvider` 即可在代码里定义本地化。
- 原文警告：“while this may be more convenient for the developer, it will make the work of translators more difficult.”
- **所有 custom model 类已经实现了 `ILocalizationProvider`**，通过 override `Localization` 方法使用。
- 加载时机：“This localization is loaded after the model database is initialized, and is **not dynamically updated** (may be changed in the future).” → **改代码里的本地化必须重启游戏**，热重载不生效。
- 本地化会被加入“基于模型类型”的本地化表，但可用 `LocTable` 指定表。
- BaseLib 提供 utility record 类来快速定义特定类型的本地化。

最基本的写法：

```csharp
    public override List<(string, string)> Localization => new PowerLoc(
        "Power Name", 
        "Description", 
        "Smart Description");
```

按语言分支：

```csharp
    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    { 
        "zhs" => new CardLoc("zhs", "zhs description"), 
        _ => new CardLoc("default", "description") };
```

> **何时用**：原型期、或只有一两种语言且不想维护 json 时；`PowerLoc` / `CardLoc` 这类 record 把“哪个字段是名字、哪个是描述、哪个是 smart description”的顺序固定下来，省掉手写 key。
> **何时不要用**：要发给社区/要多人翻译的 Mod——json 才是协作友好的形态（译者不需要编译工程）。

---

## 6. DisplayVar（`docs/localization/display-var.html`）

原文：“`DisplayVar` is a `DynamicVar` class you can use to add arbitrary processed text to the description of any model that supports dynamic variables.”

```csharp
//A variable that would allow you to show 10x another variable's value in description.
new DisplayVar<ModelType>("key", (model) => (model.GetDynamicVar("Something").IntValue * 10).ToString())
```

> **何时用**：描述里要显示的值**不是**某个已存在的 `DynamicVar` 的裸值，而是它派生出来的文本（倍率、拼接、条件文案）。因为它本质仍是 `DynamicVar`，所以自动获得 `{key:diff()}` 之类的格式化和升级差异高亮。

---

## 7. Dynamic Variable Tooltips（`docs/localization/var-loc.html`）

### 7.1 机制

- BaseLib 支持把本地化**挂到某个 dynamic variable 上**，从而给任何带该变量的卡牌加 tooltip。
- 本地化放 **`static_hover_tips.json`**，key 为：

```
MODNAME-VAR_NAME.title
MODNAME-VAR_NAME.description
```

- 挂载方式：在 `DynamicVar` 实例上调用 `WithTooltip()`——可在自定义 `DynamicVariable` 类的构造函数里做，也可在定义卡牌 canonical variables 时做。

### 7.2 三种 key 推导（原文代码）

```csharp
namespace BaseLib.Cards.Variables;

public class PersistVar : DynamicVar
{
    public const string Key = "Persist";

    public PersistVar(decimal persistCount) : base(Key, persistCount)
    {
        this.WithTooltip();
        //Localization key BASELIB-PERSIST
    }
```

```csharp
namespace BaseLib.Cards;

//When using DynamicVar directly a prefix cannot be determined, and so there will not be one.
public class ExampleOne : CustomCard(args)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [ new DynamicVar("Name", 6).WithTooltip() ];
    //Localization key NAME

public class ExampleTwo : CustomCard(args)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [ new DynamicVar("Name", 6).WithTooltip("LocKey") ];
    //Localization key LocKey
```

> ⚠️ 原文这两段代码块的括号**本身就不完整**（`ExampleOne` 的花括号未闭合，`WithTooltip("LocKey")` 前缺 `]`），已按抓取原文保留，未修正。

### 7.3 示例本地化（原文）

```json
  "BASELIB-PERSIST.title": "Persist",
  "BASELIB-PERSIST.description": "This card returns to your hand the first {Persist:cond:>1?[blue]{Persist}[/blue] |}{Persist:plural:time|times} it is played each turn.",
```

### 7.4 重要限制

原文：“tooltips generated this way will ONLY have access to their own variable. So in this case, the Persist variable is the only one that can be used inside this tooltip.”

> 即 tooltip 文案里**不能引用同卡的其他变量**。要在 tooltip 里显示跨变量内容，只能改用第 6 节的 `DisplayVar`（把结果做成一个变量），或在卡牌描述里写。
> **何时用**：给“带数字的关键词”做 tooltip（如 `Persist 2`、`Summon 3`）。而**无数字**的关键词应当走第 8 节的 `CardKeyword`。

---

## 8. Custom Enums + Keywords（`docs/utilities/enums.html`）

### 8.1 基本机制

原文：“By marking a static field of an enum type with the `[CustomEnum]` attribute, a new value will be assigned to it at runtime.”

```csharp
    [CustomEnum]
    public static CardTag MyNewTag;  // generates a new CardTag value
```

```csharp
    [CustomEnum]
    public static StaticHoverTip Mechanic;  // generates a new StaticHoverTip value
```

约束（原文）：

- 字段可定义在**任何类**里，但必须是 `public static`。
- “A `readonly` field may fail to be set properly.” → **不要加 `readonly`**（因为运行时才写入值）。
- 字段命名应体现该值的语义。

**引用规则（极容易踩坑）**：不要用枚举类型名去引用，而要用**定义该字段的类名**：

```csharp
    CardTag.MyNewTag      // wrong

    MyClassName.MyNewTag  // correct, assuming the class you made is called MyClassName
```

> **为什么**：C# 里真正的枚举没有这个成员，`[CustomEnum]` 是靠反射在启动时把“新造的值”塞进那个静态字段；用 `CardTag.` 引用在编译期就会失败（或者拿到未初始化的枚举默认值 0）。

几类特殊枚举有额外功能：`StaticHoverTip`、`CardKeyword`、`CardPile`。

### 8.2 Static Hover Tips

- 定义好后必须补本地化：需要 `title` 与 `description` 两条，ID 为 `MODPREFIX-HOVERTIP_NAME`。
- 放在 **`static_hover_tips.json`**。

### 8.3 Keywords（`CardKeyword`）

原文的关键差异说明：

> “`CardKeyword` enum in Slay the Spire 2 is **not** the same as Slay the Spire 1's keywords, which encompassed all highlighted text that would generate a tooltip. In Slay the Spire 2, `CardKeyword` is exclusively for **single words that affect card behavior and don't have an associated number**. So `Sly` is a `CardKeyword`, but `Summon` is not. If you need a word with an associated number, see [Dynamic Variable Tooltips] instead. The tooltips for powers (buffs and debuffs) are generated based on the power itself using `HoverTipFactory`.”

- 本地化：`title` + `description`，ID 为 `MODPREFIX-KEYWORD_NAME`，文件 **`card_keywords.json`**。
- **自动插入卡牌文本**：basegame 对自家所有 `CardKeyword` 都这么做，所以卡牌本地化文本里**不写** `Exhaust` / `Sly`——它们由系统自动加到带该关键词的卡上。自定义关键词要自动插入，在 `[CustomEnum]` 之后再打 `[KeywordProperties]`：

```csharp
    [CustomEnum, KeywordProperties(AutoKeywordPosition.Before)]
    public static CardKeyword Keyword;
```

- 若想让关键词的 ID 与变量名不同，可以给 `CustomEnum` 传一个名字（原文：“If you want the keyword's ID to be different from the variable name, you can pass a name to the `CustomEnum` attribute.”）。

> **为什么自动插入很重要**：这意味着**卡牌描述里千万不要手写关键词文字**，否则会出现“Exhaust Exhaust”这类重复。

### 8.4 Card Piles（未完成测试）

原文：“Adding a card pile is not fully tested and may still have some issues, which is why it does not currently have a dedicated page.”

步骤：

1. 新建类继承 `CustomPile`（仓库路径 `Abstracts/CustomPile.cs`）。
2. 类内为 `CardPile` 枚举定义一个 `CustomEnum`，并传给基类构造函数。
3. 实现/override `CustomPile` 中定义的方法 → 得到一个可用 `CardPileCmd` + 该枚举值搬运卡牌的功能性牌堆。
4. 视觉不在 `CustomPile` 处理范围内——除了“卡牌进出该堆位置”的位移动画（前提是牌堆不常驻显示、不需要特殊转场）。
5. 战斗中取实例：`CustomPiles.GetCustomPile(combatState, pileType)`。

> ⚠️ 页面未说明：自定义牌堆的 UI 该怎么加（需自行参照 `AddedNode` / 场景相关页面）。

---

## 9. Mod Configuration（`docs/utilities/config.html`）

### 9.1 三步接入

原文：“Mods that want customizable config options can register a config with BaseLib.”

**第一步**：定义类，继承 `SimpleModConfig`。

```csharp
internal class MyModConfig : SimpleModConfig {

}
```

**第二步**：每个配置项写一个 **static** 属性，赋的值就是默认值。

```csharp
internal class MyModConfig : SimpleModConfig {
    public static bool RandomExplosions { get; set; } = true;
    public static int ExplosionSize { get; set; } = 80;
}
```

**第三步**：注册（在 Mod 初始化器里，**越靠前越好**）。

```csharp
public static void Initialize() {
    ModConfigRegistry.Register(ModId, new MyModConfig());
    ...
}
```

原文承诺：“This is all you need to do in order to have BaseLib load and save your configuration data automatically, as well as create a configuration UI.”

访问方式：因为是 static 属性，随处可用，如 `MyModConfig.ExplosionSize`。

配置界面位置：**主菜单的 Mod Configuration**（默认在主菜单，也在 Settings 下）。

> **为什么这样做**：配置读写 + UI 生成 + 持久化全部由 BaseLib 承担，Mod 作者只声明“有哪些键、默认值是什么”。**务必在初始化最前面注册**，否则后续代码读到的还是 C# 默认值而不是玩家存档值。

### 9.2 配置界面的本地化

- 每个属性在配置界面上的名字：`settings_ui.json` 中的 `MODNAME-PROPERTY_NAME.title`
- 配置页标题：`MODNAME.mod_title`
- 同样的转换也适用于 `[ConfigSection("SectionName")]` 的分节名、按钮标签等。

```json
{
  "RANDOMEXPLOSIONS.mod_title": "Random Explosions",
  "RANDOMEXPLOSIONS-RANDOM_EXPLOSIONS.title": "Enable Random Explosions",
  "RANDOMEXPLOSIONS-EXPLOSION_SIZE.title": "Explosion Size"
}
```

注意这里的**命名转换规律**：C# 属性 `RandomExplosions` → key 中的 `RANDOM_EXPLOSIONS`（PascalCase → UPPER_SNAKE_CASE），前缀是 Mod 名的大写形式 `RANDOMEXPLOSIONS`。`[ConfigSection("SectionName")]` 也走同一套（示例注释里给出 `RANDOMEXPLOSIONS-EXPLOSION_SETTINGS.title`）。

### 9.3 自动 UI 的类型映射

| Type | Generates |
|---|---|
| `bool` | Checkbox |
| Any enum | Dropdown |
| `int`, `float`, `double` | Slider |
| `string` | LineEdit |
| `Color`, or `[ConfigColorPicker]` string | Color picker button |
| Method | Button（见 Advanced） |

原文：“Static properties of other types need to be marked with `[ConfigIgnore]` to avoid a message printed in the console/log.”

> 即：`SimpleModConfig` 子类里**不要**放别的 static 属性，放了就会在日志里刷警告。

### 9.4 Checkbox / Dropdown

```csharp
public static bool SkipNeow { get; set; } = false;

public enum PotionDropRate { Low, Normal, High, Guaranteed }
public static PotionDropRate EnemyPotionDropRate { get; set; } = PotionDropRate.Normal;
```

### 9.5 Slider

“Supports a user-defined range and step (in order: min, max, step), as well as an optional format for the label.”

```csharp
// See https://learn.microsoft.com/en-us/dotnet/standard/base-types/custom-numeric-format-strings
// for formatting details
[ConfigSlider(-20, 20, 1, Format = "{0} HP")]
public static int StartHPOffset { get; set; } = 0;
```

### 9.6 LineEdit

“Supports a user-defined max length, as well as allowed characters (via a preset or custom regex). If the user enters an invalid value and the LineEdit loses focus, it reverts to the most recent valid value.”

```csharp
[ConfigTextInput(TextInputPreset.SafeDisplayName, MaxLength = 16)]
public static string PlayerName { get; set; } = "Player";

[ConfigTextInput(@"[A-Z0-9]+")] // Seeds can technically contain any character, but for the sake of example
public static string ForcedRunSeed { get; set; } = "123456789ABC";
```

### 9.7 Color picker

```csharp
// Attribute optional if the default values are used; these are not the defaults
[ConfigColorPicker(EditAlpha = false, EditIntensity = true)]
public static Color PlayerColor { get; set; } = Color.FromHtml("#30ff50");

// Attribute required for string even with default values
[ConfigColorPicker]
public static string ExplosionColor { get; set; } = "#ff3000ff";
```

原文规则：`string` 类型**必须**加 `[ConfigColorPicker]`，否则会生成 LineEdit；`Color` 类型可省略（用默认参数时）。

### 9.8 其他属性（一整个类，原文代码块）

```csharp
// Enables hover tips for all properties unless the individual property has them disabled
// by marking them with [ConfigHoverTip(false)]. You still need to add localization strings.
[ConfigHoverTipsByDefault]
internal class MyModConfig : SimpleModConfig {
    // Adds a hover tip for just this property, uses .hover.desc and .hover.title (optional) suffixes
    // in localization. Not necessary with [ConfigHoverTipsByDefault] on the class.
    [ConfigHoverTip]
    public static bool RandomExplosions { get; set; } = true;

    // Starts a new collapsible section with the next property/method. Can be localized the same way as
    // properties. For the example mod, this property's text would be defined as:
    // RANDOMEXPLOSIONS-EXPLOSION_SETTINGS.title
    // Set CollapsedByDefault to true if the section should initially be collapsed when the config page opens.
    [ConfigSection("ExplosionSettings")]
    // Use [ConfigSection("ExplosionSettings", CollapsedByDefault = true)]
    // to have the section start collapsed when the config page is opened.
        
    // Only shown if RandomExplosions is enabled above
    [ConfigVisibleIf(nameof(RandomExplosions))]
    public static int ExplosionSize { get; set; } = 80;
    
    // Will keep its value despite Restore Defaults being used (by the user, or via
    // ModConfig.RestoreDefaultsNoConfirm).
    // You can use ModConfig.GetDefaultValue to reset it manually (or, of course, simply set the
    // property value manually).
    // Useful with [ConfigHideInUI] for persistent state, but can be used with visible options as well.
    [ConfigIgnoreRestoreDefaults]
    public static bool PersistentSetting { get; set; } = true;

    // Will be loaded and saved, but not shown in the UI.
    // If you change the value at runtime, call ModConfig.SaveDebounced<MyModConfig>() to ensure that
    // the new value is written to disk.
    [ConfigHideInUI]
    public static int TotalExplosionCount { get; set; } = 0;

    // Won't be loaded, saved or shown in the UI
    [ConfigIgnore]
    public static int UnrelatedStaticProperty { get; set; } = 0;
}
```

属性速查：

| 属性 | 作用 |
|---|---|
| `[ConfigHoverTipsByDefault]`（类级） | 默认给所有属性加悬停提示（仍需写本地化） |
| `[ConfigHoverTip]` / `[ConfigHoverTip(false)]` | 单个属性开关提示；本地化后缀 `.hover.title`、`.hover.desc` |
| `[ConfigSection("Name")]` | 从下一项开始新的可折叠小节；`CollapsedByDefault = true` 控制初始折叠 |
| `[ConfigVisibleIf(...)]` | 条件显示 |
| `[ConfigIgnoreRestoreDefaults]` | “恢复默认值”时保留该值（可配 `ModConfig.GetDefaultValue` 手动重置） |
| `[ConfigHideInUI]` | 照常读写存档，但不在 UI 显示；运行时改动需 `ModConfig.SaveDebounced<MyModConfig>()` |
| `[ConfigIgnore]` | 完全不参与读写与 UI（用于避开“未支持类型”的日志警告） |

> **典型用法**：`[ConfigHideInUI]` + `[ConfigIgnoreRestoreDefaults]` 组合 = 存“累计统计/一次性标记”这类状态型数据（如“是否已提示过新手引导”），它既不该被玩家在 UI 里改，也不该被“恢复默认”清掉。

---

## 10. Advanced Mod Configuration（`docs/utilities/config-advanced.html`）

### 10.1 接管 UI 生成

原文：“If you override `SetupConfigUI` in your `SimpleModConfig` subclass, you can customize the UI further, or even build it entirely from scratch. Calling `base.SetupConfigUI(optionContainer)` is recommended, since it may change in the future.”
“As of **v3.0.8**, `SetupConfigUI` creates a UI for all static properties, adds a Restore Defaults button, and sets up focus neighbors for controller navigation.”

```csharp
public override void SetupConfigUI(Control optionContainer)
{
    // Insert whatever into optionContainer here, and it will be shown in your config UI.
    // Call SetupFocusNeighbors() at the end of SetupConfigUI if you have added or moved controls;
    // that way, controllers will be able to navigate through your UI correctly.

    base.SetupConfigUI(optionContainer);
}
```

### 10.2 手动存/读

```csharp
ModConfig.SaveDebounced<MyModConfig>()
ModConfig.Load<MyModConfig>()
```

“SaveDebounced uses a **1000 ms** debounce delay by default, i.e. if it is called again within 1000 ms, the old request is canceled, and the new replaces it.”

> **为什么用 Debounced**：滑条拖动会连续触发多次写入，debounce 把 N 次磁盘写压成 1 次。

### 10.3 按钮

“Methods (static or instance) marked with `[ConfigButton("ButtonLabel")]` generate buttons in the UI.”
“**Source code order is preserved** for properties as well as methods, so if you want to place a button between two properties, simply define the `[ConfigButton]` method between said properties.”

```csharp
// "HelloWorld" is used for the text on the button, while the method name "ExampleButton" is used
// for the row label; both are localized the same way properties are.
[ConfigButton("HelloWorld")] 
public static void ExampleButton(MyModConfig myConfigInstance, NConfigButton clickedButton,
                                 NConfigOptionRow row)
{
    // All parameters are optional, and can be specified in any order with any name.
    // None of them are needed for this example, but they are kept to show the supported types.
    
    MainFile.Logger.Info("Hello, world!");

    // We can update settings here, too
    // ExplosionSize = 100;
    // ExplosionRate = 0.75;
}

[ConfigButton("ClickMe", Color = "#abcdef")]
public void NonStaticButton() 
{
    MainFile.Logger.Info($"Hello from instance {this}");
}
```

> 注意：按钮**文字**用 `[ConfigButton]` 的参数（示例 `"HelloWorld"`），而**行标签**用方法名（示例 `ExampleButton`），两者都按属性同样的规则本地化。`Color = "#abcdef"` 可给按钮上色。
> 也顺带确认了日志用法：`MainFile.Logger.Info(...)`（`MainFile` 是模板入口类，自带 `Logger`）。

### 10.4 条件显示（含伪标签页）

```csharp
public enum GameTypeEnum { Standard, Hardcore }

public static GameTypeEnum GameType { get; set; } = GameTypeEnum.Standard;

[ConfigSection("StandardOptions")]
[ConfigVisibleIf(nameof(GameType), GameTypeEnum.Standard)]
public static bool FirstStandardOption { get; set; } = true;

[ConfigVisibleIf(nameof(GameType), GameTypeEnum.Standard)]
[ConfigSlider(0, 20)]
public static int SecondStandardOption { get; set; } = 10;

[ConfigSection("HardcoreOptions")]
[ConfigVisibleIf(nameof(GameType), GameTypeEnum.Hardcore)]
public static bool FirstHardcoreOption { get; set; } = true;

[ConfigVisibleIf(nameof(GameType), GameTypeEnum.Hardcore)]
public static bool SecondHardcoreOption { get; set; } = true;
```

用方法做完全自定义判断：

```csharp
[ConfigSection("HardcoreOptions")]
[ConfigVisibleIf(nameof(ShouldShowHardcoreOptions))]
public static bool FirstHardcoreOption { get; set; } = true;

[ConfigVisibleIf(nameof(ShouldShowHardcoreOptions))]
public static bool SecondHardcoreOption { get; set; } = true;

// static is optional here
public bool ShouldShowHardcoreOptions()
{
    return MyModGlobals.MaxBeatenAscension() >= 10 && GameType == GameTypeEnum.Hardcore;
}
```

“主开关”式可见性（一个方法管全部非恒显项）：

```csharp
// Parameter can be PropertyInfo or MethodInfo  instead if you don't need to support both properties
// and methods/buttons with one visibility method
public bool ShouldShowOption(MemberInfo memberInfo)
{
    if (GameType == GameTypeEnum.Standard) 
    {
        if (memberInfo is PropertyInfo propInfo)
            return !propInfo.Name.Contains("Hardcore") && ...;
        else if (memberInfo is MethodInfo methodInfo)
            // Handle button visibility
    }
    else if (...)
}
```

用法：`[ConfigVisibleIf(nameof(ShouldShowOption))]`。

### 10.5 自定义可折叠小节

```csharp
// In an override of SetupConfigUI()
var section = CreateCollapsibleSection("SectionLabel", collapsedByDefault: false);
var content = section.ContentContainer;

content.AddChild(...);
content.AddChild(...);

// "content" is a child of the section, so this is all that's needed
optionContainer.AddChild(section);
```

⚠️ 原文强调的坑：“it's important to add the nodes to the `ContentContainer` node, rather than the section itself: otherwise, the layout will look correct, but the collapse logic will not work.”

### 10.6 运行时改控件（动态滑条范围）

```csharp
// Ensure that the initial max value is AT LEAST the max possible dynamic value, or the user's value will
// get clamped to the slider's initial maximum (100 by default) before you call SetRange!
// The same holds for negative values, as the default minimum is 0.
[ConfigSlider(1, 200)]
public static int DraftPoolSize { get; set; } = 10;

public override void SetupConfigUI(Control optionContainer)
{
    base.SetupConfigUI(optionContainer);

    int totalCustomCardsLoaded = YourMod.GetAllCustomCards().Count;

    // Using % (Godot unique name syntax) is required; if the row is inside a section, it's
    // not a direct child, so GetNode won't find it based on just the name. With % it's found
    // regardless of the nesting.
    var sliderRow = optionContainer.GetNodeOrNull<NConfigOptionRow>($"%{nameof(DraftPoolSize)}");
    if (sliderRow?.SettingControl is NConfigSlider slider)
    {
        // Update the slider limits
        slider.SetRange(1, totalCustomCardsLoaded, 1);
        
        // Make the slider 500 px wide (default is 324 px)
        slider.CustomMinimumSize = new Vector2(500, slider.CustomMinimumSize.Y);
    }
}
```

> 两个硬性注意点：①`[ConfigSlider]` 的初值上限要**不低于**可能的动态上限，否则玩家已存的值会先被夹到默认上限（默认最大 100、最小 0）；②必须用 Godot 的 `%` unique-name 语法取节点，因为行可能不在 `optionContainer` 的直属子级。

### 10.7 插入自定义控件与“恢复默认”按钮位置

```csharp
var resetContainer = optionContainer.GetNodeOrNull<Control>("ResetDefaultsButtonContainer");
if (resetContainer != null) optionContainer.MoveChild(resetContainer, -1);
SetupFocusNeighbors(optionContainer); // Fix controller focus order
```

- 在 `base.SetupConfigUI()` **之前**插入 → 出现在自动生成控件**上方**；**之后**插入 → 落在“恢复默认”按钮**下方**（可用上面的代码把按钮挪回底部）。
- “You should always call `SetupFocusNeighbors(optionContainer)` if you've added or moved controls”——否则手柄无法导航到这些控件；该方法把可聚焦控件串成自上而下的链（首尾成环）。

### 10.8 其他 API 一览（原文）

- `SimpleModConfig` 的 `GenerateOptionsForAllProperties`、`AddRestoreDefaultsButton`、`SetupFocusNeighbors` 三者共同构成整个自动 UI 生成流程。
- `NConfigSlider.SetRange`：运行时改范围。
- `NConfigButton.SetColor`：运行时改颜色。
- `SimpleModConfig` 的 `Create*Option`、`CreateSectionHeader`、`CreateCollapsibleSection`、`CreateDividerControl`：创建单行（含布局）。
- `ModConfig` 的 `CreateRaw*Control`：创建**无布局、无标签、无悬停提示**的裸控件。

---

## 11. 关键结论（工程结构 / 本地化 / 构建）

1. **一个 Mod = 三件套 `ModName.json` + `ModName.dll` + `ModName.pck`**，其中 `id`（= 项目名 = manifest 文件名）决定 dll/pck 的文件名，改动会导致加载失败。三者放入 `Slay the Spire 2/mods/`（本地）或创意工坊目录。
2. **工程分层**：`ModName/`（pck 资源根，含 `localization/`、`images/`、`mod_image.png`）+ `ModNameCode/`（`MainFile.cs` 等 C#）+ `ModName.csproj` / `ModName.json` / `ModName.sln`。创建解决方案必须“Put solution and project in same directory”。
3. **本地化目录规则**：`<资源根>/localization/<ISO 639-2 语言码>/<表名>.json`（如 `localization/eng/cards.json`、`localization/zhs/...`）；Mod 的 json 与 basegame **合并**而非替换。用 `DefaultLoc.Set(ModId, "zhs")` 设兜底语言。
4. **key 生成规则统一是“前缀 + 全大写蛇形名 + 后缀”**：`MODNAME-PROPERTY_NAME.title`（配置项）、`MODNAME.mod_title`（配置页标题）、`MODPREFIX-KEYWORD_NAME`（关键词，`card_keywords.json`）、`MODPREFIX-HOVERTIP_NAME`（静态提示，`static_hover_tips.json`）、`MODNAME-VAR_NAME.title/.description`（动态变量 tooltip，`static_hover_tips.json`）。缺 key 只报错不崩溃。
5. **构建必须用与游戏版本一致的 MegaDot/Godot 导出 pck**，否则游戏不加载；调试靠开发者控制台（`~`/`` ` ``/`*`/`'`/`Shift+8`）+ `showlog`（BaseLib 提供）+ `open logs`，日志在 `%APPDATA%\SlayTheSpire2\logs\godot.log`。
6. **配置系统 = 静态属性 + 自动 UI**：继承 `SimpleModConfig` → 声明 `public static` 属性（值即默认值）→ 初始化最前面 `ModConfigRegistry.Register(ModId, new MyModConfig())`；读写/存档/UI 全自动。

## 12. 不确定项 / 待补

- ⚠️ **GitHub wiki 无法直连**（见第 0 节），第 2 节的 csproj 路径属性清单、`publish` 具体命令、模板是否自动拷贝产物到 `mods/`、BaseLib 在 manifest `dependency` 中的确切 id —— 均**未能从官方原文确认**。建议下一步：在能访问 github.com 的环境重抓 `Setup`、`Modding-Basics`、`Testing-and-Debugging`、`Adding-Cards` 四页，或直接读本机 `ModTemplate` 生成的 csproj / json 注释（最可靠）。
- ⚠️ 页面未说明：`DefaultLoc.Set` 的第二参数除语言码外是否接受枚举/常量；多语言缺省链的具体回退顺序（只说明 basegame 默认回退英文）。
- ⚠️ 页面未说明：`SimpleLoc` 的 `#` 前缀与 json 表名/键名大小写是否有额外约定。
- ⚠️ 页面未说明：`CustomEnum` 在**存档跨版本**时的稳定性（运行时重新分配值，旧存档里的枚举值是否会错位）。
- ⚠️ 页面未说明：`CustomPile` 的 UI/视觉接入方式（官方亦称该功能“not fully tested”）。
- 原文代码块中的**括号不完整**之处（第 7.2 节的 `ExampleOne` / `ExampleTwo`）已按原样保留，不要照抄。
