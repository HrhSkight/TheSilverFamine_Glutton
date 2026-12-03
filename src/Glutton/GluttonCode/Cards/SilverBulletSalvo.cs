/**
 * SilverBulletSalvo（银弹倾泻）—— 设计稿 R123：1 费攻击（普通），对所有敌人造成 6 点伤害；
 * 本回合每打出一张「银质」牌，这张牌的伤害 +4。升级：7 点伤害 / 每张 +5。
 *
 * 实现思路：
 * 1. 「本回合打出过几张银质牌」由 GluttonFeed.SilverPlayedThisTurn 提供，
 *    计数键里带 PlayerCombatState + TurnNumber，换回合自动从 0 开始，不需要回合结束钩子。
 * 2. 本牌自己也是银质牌，但计数放在伤害结算之后调用（NoteSilverPlayed 在最后），
 *    所以这一下伤害不会把自己算进去 —— 否则每张牌都会自己 +4，"6 点"这个基础值就没意义了。
 * 3. 总伤害 = 基础伤害 + 每张加伤 × 本回合已打出的银质牌数，两者都是变量，升级同时提升两个变量。
 * 4. 用一次性群体结算（TargetingAllOpponents），与 SilverOsmosis 的逐目标不同：
 *    这里所有敌人的伤害相同，不需要单独算。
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
    public SilverBulletSalvo() : base(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
    {
    }

    /// <summary>本牌属于银质轴。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>基础 6 点伤害；本回合每张银质牌再加 4 点（升级 7 / 5）。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(6m, ValueProp.Move),
        new IntVar("PerSilver", 4m),
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var combatState = Owner.Creature.CombatState;
        if (combatState == null) return;

        // 第一步：读本回合已打出的银质牌数量。
        // 注意：基类在 BeforeCardPlayed 里已经把"正在打出的这一张"记进去了，
        // 所以这里要减 1，保证"这张牌的伤害只吃之前那些银质牌"，否则第一张就会白吃 +4。
        int playedThisTurn = Math.Max(0, GluttonFeed.SilverPlayedThisTurn(Owner) - 1);

        // 第二步：总伤害 = 基础 + 每张加伤 × 张数。
        decimal total = DynamicVars.Damage.BaseValue + DynamicVars["PerSilver"].BaseValue * playedThisTurn;

        // 第三步：群体结算。
        await DamageCmd.Attack(total)
            .FromCard(this, play)
            .TargetingAllOpponents(combatState)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(ctx);

        // 第四步：不再手动计数 —— 本牌自己已在基类的 BeforeCardPlayed 里记过一笔。
    }

    /// <summary>升级：伤害 6 → 7，每张银质牌加伤 4 → 5。</summary>
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1m);
        DynamicVars["PerSilver"].UpgradeValueBy(1m);
    }
}
