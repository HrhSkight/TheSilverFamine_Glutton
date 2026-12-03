using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「饮鸩止渴」：1 费罕见技能；获得 1 层饥涸，**在这个回合内把你的饥涸视作饱食**
 * （升级后获得「保留」）。
 *
 * 它是饥涸轴的"挪一口"：饥涸本来是纯负债（掉力量、掉血上限），这张牌把它临时改成资产，
 * 让「回味」「唇齿留香」这类"按饱食层数结算"的卡在饥涸爆发回合也能吃到满值。
 *
 * 实现要点：
 *   1) 置换发生在机制层 GluttonFeed.Sated() —— 所有读饱食的地方自动生效，
 *      不需要逐张卡去判断"这回合是否被置换过"；
 *   2) 用 (玩家, 战斗状态, 回合号) 做作用域，换回合/换战斗自动失效，无需清理钩子。
 */
public class PoisonQuench : GluttonCard
{
    public PoisonQuench() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<FamishedPower>(1m)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await GluttonFeed.GainFamished(ctx, Owner, DynamicVars["FamishedPower"].IntValue, this);
        GluttonFeed.TreatFamishedAsSatedThisTurn(Owner);
    }

    /// <summary>升级：获得「保留」。</summary>
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
