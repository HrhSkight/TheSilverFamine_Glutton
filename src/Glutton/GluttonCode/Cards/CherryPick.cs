/**
 * 挑拣 —— v0.5.4.3 反馈 13：1 费，抽牌直到抽到一张费用不为 1 的牌；升级获得「保留」。
 *
 * 实现要点：
 *   1) 每抽一张就判断"这张的结算费用"（EnergyCost.GetResolved，含本回合加减费），
 *      等于 1 就继续抽，不等于 1 就停；
 *   2) 手牌满/牌堆空时抽牌返回 void，用一个 30 次上限兜底，避免死循环；
 *   3) 没有动态变量（描述里没有占位符）。
 */

using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/// <summary>挑拣：一直抽，抽到一张"不便宜"的为止。</summary>
public class CherryPick : GluttonCard
{
    public CherryPick() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        for (int i = 0; i < 30; i++)
        {
            HashSet<CardModel> before = CardPile.GetCards(Owner, PileType.Hand).ToHashSet();

            await CardPileCmd.Draw(ctx, 1, Owner);

            List<CardModel> drawn = CardPile.GetCards(Owner, PileType.Hand)
                .Where(c => !before.Contains(c))
                .ToList();

            // 没抽到（手牌满 / 牌堆空）或抽到的牌费用不是 1 → 停。
            if (drawn.Count == 0 || drawn.Any(c => c.EnergyCost.GetResolved() != 1))
            {
                return;
            }
        }
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
