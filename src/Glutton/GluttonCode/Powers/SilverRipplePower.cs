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
    /// <summary>
    /// 只压制一次：建出这层涟漪的那一张牌。
    /// 用途：这张能力牌自己打出时不溅射（否则等于白送一次群体伤害）；
    /// 但之后打出的银质牌 —— 包括第二张「银质涟漪」—— 都会正常触发（用户反馈 #6）。
    /// 由 <see cref="Glutton.Cards.SilverRipple"/> 在 OnPlay 里回填。
    /// </summary>
    public MegaCrit.Sts2.Core.Models.CardModel? SuppressNextPlay { get; set; }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override bool AllowNegative => false;

    public override async Task AfterCardPlayed(PlayerChoiceContext ctx, CardPlay cardPlay)
    {
        // 只有"银质"牌才触发；别的牌打出时什么都不做。
        if (!GluttonTags.IsSilver(cardPlay.Card))
            return;

        // 只有"我打出的"银质牌才算。AfterCardPlayed 会对**每一名玩家**打出的牌派发，
        // 不判归属的话，队友打出银质牌会触发我这边的「银质涟漪」，凭空多两轮群体伤害。
        if (cardPlay.Card.Owner != Owner.Player)
            return;

        // 不打"赋予本能力的这一张"（v0.1.3 修正）。
        // v0.1.2 用 `is SilverRipple` 按类型过滤，副作用是：第二张「银质涟漪」也不再触发已有的涟漪，
        // 而它本身是一张银质牌，按设计应该触发。所以改成记住"来源牌实例"，
        // 只跳过赋予能力的这一张，其它银质牌（包括别的银质涟漪）照常触发。
        if (ReferenceEquals(cardPlay.Card, SuppressNextPlay))
        {
            // 只空转一次，然后把抑制清掉 —— 下一次银质牌（包括第二张涟漪）照常触发。
            SuppressNextPlay = null;
            return;
        }

        var combatState = Owner.CombatState;
        if (combatState == null)
            return;

        // 随机挑一个敌人（原版 BouncingFlask / BeatDown 同款写法：
        // RunState.Rng.CombatTargets.NextItem(HittableEnemies)）。
        var player = Owner.Player;
        if (player == null)
            return;

        Creature? target = player.RunState.Rng.CombatTargets.NextItem(combatState.HittableEnemies);
        if (target == null)
            return;

        await CreatureCmd.Damage(ctx, target, Amount, ValueProp.Unpowered, Owner);
    }
}
