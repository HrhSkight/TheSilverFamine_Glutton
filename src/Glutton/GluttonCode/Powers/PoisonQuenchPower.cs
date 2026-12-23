using BaseLib.Patches.Localization;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Powers;

/// <summary>
/// 饮鸩止渴：本回合把「饥涸」当作「敏捷」使用（与敏捷同样只作用于能力/牌给的格挡）。
/// </summary>
public class PoisonQuenchPower : TemporaryPower, IAddDumbVariablesToPowerDescription
{
    public override PowerType Type => PowerType.Buff;

    /// <summary>
    /// v0.5.4.3 反馈 24：「饥涸视为敏捷」——获得格挡时按当前饥涸层数额外加成。
    /// </summary>
    public override decimal ModifyBlockAdditive(Creature target, decimal block, ValueProp props,
        CardModel? cardSource, CardPlay? cardPlay)
    {
        if (cardSource != null)
        {
            if (cardSource.Owner.Creature != Owner) return 0m;
        }
        else if (Owner != target)
        {
            return 0m;
        }

        // 与 DexterityPower 一致：只加成能力/牌产生的格挡，不重复加成已被敏捷排除的 Unpowered 格挡。
        if (!props.IsPoweredCardOrMonsterMoveBlock()) return 0m;

        return Owner?.Player is { } player ? GluttonFeed.Famished(player) : 0m;
    }

    public void AddDumbVariablesToPowerDescription(LocString description)
    {
        int famished = Owner?.Player is { } player ? GluttonFeed.Famished(player) : 0;
        description.Add("CurrentFamished", famished);
    }
}
