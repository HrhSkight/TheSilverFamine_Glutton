using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「饮鸩止渴」：1 费罕见技能；获得 3 层饥涸，在接下来的 Amount 回合内
 * 把你的饥涸视作敏捷（升级后获得「保留」）。重复打出叠加层数，每层延长 1 回合持续时间。
 *
 * 它是饥涸轴的"挪一口"：饥涸本来是纯负债（掉力量、掉血上限），这张牌把它临时改成资产，
 * 让「回味」「唇齿留香」这类"按饱食层数结算"的卡在饥涸爆发回合也能吃到满值。
 *
 * 实现要点：
 *   1) 置换发生在机制层 PoisonQuenchPower.ModifyBlockAdditive() —— 获得格挡时
 *      按当前饥涸层数额外加成，与敏捷一致只作用于能力/牌给的格挡；
 *   2) 状态用可见能力 PoisonQuenchPower 承载（v0.3.3）：玩家能在状态栏看到它，
 *      并且 FamishedPower 在它存在时不再扣力量；重复打出叠加层数（Amount），
 *      回合结束时由 PoisonQuenchPower 倒计时。
 */
public class PoisonQuench : GluttonCard
{
    public PoisonQuench() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<FamishedPower>(3m)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await GluttonFeed.GainFamished(ctx, Owner, DynamicVars["FamishedPower"].IntValue, this);

        // 「饥涸视为敏捷」：本次 +1 层，由 PoisonQuenchPower 在本方回合结束时倒计时。
        await PowerCmd.Apply<PoisonQuenchPower>(ctx, Owner.Creature, 1, Owner.Creature, this);
    }

    /// <summary>升级：获得「保留」。</summary>
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
