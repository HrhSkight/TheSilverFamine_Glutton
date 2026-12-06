using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Api;

/**
 * 【实现思路】"造一张牌 / 把它送进某个牌堆"的唯一出口。
 *
 * 为什么需要它（v0.9.4 收口）：
 *   以前每张卡各写一遍 `combatState.CreateCard<T>(Owner)` → 改关键词 → 加堆，
 *   于是出现了两类反复踩的坑：
 *   1) 忘了实例化：直接把手牌/牌库里的**规范原型**交给加牌命令，
 *      `CardModel.Owner` 的 getter 一 `AssertMutable()` 就抛
 *      `CanonicalModelException`，异常被出牌流程吞进日志 → 卡面正常、加牌静默丢失。
 *   2) 关键词用 `AddKeyword`（纯改数据）加了，但牌已经在手牌上显示，
 *      "保留/虚无"徽章要等下次重绘才出现。
 *   本类把这两步收进来：一定先造实例，关键词一律走 `CardCmd.ApplyKeyword`
 *   （= AddKeyword + 刷新桌面上的那张牌），调用方不再有"要不要实例化"的选择。
 *
 * 注意：本类只负责"造牌 + 进堆"，升级、改费用、改数值等仍由调用方自己决定，
 * 因为它们的时机各不相同（有的必须进堆前改，有的必须进堆后改）。
 */
public static class CardGift
{
    /// <summary>
    /// 造一张新实例（战斗内）。给出关键字则一并加上。
    /// </summary>
    public static CardModel Create<T>(Player player, params CardKeyword[] keywords) where T : CardModel
    {
        CardModel card = CombatOf(player).CreateCard<T>(player);
        return WithKeywords(card, keywords);
    }

    /// <summary>
    /// 按给定规范模型造一张新实例（战斗内）。适用于"从随机池里挑出来的是原型"的场景。
    /// </summary>
    public static CardModel Create(Player player, CardModel canonical, params CardKeyword[] keywords)
    {
        CardModel card = CombatOf(player).CreateCard(canonical, player);
        return WithKeywords(card, keywords);
    }

    /// <summary>造一张牌并送进手牌（最常用）。</summary>
    public static async Task<CardModel> GiveToHand<T>(Player player, params CardKeyword[] keywords) where T : CardModel
    {
        CardModel card = Create<T>(player, keywords);
        await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
        return card;
    }

    /// <summary>已经造好的实例 → 进指定牌堆（默认手牌），可选补关键词。</summary>
    public static async Task<CardModel> Give(Player player, CardModel card, PileType pile = PileType.Hand,
        params CardKeyword[] keywords)
    {
        WithKeywords(card, keywords);
        await CardPileCmd.AddGeneratedCardToCombat(card, pile, player);
        return card;
    }

    private static ICombatState CombatOf(Player player) =>
        player.Creature?.CombatState
        ?? throw new InvalidOperationException("[Glutton] 造牌失败：该玩家不在战斗中（CombatState 为空）。");

    private static CardModel WithKeywords(CardModel card, CardKeyword[] keywords)
    {
        // CardCmd.ApplyKeyword = AddKeyword + 刷新桌面上的那张牌；用它是为了"牌已在手牌"的情况
        // 也能立刻看到徽章，而不仅仅是改了数据。
        if (keywords.Length > 0) CardCmd.ApplyKeyword(card, keywords);
        return card;
    }
}
