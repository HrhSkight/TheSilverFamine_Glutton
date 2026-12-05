/**
 * SilverChime（银铃飘荡）—— 设计稿 R42：1 费技能。
 * v0.2 改动（`v0.2预改动.txt` #8）：先使所有敌人获得 1 层虚弱，随后走原效果。
 * 原效果：消耗手中所有状态牌，每消耗一张生成一张银质餐刀（升级后是升级过的餐刀）。
 *
 * 实现思路：
 * 1. 先给全体上虚弱（WeakPower），这一步与手牌无关，所以放在最前面；
 * 2. 再在手里数出所有 Status 类型的牌（如灾荒），快照后逐张消耗；
 * 3. 按张数造等量银质餐刀进手牌；升级时先把餐刀升级再放进去；
 * 4. 一张状态牌都没有时也只上虚弱，不报错。
 *
 * 注意：「本场/本回合打出过几张银质牌」由 GluttonFeed 从引擎战斗历史推导（v0.7.7），
 * 卡牌不要自己记账，否则一张牌会被算两次。
 */

using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>银铃飘荡：v0.8 起改为给全体敌人 3 层「脆弱」并自身获得格挡（原"状态牌换餐刀"已移除）。</summary>
public class SilverChime : GluttonCard
{
    public SilverChime() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    /// <summary>本牌属于银质轴。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>v0.8 预改动 #8：脆弱 3 层（升级不加）+ 格挡 5（升级 8）。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<VulnerablePower>(3m),
        new BlockVar(5m, ValueProp.Move),
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var combatState = Owner.Creature.CombatState;
        if (combatState == null)
            return;

        // 第一步：全体敌人获得 3 层脆弱。
        await PowerCmd.Apply<VulnerablePower>(
            ctx, combatState.HittableEnemies, DynamicVars["VulnerablePower"].BaseValue, Owner.Creature, this);

        // 第二步：自身获得格挡。
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    }

    /// <summary>升级：格挡 5 → 8。</summary>
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3m);
}
