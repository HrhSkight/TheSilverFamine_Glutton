/**
 * SilverSlash（银质斩击）—— 设计稿 R19：3 费攻击（稀有），对所有敌人造成 16 点伤害；
 * 本场战斗中你每打出一张「银质」牌，这张牌的伤害就 +3。升级：18 点 / 每张 +4。
 *
 * 实现思路：
 * 1. "随张数成长"不能用普通 DamageVar（它是固定值），要用引擎的计算伤害三件套：
 *    - CalculationBaseVar(16)：基础值
 *    - ExtraDamageVar(3)     ：每单位的增量（卡面上显示为"+3"的那一项）
 *    - CalculatedDamageVar   ：最终伤害 = 基础值 + 增量 × 倍率
 *    倍率由 WithMultiplier 回调在"打出瞬间"现算，所以永远读的是当前的真实张数。
 *    这套写法和原版 ANGUISH（每生成一张悲伤 +6 伤害）完全一致。
 * 2. 张数来自 GluttonFeed.SilverPlayedThisCombat —— 键里带 PlayerCombatState，
 *    换战斗自动归零，不需要在战斗结束钩子里清理。
 * 3. 计数由基类 GluttonCard.BeforeCardPlayed 完成：引擎在结算之前广播出牌事件，
 *    所以读倍率时"本场第 N 张银质牌"已经包含正在打出的这一张（第 1 张打出去就是 16+3=19）。
 * 4. 升级同时抬高两个变量：基础 16→18、增量 3→4，卡面两处都会跟着高亮。
 */

using Glutton.Api;
using Glutton.Mechanics;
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

    /// <summary>基础 16 点；本场每张银质牌 +3（升级 18 / +4）。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(18m),
        new ExtraDamageVar(2m),
        new CalculatedDamageVar(ValueProp.Move)
            .WithMultiplier((card, _) => GluttonFeed.SilverPlayedThisCombat(card.Owner)),
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 计数已由 GluttonCard.BeforeCardPlayed 统一处理（在出牌结算之前就记好），
        // 所以这里读 CalculatedDamage 时"本场第 N 张"已经包含自己。
        var combatState = Owner.Creature.CombatState;
        if (combatState == null) return;

        // 用 CalculatedDamage 变量结算：它的值已经按倍率算好，引擎不再需要额外信息。
        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this, play)
            .TargetingAllOpponents(combatState)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(ctx);
    }

    /// <summary>升级：基础 16 → 18，每张 +3 → +4。</summary>
    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(4m);
        DynamicVars.ExtraDamage.UpgradeValueBy(1m);
    }
}
