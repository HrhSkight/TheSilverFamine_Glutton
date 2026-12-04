using System.Collections.Generic;
using System.Reflection;
using Glutton.Relics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Glutton.Patches;

/**
 * 【为什么需要这个补丁】
 * 「欧罗巴斯之触」(TouchOfOrobas) 把初始遗物换成升级版，靠的是它里面一张**私有静态硬编码表**：
 *
 *     private static Dictionary<ModelId, RelicModel> RefinementUpgrades => new()
 *     {
 *         { ModelDb.Relic<BurningBlood>().Id,  ModelDb.Relic<BlackBlood>() },
 *         ... 一共 6 条，正好是原版 6 个角色各一条
 *     };
 *
 * GetUpgradedStarterRelic() 查不到就 `return ModelDb.Relic<Circlet>().ToMutable()`（头环 = 占位）。
 * 所以 v5 设计的「银质刀叉 → 至纯银滴」根本走不到：事件选项会出现（因为 SetupForPlayer 只要求
 * 玩家有一件 Starter 稀有度遗物），但换出来的是一枚头环。
 *
 * 【做法】
 * 这张表是**每次访问都 new 一个**的属性（没有缓存字段），所以 Postfix 往返回值里补一条即可，
 * 不需要反射改私有字段，也不会和其它 mod 抢同一份字典实例。
 */

[HarmonyPatch]
public static class TouchOfOrobasRefinementPatch
{
    [HarmonyTargetMethod]
    private static MethodBase TargetMethod()
    {
        PropertyInfo? property = typeof(TouchOfOrobas).GetProperty(
            "RefinementUpgrades", BindingFlags.NonPublic | BindingFlags.Static);
        return property?.GetGetMethod(nonPublic: true)!;
    }

    [HarmonyPostfix]
    private static void Postfix(ref Dictionary<ModelId, RelicModel> __result)
    {
        if (__result is null) return;

        // 银质刀叉（初始）→ 至纯银滴（先古），v5「角色设定」的初始遗物组。
        __result[ModelDb.Relic<SilverForkKnife>().Id] = ModelDb.Relic<PureSilverDrop>();
    }
}
