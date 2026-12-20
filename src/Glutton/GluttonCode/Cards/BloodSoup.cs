using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「血羹」：TOKEN 佳肴，不可打出；主动消耗时失去 4(2) 层饱食并获得一个额外回合。
 *
 * 为什么它是最强的一张佳肴：
 *   额外回合 = 重掷能量 + 重抽手牌（见 CombatManager 的 SetupPlayerTurn），
 *   等于用一张牌换"再来一轮"，所以代价是"不可打出"——只能被吞食或被别的牌消耗。
 *
 * 实现要点：
 *   1) 「额外回合」用原版 `ExtraTurnPower`（`ShouldTakeExtraTurn => true`，
 *      `AfterTakingExtraTurn` 自己删掉），不要自己造回合逻辑；
 *   2) 不可打出用 `CardKeyword.Unplayable`，这样 UI 会变灰并给出原因；
 *   3) 升级把失去饱食的代价从 4 降到 2。
 */
public class BloodSoup : GourmetCard
{
    public BloodSoup() : base(0, CardType.Status, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Unplayable];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("SatedCost", 4m)];

    public override async Task OnActivelyConsumed(PlayerChoiceContext ctx, CardPlay? play)
    {
        await GluttonFeed.LoseSated(ctx, Owner, DynamicVars["SatedCost"].IntValue, this);
        await PowerCmd.Apply<ExtraTurnPower>(ctx, Owner.Creature, 1, Owner.Creature, this);
    }

    /// <summary>升级：失去的饱食 4 → 2。</summary>
    protected override void OnUpgrade() => DynamicVars["SatedCost"].UpgradeValueBy(-2m);
}
