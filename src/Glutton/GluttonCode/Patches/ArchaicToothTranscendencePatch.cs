using System.Collections.Generic;
using Glutton.Cards;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Glutton.Patches;

/**
 * 【为什么需要这个补丁】
 *
 * 设计稿 v5 的「鉴赏」是初始卡「品尝」的先古版本，用户指定它由先古之民「欧罗巴斯」给予。
 * 欧罗巴斯的先古遗物「先古之牙」（`ArchaicTooth`）机制是：
 *
 *   1. `SetupForPlayer` 里 `player.Deck.Cards.FirstOrDefault(c => TranscendenceUpgrades.ContainsKey(c.Id))`
 *      —— 在玩家牌组里找一张"有先古升级形态"的初始卡；
 *   2. 找到了就把 `StarterCard` / `AncientCard` 存进遗物，拿到遗物时 `CardCmd.Transform` 把它换掉。
 *
 * 而 `TranscendenceUpgrades` 是**原版私有静态表**，只登记了 6 个原版角色的初始卡：
 * 痛击→破击、中和→压制、解限→护佑、陨星→流星雨、双重释放→四重释放、愚者射击→神圣射击。
 * 没有「品尝」，于是贪食拿到先古之牙时 `SetupForPlayer` 返回 false，那个选项根本不会出现。
 *
 * 【修法】
 * 该表是「每次访问都新建一个字典」的静态属性，所以在 getter 上挂 Postfix，
 * 往 `__result` 里补一对「品尝 → 鉴赏」即可，不碰原版数据。
 *
 * 【附带效果】
 * `ArchaicTooth.TranscendenceCards`（公开静态列）也会包含「鉴赏」，
 * 而「尘封魔典」（`DustyTome`）在挑先古卡时明确排除这张表里的卡 ——
 * 于是尘封魔典只会给「暴食者」，欧罗巴斯只会给「鉴赏」，两张先古卡不会串味。
 */
[HarmonyPatch(typeof(ArchaicTooth), "get_TranscendenceUpgrades")]
public static class ArchaicToothTranscendencePatch
{
    private static void Postfix(ref Dictionary<ModelId, CardModel> __result)
    {
        __result[ModelDb.Card<Taste>().Id] = ModelDb.Card<Appreciation>();
    }
}
