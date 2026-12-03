using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「放任」：1 费罕见攻击 —— 造成 11 伤害，随机吞食手中一张牌；若吞食的是「佳肴」，重复一次。
 * 升级：伤害 14。
 *
 * 1) 「重复一次」只重复**一次**，不是循环到不吃到佳肴为止，所以用一个 while + 标志位即可。
 * 2) 吞食走 GluttonFeed.Eat（会触发 OnEat 之类的钩子，和「食不厌精」这类联动一致）。
 * 3) 手里没牌时直接跳过，不报错。
 */
public class Indulge : GluttonCard
{
    public Indulge() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(11, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target, "cardPlay.Target");

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(ctx);

        bool repeat = true;
        while (repeat)
        {
            repeat = false;

            List<CardModel> hand = CardPile.GetCards(Owner, PileType.Hand).ToList();
            if (hand.Count == 0)
            {
                return;
            }

            CardModel pick = Owner.RunState.Rng.CombatCardGeneration.NextItem(hand)!;
            bool isGourmet = GourmetKit.Is(pick);

            await GluttonFeed.Eat(ctx, Owner, [pick], this);

            // 吃到佳肴就再吃一张（只再来一次）。
            if (isGourmet)
            {
                repeat = true;
            }
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);
}
