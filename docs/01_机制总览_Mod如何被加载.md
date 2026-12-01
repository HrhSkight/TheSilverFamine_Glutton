# 01 · 机制总览：一个 Mod 是如何被游戏加载并生效的

本文回答三个问题：**Mod 由什么组成**、**游戏在哪一步把它读进来**、**读进来之后内容/资源/文本分别怎么接入**。
依据：`data_sts2_windows_x86_64\sts2.dll`（v0.114.0）反编译源码（`_reference\sts2_decompiled\`）+ `sts2.xml` 官方 XML 注释。

---

## 1. 三个文件，一个 id

一个 Mod 是一个**目录**，里面最多三个文件：

```
mods/我的Mod/
├── 我的Mod.json      ← 清单（manifest），必须有
├── 我的Mod.dll       ← 代码，纯资源 Mod 可以没有
└── 我的Mod.pck       ← 资源（本地化 json、图片、场景），纯代码 Mod 可以没有
```

文件名由清单里的 `id` 决定。`ModManager` 的实际取法是死板的字符串拼接：

```csharp
// ModManager.cs:947
string text2 = Path.Combine(mod.path, modId + ".dll");
if (mod.manifest.hasDll && TestMode.IsOff)   // 加载 dll
// ModManager.cs:969
string text3 = Path.Combine(mod.path, modId + ".pck");
if (!ProjectSettings.LoadResourcePack(text3)) // 加载 pck
```

> **实践含义**：改 `id` 就要同步改文件名，否则游戏找不到 dll/pck，而且**通常只报一行错、Mod 静默不生效**。目录名本身随意（本机已有的 Mod 就用了带空格、带中文的目录名）。

### 清单字段（`ModManifest` record）

| 字段 | 必须 | 说明 |
|---|---|---|
| `id` | ✅ | 唯一 ID，**同时是 dll/pck 的文件名**，也是 `res://` 资源前缀 |
| `name` | ✅ | 游戏内显示的 Mod 名 |
| `author` / `description` / `version` | 建议 | 描述信息 |
| `has_dll` / `has_pck` | ✅ | 必须与实际文件一致，写错则不加载 |
| `dependencies` | 有依赖时 | 数组，元素 `{"id": "...", "min_version": "..."}` |
| `affects_gameplay` | 建议 | 是否影响玩法（联机/成就判定用） |
| `min_game_version` | 建议 | 低于此版本游戏会提示 |
| `pck_name` | 少见 | 少数 Mod 用它显式指定 pck 名 |

依赖写法实例（本机已装 Mod 的真实清单）：

```json
// BaseLib 自己
{"id":"BaseLib","version":"v3.4.9","has_pck":true,"has_dll":true,
 "dependencies":[{"id":"BaseLibCompatibilityHelper","min_version":"0.0.0"}]}

// 一个用了 BaseLib 的角色 Mod（LittleWizard）
{"id":"LittleWizard","version":"v1.2.7","has_pck":true,"has_dll":true,
 "dependencies":[{"id":"BaseLib","min_version":"3.4.8"}],"affects_gameplay":true}
```

> 注意 BaseLib 的依赖 id 就是字符串 **`"BaseLib"`**（不是创意工坊数字 id）；RitsuLib 的 id 是 **`"STS2-RitsuLib"`**。

---

## 2. 加载顺序（按 `ModManager` 实际执行顺序）

```
ModManager.Initialize()
 ├─ 扫描 mods\ 与 workshop\content\2868840\ 下的 Mod 目录
 ├─ 读 manifest → 建 Mod 对象 → 依赖排序
 ├─ 对每个 Mod：LoadResourcePack(pck)  → 资源先进 res:// 虚拟文件系统
 ├─ 对每个 Mod：Assembly.LoadFrom(dll)
 ├─ 对每个 Mod 的程序集：
 │    ├─ 有 [ModInitializer] → 调用你指定的静态方法
 │    └─ 没有                → new Harmony(author + "." + id).PatchAll(assembly)
 ├─ ModelDb.Init()             ← 扫描所有程序集，实例化全部 AbstractModel
 ├─ LocManager 加载本地化（含 mod 的 json，合并进本体表）
 └─ ... 之后游戏才允许"内容被访问"
```

关键的**两条硬约束**：

1. **`[ModInitializer]` 与 `Harmony.PatchAll` 是二选一**：
   打了 `[ModInitializer("Initialize")]`，游戏就只调你的方法，**不会**自动 `PatchAll`。你的方法里要自己 `new Harmony(ModId).PatchAll(Assembly.GetExecutingAssembly())`。
   没打，游戏自动帮你把所有 `[HarmonyPatch]` 打上，但你也没有入口去注册别的东西。
   > 结论：**永远用 `[ModInitializer]`**，需要 Patch 就自己在里面 PatchAll。

2. **`ModManager.Initialize()` 必须早于一切内容访问**。官方 XML 注释原文：*"Initialize must be called as early as possible, so that ModelDb, LocManager etc. pick up mod changes."*

---

## 3. 内容（卡牌/能力/遗物…）是怎么注册的：`ModelDb` 扫描

StS2 没有"注册表 API"，它是**约定式发现**：

```csharp
// ModelDb.cs
public static IEnumerable<Type> AllAbstractModelSubtypes =>
    AbstractModelSubtypes.All.Concat(ReflectionHelper.GetSubtypesInMods<AbstractModel>());

public void Init(Type[]? injectedModelTypes = null) {
    foreach (Type type in AllAbstractModelSubtypes) {
        ModelId id = GetId(type);
        AbstractModel value = (AbstractModel)Activator.CreateInstance(type);
        _contentById[id] = value;
    }
}
```

于是：

- **写一个 `class Strike2 : CardModel` 就自动被注册**，不需要任何 `Add` 调用 —— 只要它**非抽象、有公共无参构造**、且编译进 mod 的 dll。
- **ID = 类名 slug**：`GetEntry(type) = StringHelper.Slugify(type.Name)`；类别 = 继承链上第一个直接派生自 `AbstractModel` 的类名（`CardModel` → `cards`）。
  → **类名是全 Mod 全局唯一键**。两个不同 Mod 都有 `MyCard` 类会撞 ID，后加载的会把先加载的覆盖掉。
  → 命名务必加前缀，例如 `LwmsFireball`（`Lwms` = 本 Mod 前缀）。
- 取用：`ModelDb.Card<T>()`、`ModelDb.Power<T>()`…… 找不到抛 `ModelNotFoundException`。

### 池（Pool）是另一回事

卡池/遗物池/药水池决定"这张卡出现在哪个角色的奖励里"。`CardPoolModel` 的构造方式是：

```csharp
// CardPoolModel.cs
public virtual IEnumerable<CardModel> AllCards {
    get {
        _allCards = GenerateAllCards();
        _allCards = ModHelper.ConcatModelsFromMods(this, _allCards).ToArray();  // ← 收集 mod 卡
        return _allCards;
    }
}
```

`ModHelper.AddModelToPool<TPool, TModel>()` 把"mod 卡 → 池"的映射记在一个静态表里，等 `AllCards` 第一次被访问时合并，**合并之后表就被冻结**：

```csharp
throw new InvalidOperationException(
  $"Tried to add model {modelType} to pool {poolType}, but it's too late! You must add content before the game is initialized.");
```

> **实践含义**：所有 `AddModelToPool` 必须在初始化器里、且在**任何东西去读 `AllCards` 之前**做完。放晚了就是这句异常。用 BaseLib 的 `[Pool(typeof(XxxCardPool))]` 特性更安全（它在模型构造期就完成登记）。

---

## 4. 文本（本地化）怎么接入：合并

`LocManager.LoadTablesFromPath(language)` 的逻辑：

1. 先递归加载 `eng` 作为兜底；
2. 遍历本体语言目录下所有 `.json`，每张表建一个 `LocTable(文件名, 字典, fallback)`;
3. 再对每张表调用 `ModManager.GetModdedLocTables(language, 表名)`，把 mod 的同名表 `MergeWith` 进来。

`GetModdedLocTables` 拼的路径是：

```csharp
$"res://{mod.manifest.id}/localization/{language}/{file}"
```

> **两个直接结论**：
> 1. pck 内部**必须以 `<id>/` 为根**（Godot 的 `res://` 就是 pck 根）；即 pck 里要有 `我的Mod/localization/zhs/cards.json`。
> 2. 表名必须与本体一致（`cards` / `card_keywords` / `powers` / `relics` / `potions` / `characters` / `ancients` / `static_hover_tips`），**后缀 `.json` 由游戏补**，你不用管。
> 3. 是**合并**：你只写自己那几条 key，本体表不受影响。这也意味着**想覆盖本体文本是另一套做法**（BaseLib 的 `DescriptionOverrides` / 直接改 key 冲突）。

---

## 5. 资源（图片/场景）怎么找：路径是算出来的

模型类的贴图路径是**按约定拼**的，不是配的。以卡牌为例（`CardModel.cs`）：

```csharp
public virtual string PortraitPath =>
    ImageHelper.GetImagePath($"atlases/card_atlas.sprites/{Pool.Title.ToLowerInvariant()}/{Id.Entry.ToLowerInvariant()}.tres");
protected virtual string PortraitPngPath =>
    ImageHelper.GetImagePath($"packed/card_portraits/{Pool.Title.ToLowerInvariant()}/{entry}.png");
```

`ImageHelper.GetImagePath(相对路径)` 会同时尝试本体与各 Mod：先找本体资源，再遍历 mod 的 `res://<modid>/images/<相对路径>`。

> **实践含义**：你能靠"类名 + 池名"推算出该放哪张图。所以**类名一旦定了就别改**，否则图全丢。
> 用 BaseLib 时更省事：`CharModCard` 之类的基类把 `PortraitPath` 改成读 `res://<id>/images/cards/<entry>.png`，并带"文件不存在就回退到通用占位图"的日志——这就是为什么模板不塞图也能跑起来。

---

## 6. `pck` 到底是什么

Godot 的 pack 文件。头部实测（本次构建产物）：

```
47 44 50 43   "GDPC"     magic
03 00 00 00   pack 格式版本 3
04 00 00 00   4            引擎主版本
05 00 00 00   5            引擎次版本
01 00 00 00   1            引擎补丁版本  → 4.5.1
```

后面是文件表（路径 hash + 偏移 + 长度）。游戏用 `ProjectSettings.LoadResourcePack()` 挂载它，挂载后 pck 内路径即 `res://...`。

> **为什么版本号必须是 4.5.1**：游戏用的是 Mega Crit 定制的 Godot 4.5.1。**引擎版本比游戏新的 pck 不会被加载**，这是社区最常见的"编译成功但游戏里没反应"。
> 好消息：`BSchneppe.StS2.PckPacker` 直接产出 4.5.1 格式，**不需要装 Godot**（见 [09_可行性验证报告](09_可行性验证报告.md)）。

---

## 7. 运行期模型：Modded 存档是独立的一套

首次启用 Mod 时游戏会弹警告，之后切换到 **Modded 模式**：

- 存档、成就、排行榜全部换一套（原版存档不受影响）；
- `ModManagerState` 里有 `Skipped` 状态，条件是命令行带 `nomods`；
- `affects_gameplay: true` 的 Mod 会影响联机兼容判定。

开发期这意味着：**你调出来的卡牌/角色不会污染正常存档**，可以放心测试。

---

## 8. 调试入口

| 手段 | 做法 |
|---|---|
| 开发者控制台 | 游戏中按 `~` / `` ` `` / `*` / `'` / `Shift+8` |
| 命令帮助 | `help`、`help card` |
| 实时日志窗口 | BaseLib 提供的 `showlog`（常驻到退出） |
| 打开日志目录 | 控制台内 `open logs` |
| 日志文件 | `%APPDATA%\SlayTheSpire2\logs\godot.log`（保留最近 5 次启动） |

> **初始化阶段报错优先看日志**：初始化器里抛异常时游戏往往只打一行红字，Mod 直接不出现在列表里。
