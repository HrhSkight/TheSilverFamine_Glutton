using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「线面」：0 费 TOKEN 佳肴，消耗 + 保留；回合结束时复制一张该卡到你手中
 * （升级复制两张）。
 *
 * 实现要点：
 *   1) 不能用 `HasTurnEndInHandEffect`：那条路径会把牌**移到弃牌堆**（CombatManager.DoTurnEnd），
 *      「保留」就废了。改用 `AfterFlush`——手牌冲掉之后才回调，此时被保留的牌仍在手上，
 *      我们再往手里加复制品，复制品不会被同一次冲牌带走；
 *   2) 只在自己"确实被保留"时才触发（`retainedCards.Contains(this)`），
 *      否则被冲掉的回合也会复制，等于没有保留代价；
 *   3) 复制用 `CreateClone()`（原版复制牌的标准写法），再 `AddGeneratedCardToCombat` 进手牌。
 */
public class RiceNoodle : GourmetCard
{
    public RiceNoodle() : base(0, CardType.Status, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust, CardKeyword.Retain];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Copies", 1)];

    public override async Task AfterFlush(PlayerChoiceContext choiceContext, Player player,
        IReadOnlyCollection<CardModel> flushedCards, IReadOnlyCollection<CardModel> retainedCards)
    {
        if (player != Owner || !retainedCards.Contains(this))
        {
            return;
        }

        int copies = DynamicVars["Copies"].IntValue;
        for (int i = 0; i < copies; i++)
        {
            CardModel clone = CreateClone();
            await CardPileCmd.AddGeneratedCardToCombat(clone, PileType.Hand, Owner);
        }
    }

    /// <summary>v0.5.4.3 反馈 27：被吞食时额外获得 1 点能量。</summary>
    /// <remarks>
    /// v0.5.4.10 反馈 2：文案写的是「被[gold]吞食[/gold]时」，所以手动打出（自带消耗）
    /// 和被外部效果烧掉都不该回能 —— 用 <see cref="GourmetCard.ConsumedByDevour"/> 区分。
    /// </remarks>
    public override async Task OnActivelyConsumed(PlayerChoiceContext ctx, CardPlay? play)
    {
        if (!ConsumedByDevour)
        {
            return;
        }

        await PlayerCmd.GainEnergy(1, Owner);
    }

    /// <summary>升级：复制 1 张 → 2 张（设计稿升级列）。</summary>
    protected override void OnUpgrade() => DynamicVars["Copies"].UpgradeValueBy(1m);
}
