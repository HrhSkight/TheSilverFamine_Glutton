/**
 * WitheredHand（枯萎之手）—— 设计稿：1 费技能（普通），获得 5 点格挡，你每有 1 层饥涸就再获得一次。
 * 升级：7 点格挡。
 *
 * 实现要点：
 * 1. 结算次数 = 1 + 当前饥涸层数，与「饿殍」同一套口径（都取打出瞬间的层数）。
 * 2. 一次 `CreatureCmd.GainBlock` 传入总额（`block × times`），而不是循环调用多次：
 *    多次调用会被"敏捷/脆弱"等修饰符反复套用，一次传入才是原版那种"一次获得一大坨"的语义。
 * 3. `ValueProp.Move` 让敏捷、脆弱、遗物加成照常参与（与原版格挡牌一致）。
 */

using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>枯萎之手：饥涸越多，一次挡得越厚。</summary>
public class WitheredHand : GluttonCard
{
    public WitheredHand() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        int times = 1 + GluttonFeed.Famished(Owner);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue * times, ValueProp.Move, play);
    }

    /// <summary>升级：5 → 7 点格挡（设计稿升级值）。</summary>
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2m);
}
