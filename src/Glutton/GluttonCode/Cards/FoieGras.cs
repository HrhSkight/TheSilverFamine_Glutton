using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「香煎鹅肝」：2 费 TOKEN 佳肴，消耗；
 * 主动消耗时获得 2 点力量（升级 3 点）。
 * 它是「佳肴 → 力量」的兑换口：把它当普通牌打出，就是花 2 费买力量；
 * 若被「吞食」吃掉，则按费用折算成 2 层饱食，两种用法互相排斥。
 * 实现要点：
 *   1) 本版把"主动消耗"实现为"玩家主动打出这张牌"，因此效果写在 OnPlay；
 *      被吞食时走的是 GluttonFeed.Eat，不会触发这里的效果（符合设计语义）；
 *   2) 力量走 PowerVar<StrengthPower>，卡面占位符同源；
 *   3) 「消耗」由关键词表达，不写进描述。
 */
public class FoieGras : GourmetCard
{
    public FoieGras() : base(2, CardType.Skill, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    /// <summary>「佳肴」标签：所有「每消耗/吞食一张佳肴」的效果靠它识别。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Gourmet];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<StrengthPower>(2)];

    public override async Task OnActivelyConsumed(PlayerChoiceContext ctx, CardPlay? play)
    {
        // 获得力量，层数取 StrengthPower 变量（默认 2，升级 3）。
        await PowerCmd.Apply<StrengthPower>(ctx, Owner.Creature,
            DynamicVars["StrengthPower"].IntValue, Owner.Creature, this);
    }

    /// <summary>升级：力量 2 → 3（设计稿值）。</summary>
    protected override void OnUpgrade() => DynamicVars["StrengthPower"].UpgradeValueBy(1m);
}
