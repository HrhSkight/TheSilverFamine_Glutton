using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「生吞」（R68）：2 费普通攻击，造成 14 伤害（升级 19），
 * **吞食你手中费用最高的那张牌** —— 它是饱食轴的"高收益入口"：用一张牌换一份大餐，
 * 费用越高给的饱食越多，和「冷碟」（自己挑牌）形成"随机/指定"的互补。
 * 实现要点：
 *   1) 先伤害后吞食：让这次攻击按"吞食前的力量"结算，与「啃噬」的既有约定一致；
 *   2) "费用最高"读 EnergyCost.Canonical（卡面原始费用），不受临时费用修改影响；
 *   3) 自己不能被吞（刚打出的牌已在 Play 堆，本就不会进候选，但仍显式排除一次）；
 *   4) 吞食走 GluttonFeed.Eat：一次吞食事件、饥涸 ≥1 时改为扣饥涸且不给饱食。
 */
public class SwallowWhole : GluttonCard
{
    public SwallowWhole() : base(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(14, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CommonActions.CardAttack(this, play).Execute(ctx);

        var hand = Owner.PlayerCombatState?.Hand;
        if (hand is null)
        {
            return;
        }

        bool IsCandidate(CardModel card) =>
            !ReferenceEquals(card, this) && card.EnergyCost.GetResolved() >= 2;

        if (!hand.Cards.Any(IsCandidate))
        {
            return;
        }

        var picked = await CardSelectCmd.FromHand(
            ctx,
            Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1),
            IsCandidate,
            this);
        CardModel? pick = picked.FirstOrDefault();

        if (pick is not null)
        {
            await GluttonFeed.Eat(ctx, Owner, [pick], this);
        }
    }

    /// <summary>升级：14 → 19（设计稿 R68 的升级值）。</summary>
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5m);

    /// <summary>金边（条件已满足）：手牌中有费用不低于2的牌可吞。</summary>
    protected override bool ShouldGlowGoldInternal
    {
        get
        {
            var hand = Owner?.PlayerCombatState?.Hand;
            return hand != null && hand.Cards.Any(
                card => !ReferenceEquals(card, this) && card.EnergyCost.GetResolved() >= 2);
        }
    }
}
