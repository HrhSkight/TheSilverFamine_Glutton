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
 * 设计稿「饥不择食」（R65）：1 费普通攻击，造成 8 伤害（升级 11），
 * **若你拥有饥涸，随机吞食手中一张牌** —— 它是饥涸轴的"止损牌"：
 * 饥涸会让你吞食时只扣饥涸不给饱食，所以这张牌在饥涸状态下反而更划算（吃掉一张废牌）。
 * 实现要点：
 *   1) 先伤害后判定，避免吞食触发的能力（如无厌贪欲）先打伤害造成错觉；
 *   2) 随机取牌用战斗随机流 RunState.Rng.CombatCardGeneration，与原版一致；
 *   3) 没有饥涸时它不是死牌，只是少了一段效果。
 */
public class StarvingChoice : GluttonCard
{
    public StarvingChoice() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(8, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CommonActions.CardAttack(this, play).Execute(ctx);

        // 只有持有饥涸时才触发吞食（设计稿：「若你拥有"饥涸"」）。
        if (GluttonFeed.Famished(Owner) <= 0)
        {
            return;
        }

        var hand = Owner.PlayerCombatState?.Hand;
        if (hand is null)
        {
            return;
        }

        var candidates = hand.Cards.Where(c => !ReferenceEquals(c, this)).ToList();
        if (candidates.Count == 0)
        {
            return;
        }

        CardModel? pick = Owner.RunState.Rng.CombatCardGeneration.NextItem(candidates);
        if (pick is null)
        {
            return;
        }

        await GluttonFeed.Eat(ctx, Owner, [pick], this);
    }

    /// <summary>升级：8 → 11（设计稿 R65 的升级值）。</summary>
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);
}
