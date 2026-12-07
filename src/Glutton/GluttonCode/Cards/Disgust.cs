/**
 * 厌恶 —— 设计稿 v5：1 费普通技能，使所有敌人获得 1 层「虚弱」和 1 层「易伤」；
 * 升级：各 2 层。
 *
 * 实现要点：
 * 1. "所有敌人"用 `CombatState.HittableEnemies`（只算能被命中的敌人，已死的不会吃 Debuff），
 *    与原版群体 Debuff 牌一致。
 * 2. 两次 `PowerCmd.Apply` 分开写：虚弱与易伤是两个独立 Power，合成一次会丢掉各自的
 *    "层数上限/免疫"判定。
 * 3. 层数走两个 `PowerVar`，所以卡面 `{WeakPower:diff()}`、`{VulnerablePower:diff()}` 能正确高亮升级。
 */

using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Glutton.Cards;

/// <summary>厌恶：给全场敌人上虚弱与易伤。</summary>
public class Disgust : GluttonCard
{
    public Disgust() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<WeakPower>(1m),
        new PowerVar<VulnerablePower>(1m),
    ];

    /// <summary>v0.5.3.6 反馈 3：只有拥有饥涸时才可打出。</summary>
    protected override bool IsPlayable => HasFamished(1);

    /// <summary>金边（条件已满足）：拥有饥涸。</summary>
    protected override bool ShouldGlowGoldInternal => HasFamished(1);

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var combatState = Owner.Creature.CombatState;
        if (combatState == null)
        {
            return;
        }

        foreach (var enemy in combatState.HittableEnemies)
        {
            await PowerCmd.Apply<WeakPower>(
                ctx, enemy, DynamicVars["WeakPower"].BaseValue, Owner.Creature, this);
            await PowerCmd.Apply<VulnerablePower>(
                ctx, enemy, DynamicVars["VulnerablePower"].BaseValue, Owner.Creature, this);
        }
    }

    /// <summary>升级：虚弱与易伤各 1 → 2（设计稿升级列）。</summary>
    protected override void OnUpgrade()
    {
        DynamicVars["WeakPower"].UpgradeValueBy(1m);
        DynamicVars["VulnerablePower"].UpgradeValueBy(1m);
    }
}
