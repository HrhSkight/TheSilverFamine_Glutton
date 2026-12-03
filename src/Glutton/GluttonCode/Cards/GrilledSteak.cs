using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「火炙肉排」：4 费 TOKEN 佳肴，消耗；主动消耗时回复 5 点生命（升级 7 点）。
 * 它是「佳肴 → 续航」的兑换口：贵，但直接把血量补回来，
 * 适合在饱食为负、下回合可能被结算掉血的回合用来兜底。
 * 实现要点：
 *   1) 回复量走 IntVar("Heal", 5)，避免把 5 写死在逻辑里；
 *   2) 用 CreatureCmd.Heal：引擎内部会把回复量按"最大生命 - 当前生命"截断，
 *      所以满血打出不会溢出，也不需要我们自己判断；
 *   3) 注意不要用 Heal 处理负数（v0.0.2 排查过：内部无下限钳制，会把血打到 0 以下）。
 */
public class GrilledSteak : GourmetCard
{
    public GrilledSteak() : base(4, CardType.Skill, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    /// <summary>「佳肴」标签：所有「每消耗/吞食一张佳肴」的效果靠它识别。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Gourmet];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Heal", 5)];

    public override async Task OnActivelyConsumed(PlayerChoiceContext ctx, CardPlay? play)
    {
        // 回复生命，数值取 Heal 变量（默认 5，升级 7）。
        await CreatureCmd.Heal(Owner.Creature, DynamicVars["Heal"].IntValue);
    }

    /// <summary>升级：回复 5 → 7（设计稿值）。</summary>
    protected override void OnUpgrade() => DynamicVars["Heal"].UpgradeValueBy(2m);
}
