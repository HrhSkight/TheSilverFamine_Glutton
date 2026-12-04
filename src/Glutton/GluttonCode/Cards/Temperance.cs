/**
 * Temperance（节制）—— 设计稿：1 费能力（罕见），饥涸不再失去生命上限，而是扣除对应血量。
 * 升级：固有。
 *
 * 实现要点：
 * 1. 效果本身是"改写结算规则"，所以真正的钩子在 `FamishedPower.AfterCombatEnd` 里：
 *    有 `TemperancePower` 时把 `CreatureCmd.LoseMaxHp` 换成 `CreatureCmd.Damage`。
 * 2. 本文件这个 Power 是**纯标记**，不写任何钩子 —— 好处是"规则只有一个出处"，
 *    不会出现两处逻辑各自判一遍、修一处漏一处。
 * 3. 走 Damage 而不是直接 `SetCurrentHp`：这样格挡/减伤/受伤触发都能正确参与
 *    （`ValueProp.Unpowered` 让"无实体"之类不影响它，但仍会被格挡吃掉，符合"扣血"直觉）。
 *    —— 如果希望它无视格挡，把 `Unpowered` 换成 `Unblockable | Unpowered` 即可（改一行）。
 */

using Glutton.Api;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Glutton.Cards;

/// <summary>节制：把"掉上限"换成"掉血"。</summary>
public class Temperance : GluttonCard
{
    public Temperance() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PowerCmd.Apply<TemperancePower>(ctx, Owner.Creature, 1, Owner.Creature, this);
    }

    /// <summary>升级：固有（设计稿升级值）。</summary>
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}
