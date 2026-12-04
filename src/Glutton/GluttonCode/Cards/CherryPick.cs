/**
 * 挑拣 —— 设计稿 v5：0 费罕见技能，抽五张牌，丢弃其中费用低于 2 的卡牌。
 *
 * 实现要点：
 * 1. 必须只判定"这次抽上来的牌"：先对抽牌前的手牌做快照（引用比较），抽完再取差集，
 *    否则会把上一回合留在手里的 0 费牌一起丢掉。
 * 2. "费用"取 `EnergyCost.GetResolved()`（算上本回合的加/减费），不是 `Canonical`；
 *    否则被减费成 1 的 2 费牌会被误留。
 * 3. 丢弃走 `CardCmd.Discard(ctx, cards)` 批量版，视觉与"弃牌"手感跟原版一致。
 * 4. **升级值设计稿未给**（两列文字一致），这里按"抽 5 → 抽 6"实现，是本模组第二个自拟升级值。
 */

using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/// <summary>挑拣：抽一把，只留下贵的。</summary>
public class CherryPick : GluttonCard
{
    public CherryPick() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(4)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 抽牌前的手牌快照：用引用相等判断"哪些是新抽到的"。
        HashSet<CardModel> before = CardPile.GetCards(Owner, PileType.Hand).ToHashSet();

        await CardPileCmd.Draw(ctx, DynamicVars.Cards.IntValue, Owner);

        List<CardModel> cheap = CardPile.GetCards(Owner, PileType.Hand)
            .Where(card => !before.Contains(card) && card.EnergyCost.GetResolved() < 2)
            .ToList();

        if (cheap.Count > 0)
        {
            await CardCmd.Discard(ctx, cheap);
        }
    }

    /// <summary>升级：抽 5 → 抽 6（设计稿未给，见类注释第 4 条）。</summary>
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);
}
