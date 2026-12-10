/**
 * 守候 —— 设计稿 v5：0 费普通技能，"消耗时：获得 1 点能量并抽一张牌"；升级：获得「消耗」关键词。
 *
 * 实现要点：
 * 1. 这是本项目第一张**靠卡牌自身钩子**生效的牌：`CardModel` 继承 `AbstractModel`，
 *    战斗中的卡牌本身就在钩子监听列表里（既有先例：`Famine.AfterCardDrawn` 被抽到时加饥涸）。
 *    所以直接覆写 `AfterCardExhausted`，任何路径把它送进消耗堆都会触发 —— 打出后消耗、
 *    被别的牌消耗、虚无自爆，全部覆盖，不需要额外的能力或补丁。
 * 2. 必须判 `ReferenceEquals(card, this)`：这个钩子会对**场上每张**消耗掉的牌各发一次，
 *    不判就会变成"任何牌被消耗都给你能量"。
 * 3. 未升级时它自己不带「消耗」，所以多半要靠别的牌/效果把它喂掉；升级加了「消耗」，
 *    打出即触发，是它真正的启用方式（设计稿升级列就是这个意思）。
 */

using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>守候：被消耗掉时才结算的零费牌。</summary>
public class LieInWait : GluttonCard
{
    public LieInWait() : base(0, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy)
    {
    }

    /// <summary>v0.9.5：打出时先给 2 点格挡（无触发条件），能量与抽牌仍在被消耗时给。</summary>
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // v0.5.4.3 反馈 10：不再给自己格挡，改为给目标 1 层虚弱。
        if (play.Target is { } target)
        {
            await PowerCmd.Apply<WeakPower>(ctx, target, DynamicVars["WeakPower"].IntValue,
                Owner.Creature, this);
        }
    }

    /// <summary>v0.5：能量用 EnergyVar 声明，卡面才能用原版 `{Energy:energyIcons()}` 显示。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<WeakPower>(1),
        new EnergyVar(1),
        new CardsVar(1)
    ];

    public override async Task AfterCardExhausted(PlayerChoiceContext ctx, CardModel card, bool causedByEthereal)
    {
        if (!ReferenceEquals(card, this) || Owner is not { } owner)
        {
            return;
        }

        await PlayerCmd.GainEnergy(DynamicVars["Energy"].IntValue, owner);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.IntValue, owner);
    }

    /// <summary>升级：加上「消耗」（设计稿升级列）。</summary>
    protected override void OnUpgrade() => DynamicVars["Energy"].UpgradeValueBy(1m);
}
