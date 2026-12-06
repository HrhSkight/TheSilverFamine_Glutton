using BaseLib.Utils;
using Glutton.Api;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「火山芝士」：3 费 TOKEN 佳肴，消耗；主动消耗时对所有敌人造成 15 伤害（升级 20）。
 * 它是佳肴里唯一的"伤害牌"：把 3 费换成一次群体爆发，
 * 也是"没有输出牌时，佳肴本身能不能当伤害"的答案。
 * 实现要点：
 *   1) TargetType.AllEnemies + CommonActions.CardAttack 会自动打全体，不需要自己遍历敌人；
 *   2) 伤害走 DamageVar(15)，升级 +5（15 → 20；v0.5.4 按反馈调平）；
 *   3) 群体攻击没有"选中目标"的问题，所以不需要 selectionScreenPrompt。
 */
public class VolcanoCheese : GourmetCard
{
    public VolcanoCheese() : base(3, CardType.Attack, TargetType.AllEnemies)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    /// <summary>「佳肴」标签：所有「每消耗/吞食一张佳肴」的效果靠它识别。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Gourmet];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(15, ValueProp.Move)];

    public override async Task OnActivelyConsumed(PlayerChoiceContext ctx, CardPlay? play)
    {
        // 对全体敌人结算一次伤害。
        await CommonActions.CardAttack(this, play).Execute(ctx);
    }

    /// <summary>升级：伤害 13 → 22（设计稿值）。</summary>
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5m);
}
