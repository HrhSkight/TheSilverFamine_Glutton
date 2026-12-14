using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Relics;

/// <summary>
/// 银质烛台：战斗开始时，将一张随机「银质」卡牌放入你的手中；在这场战斗中它可以被免费打出。
/// </summary>
/// <remarks>
/// 设计稿 v5「角色设定」特殊遗物第 3 条（v4 草案是"每回合首张银质牌 +1 饱食"，v5 已改）。
/// 「免费」用 <see cref="CardEnergyCost.SetThisCombat"/> 实现——只在本次战斗内生效，
/// 战斗结束自动还原，不会污染牌组里的副本。
/// </remarks>
public class SilverCandlestick : GluttonRelic
{
    public override RelicRarity Rarity => RelicRarity.Shop;

    public override async Task BeforeCombatStart()
    {
        if (Owner.Creature?.CombatState is not { } combatState) return;

        // Token 牌（银质餐刀/餐叉/火铳…）不进随机池，否则给到手牌里都是 0 费衍生。
        // v0.5.5.0：多人专属牌（MultiplayerOnly）在单人局里不该从遗物随机池冒出来。
        var pool = GluttonTags.AllSilver()
            .Where(card => card.Rarity != CardRarity.Token)
            .Where(card => GluttonTags.IsAvailableInRun(card, Owner?.RunState))
            .ToList();
        if (pool.Count == 0) return;

        var picked = GluttonFeed.Pick(Owner, pool);
        if (picked is null) return;

        // 造牌统一走 CardGift：一定拿到战斗内实例（把手牌/牌库里的原型直接加堆会抛
        // CanonicalModelException，且异常被出牌流程吞掉，表现为"卡面正常但牌没进来"）。
        var card = CardGift.Create(Owner, picked);
        card.EnergyCost.SetThisCombat(0);
        await CardGift.Give(Owner, card);
    }
}
