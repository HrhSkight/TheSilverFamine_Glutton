/**
 * SilverBulletSalvo（银弹倾泻）—— 设计稿 R123：1 费攻击（普通），对所有敌人造成 6 点伤害；
 * 本回合每打出一张「银质」牌，这张牌的伤害 +4。升级：7 点伤害 / 每张 +5。
 *
 * 实现思路：
 * 1. 伤害用引擎的「计算伤害」三件套 —— 基础值 + 增量 × 倍率，
 *    这样卡面会实时显示"当前实际会打多少"（用户反馈 #7：卡面原来只显示基础 6 点）。
 *    - CalculationBaseVar：基础伤害（6 / 升级 7）
 *    - ExtraDamageVar：每张银质牌加多少（4 / 升级 5），卡面单独显示
 *    - CalculatedDamageVar().WithMultiplier(...)：倍率 = 本回合已打出的银质牌数
 * 2. 「本回合打出过几张银质牌」由 GluttonFeed.SilverPlayedThisTurn 提供，
 *    计数键里带 PlayerCombatState + TurnNumber，换回合自动从 0 开始。
 * 3. 本牌自己也是银质牌，基类在 BeforeCardPlayed 里已经把"正在打出的这一张"记进去了。
 *    所以：
 *    - 在手里预览时，计数还不包含自己 → 直接显示；
 *    - 结算伤害时，卡已经进了 Play 堆 → 减 1，保证不白吃自己的 +4。
 *    判据用 Pile?.Type == PileType.Play，不需要额外状态位。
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

/// <summary>银弹倾泻：越早铺银质牌，这张群体攻击越狠。</summary>
public class SilverBulletSalvo : GluttonCard
{
    public SilverBulletSalvo() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
    {
    }

    /// <summary>本牌属于银质轴。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>基础 6 点、每张银质牌 +4（升级 7 / +5），最终伤害由 CalculatedDamageVar 算。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(6m),
        new ExtraDamageVar(4m),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, _) => CountFor(card)),
    ];

    /// <summary>倍率：本回合已打出的银质牌数；正在结算的这一张要减掉自己。</summary>
    private static int CountFor(CardModel card)
    {
        // 第一步：取本回合已打出的银质牌总数（基类在 BeforeCardPlayed 里记的）。
        int played = GluttonFeed.SilverPlayedThisTurn(card.Owner);

        // 第二步：如果这张牌已经在 Play 堆里，说明正处在它自己的结算中，减去自己。
        if (card.Pile?.Type == PileType.Play)
            played = Math.Max(0, played - 1);

        return played;
    }

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var combatState = Owner.Creature.CombatState;
        if (combatState == null)
            return;

        // 群体结算：伤害值交给 CalculatedDamageVar，不再手动拼数字。
        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this, play)
            .TargetingAllOpponents(combatState)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(ctx);
    }

    /// <summary>升级：基础 6 → 7，每张银质牌加伤 4 → 5。</summary>
    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(1m);
        DynamicVars.ExtraDamage.UpgradeValueBy(1m);
    }
}
