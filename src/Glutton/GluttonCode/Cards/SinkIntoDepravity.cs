/**
 * SinkIntoDepravity（沉沦）—— 设计稿：2 费技能（罕见），使所有敌人获得与你同层数的「饥涸」；消耗。升级：1 费。
 *
 * 实现要点：
 * 1. 层数在打出瞬间取一次（`GluttonFeed.Famished`），不是每个敌人各自取一次 ——
 *    否则第一个敌人被浇了层数后，后面敌人的数值会跟着变。
 * 2. 走 `CombatState.HittableEnemies` 逐个施加，不用 TargetingAllOpponents：
 *    后者在多敌人时可能合并成一次结算，敌方「饥涸」的图标刷新会滞后。
 * 3. 自己没有饥涸时这张牌是纯亏损（2 费什么也不做），所以给它金边提示：
 *    有饥涸才亮，玩家一眼能看出该不该打。
 */

using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>沉沦：把自身的饥涸复制给所有敌人。</summary>
public class SinkIntoDepravity : GluttonCard
{
    public SinkIntoDepravity() : base(2, CardType.Skill, CardRarity.Common, TargetType.AllEnemies)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    /// <summary>只有自己身上有饥涸时才值得打，用它点亮卡面。</summary>
    protected override bool ShouldGlowGoldInternal => GluttonFeed.Famished(Owner) > 0;

    /// <summary>v0.8 预改动 #4：自身获得 12 格挡 + 2 层饥涸。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(12m, ValueProp.Move),
        new PowerVar<FamishedPower>(2m),
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 先在"加饥涸之前"取一次层数：这次复制的是玩家打出这张牌时的饥涸，
        // 不能把自己新获得的 2 层也算进去。
        int amount = GluttonFeed.Famished(Owner);

        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await GluttonFeed.GainFamished(ctx, Owner, DynamicVars["FamishedPower"].IntValue, this);

        if (amount <= 0 || CombatState is not { } state)
        {
            return;
        }

        foreach (var enemy in state.HittableEnemies.ToList())
        {
            await PowerCmd.Apply<FamishedPower>(ctx, enemy, amount, Owner.Creature, this);
        }
    }

    /// <summary>升级：2 费 → 1 费（设计稿升级值）。</summary>
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
