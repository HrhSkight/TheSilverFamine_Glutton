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

        // 逐个补丁类单独打，任何一个目标被游戏改掉都只影响它自己。
        // 早先用 PatchAll() 一把梭：只要有一个 [HarmonyTargetMethod] 解析失败就整体抛异常，
        // 于是其余补丁全部失效——这种"静默少打一半补丁"的问题比单个补丁失败难查得多。
        var harmony = new Harmony(ModId);
        int patched = 0;
        int failed = 0;
        foreach (Type type in assembly.GetTypes())
        {
            if (type.GetCustomAttributes(typeof(HarmonyPatch), inherit: true).Length == 0) continue;

            try
            {
                harmony.CreateClassProcessor(type).Patch();
                patched++;
            }
            catch (Exception ex)
            {
                failed++;
                Logger.Warn($"[Glutton] patch {type.Name} failed, skipped: {ex.Message}");
            }
        }
        Logger.Info($"[Glutton] harmony patches applied: {patched}, failed: {failed}");
        Logger.Info("[Glutton] initialized");
    }
}
