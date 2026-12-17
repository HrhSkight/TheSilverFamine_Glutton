/**
 * SilverSlash（银质斩击）—— 3 费攻击（稀有），对所有敌人造成基础伤害；
 * 你的手牌、抽牌堆、弃牌堆和消耗堆中每有一张「银质」牌，这张牌的伤害就增加固定值。
 * 当前数值：基础 18、每张 +2；升级后基础 22、每张 +3。
 *
 * 实现思路：
 * 1. "随张数成长"不能用普通 DamageVar（它是固定值），要用引擎的计算伤害三件套：
 *    - CalculationBaseVar(16)：基础值
 *    - ExtraDamageVar(3)     ：每单位的增量（卡面上显示为"+3"的那一项）
 *    - CalculatedDamageVar   ：最终伤害 = 基础值 + 增量 × 倍率
 *    倍率由 WithMultiplier 回调在"打出瞬间"现算，所以永远读的是当前的真实张数。
 *    这套写法和原版 ANGUISH（每生成一张悲伤 +6 伤害）完全一致。
 * 2. 张数实时取自持有者 PlayerCombatState 的四个牌堆（手牌/抽牌堆/弃牌堆/消耗堆），
 *    统计其中带「银质」标签的牌实例（同名牌按实际张数计）；每次预览/结算都会重新统计。
 *    银质斩击本身固定算作 1 张：在四个牌堆里时已计入，打出后进入出牌区时补计 1。
 * 3. 升级同时抬高两个变量：基础 18→22、增量 2→3，卡面两处都会跟着高亮。
 */

using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>银质斩击：越铺银质牌越疼的群体攻击。</summary>
public class SilverSlash : GluttonCard
{
    public SilverSlash() : base(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
    {
    }

    /// <summary>本牌属于银质轴。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>基础 18 点；手牌/抽牌堆/弃牌堆/消耗堆中每张银质牌 +2（升级 22 / +3）。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(18m),
        new ExtraDamageVar(2m),
        new CalculatedDamageVar(ValueProp.Move)
            .WithMultiplier((card, _) => CountSilverInPiles(card)),
    ];

    /// <summary>实时统计拥有者手牌/抽牌堆/弃牌堆/消耗堆中的银质牌数量，并固定把本牌自身算作 1 张。</summary>
    private static int CountSilverInPiles(CardModel card)
    {
        if (card.Owner.PlayerCombatState is not { } combat)
        {
            return 0;
        }

        int count = combat.Hand.Cards.Count(c => GluttonTags.IsSilver(c))
                  + combat.DrawPile.Cards.Count(c => GluttonTags.IsSilver(c))
                  + combat.DiscardPile.Cards.Count(c => GluttonTags.IsSilver(c))
                  + combat.ExhaustPile.Cards.Count(c => GluttonTags.IsSilver(c));

        PileType? pile = card.Pile?.Type;
        if (pile != PileType.Hand && pile != PileType.Draw
            && pile != PileType.Discard && pile != PileType.Exhaust)
        {
            count++;
        }

        return count;
    }

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 倍率由 CalculatedDamage 的 WithMultiplier 现算（四个牌堆中的银质牌数量）。
        var combatState = Owner.Creature.CombatState;
        if (combatState == null) return;

        // 用 CalculatedDamage 变量结算：它的值已经按倍率算好，引擎不再需要额外信息。
        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this, play)
            .TargetingAllOpponents(combatState)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(ctx);
    }

    /// <summary>升级：基础 18 → 22，每张 +2 → +3。</summary>
    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(4m);
        DynamicVars.ExtraDamage.UpgradeValueBy(1m);
    }
}
