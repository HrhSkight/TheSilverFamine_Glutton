using System.Reflection;
using Godot;
using Godot.Bridge;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace Glutton;

/// <summary>
/// Mod 入口。BaseLib 通过 [ModInitializer] 反射调用 Initialize。
/// ModId 必须与 manifest 的 id、dll/pck 文件名、mods 下的目录名一致。
/// 显示名「银之灾荒-贪食」只写在 manifest 的 name 字段与本地化文本里，不参与任何路径。
/// </summary>
[ModInitializer(nameof(Initialize))]
public partial class MainFile : Node
{
    public const string ModId = "Glutton";

    /// <summary>pck 内资源根（PckPacker 用项目名做 res:// 前缀）。</summary>
    public const string ResPath = "res://" + ModId;

    public static MegaCrit.Sts2.Core.Logging.Logger Logger { get; } = new(ModId, LogType.Generic);

    public static void Initialize()
    {
        var assembly = Assembly.GetExecutingAssembly();
        ScriptManagerBridge.LookupScriptsInAssembly(assembly);
        // 补丁本身不能成为"游戏更新就整个 mod 加载失败"的单点：
        // PatchAll 在目标方法被改名/删除时会抛 HarmonyException，这里降级为一条警告。
        try
        {
            new Harmony(ModId).PatchAll();
        }
        catch (Exception ex)
        {
            Logger.Warn($"[Glutton] Harmony PatchAll failed, mod continues without patches: {ex.Message}");
        }
        Logger.Info("[Glutton] initialized");
    }
}
