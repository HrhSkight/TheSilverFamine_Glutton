/**
 * MindCollapse（理智坍塌）—— 设计稿：1 费能力（罕见），每层饥涸为你提供 2 点力量。升级：3 点。
 *
 * 实现要点：
 * 1. 只在"饥涸层数变化"时追加/扣回**增量**的力量（`delta * Amount`），不是每次重算总量。
 *    这样它不会把别的来源（遗物、药水、其他牌）给的力量一起覆盖掉。
 * 2. 饥涸被吞食抵扣（`GluttonFeed.Eat` 的 -1）、被「衔尾」交换清空、被「节制」以外的路径减少时，
 *    力量都会同步掉下来 —— 靠的是 `OnFamishedChanged` 收到负 delta。
 * 3. 打出时一次性补上"当前已有层数"对应的力量，然后交给增量钩子维护。
 *    初始这一笔直接在卡上结算（而不是在 `AfterApplied` 里），避免 Apply 期间的递归结算。
 */

using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Glutton.Cards;

/// <summary>理智坍塌：饥涸转身变成力量。</summary>
public class MindCollapse : GluttonCard
{
    public MindCollapse() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<MindCollapsePower>(2m)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        int perFamished = DynamicVars["MindCollapsePower"].IntValue;
        await PowerCmd.Apply<MindCollapsePower>(ctx, Owner.Creature, perFamished, Owner.Creature, this);

        // 已经攒下的饥涸，先一次性换成力量。
        int existing = GluttonFeed.Famished(Owner);
        if (existing > 0)
        {
            await PowerCmd.Apply<StrengthPower>(ctx, Owner.Creature, existing * perFamished, Owner.Creature, this);
        }
    }

    /// <summary>升级：每层饥涸 2 → 3 点力量（设计稿升级值）。</summary>
    protected override void OnUpgrade() => DynamicVars["MindCollapsePower"].UpgradeValueBy(1m);
}
