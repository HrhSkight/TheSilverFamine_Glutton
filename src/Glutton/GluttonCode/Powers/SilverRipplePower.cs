/**
 * SilverRipplePower（银质涟漪）—— 设计稿 R135 对应的能力：每当你打出一张「银质」牌，对所有敌人造成 2 点伤害（升级 3）。
 *
 * 实现思路：
 * 1. 触发点用原版钩子 AfterCardPlayed —— 出牌结算完之后才触发，
 *    避免"自己打自己"式的递归（本牌打出时它自己也是银质牌，但那时能力还没挂上）。
 * 2. 判定"是银质牌"统一查 CardTag：card.Tags.Contains(GluttonTags.Silver)，
 *    不在代码里维护卡牌名单，以后新增银质牌自动生效。
 * 3. 伤害用 CreatureCmd.Damage 逐个敌人结算（原版 ThornsPower / FlameBarrierPower 同款写法），
 *    并且 ValueProp.Unpowered —— 这是能力造成的伤害，不该再吃力量/易伤之外的力量加成。
 * 4. 层数（Amount）就是每次触发的伤害值，由卡牌传入。
 */

using Glutton.Api;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Powers;

/// <summary>银质涟漪：铺得越密，群体溅射越频繁。</summary>
public class SilverRipplePower : GluttonPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override bool AllowNegative => false;

    public override async Task AfterCardPlayed(PlayerChoiceContext ctx, CardPlay cardPlay)
    {
        // 只有"银质"牌才触发；别的牌打出时什么都不做。
        if (cardPlay.Card == null || !cardPlay.Card.Tags.Contains(GluttonTags.Silver))
            return;

        // 不打自己这一下（v0.1.2 修正）：本能力是由「银质涟漪」这张牌赋予的，
        // 而它自己也是银质牌 —— 若不过滤，打出它的那一瞬间就会先溅射一次，
        // 变成"1 费能力牌白嫖 2 点全体伤害"。设计上它应该只对后续的银质牌生效。
        if (cardPlay.Card is Glutton.Cards.SilverRipple)
            return;

        var combatState = Owner.CombatState;
        if (combatState == null)
            return;

        // 逐个敌人结算，避免群体结算 API 的额外参数差异。
        foreach (Creature enemy in combatState.HittableEnemies.ToList())
            await CreatureCmd.Damage(ctx, enemy, Amount, ValueProp.Unpowered, Owner);
    }
}
