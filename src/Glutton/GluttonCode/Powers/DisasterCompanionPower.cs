using BaseLib.Patches.Localization;
using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Powers;

/// <summary>
/// 灾涸伴身：在你下个回合开始前，你受到的伤害减少等同于当前饥涸层数的值（动态读取）。
/// </summary>
/// <remarks>
/// 用 `ModifyDamageAdditive` 返回负值来减伤，是引擎给「临时减伤」留的正规口子
/// （原版 `IntangiblePower` 走的是另一条 `ModifyDamageMultiplicative` 乘 1 的路子，
/// 这里要的是「减固定值」而不是「减到 1」，所以用加法口）。
/// 减伤不是 Apply 时的快照：每次伤害结算都按当时的饥涸层数重新计算，
/// 因此之后获得或失去饥涸会立刻反映在减伤数值上。
/// 本 Power 仍在下个玩家回合开始时自删，覆盖打出当回合与中间的敌人回合。
/// </remarks>
public class DisasterCompanionPower : GluttonPower, IAddDumbVariablesToPowerDescription
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    /// <summary>
    /// v0.5.3.1 反馈 4：原来继承 `TemporaryPower`，会在**本回合结束**就消失，
    /// 但这张牌是"持续到你的下个回合开始"的减伤，敌人回合必须还在。
    /// 改成玩家回合开始时自删：打出当回合不触发（本回合开始时还没这张牌），
    /// 下一个回合开始时移除，正好覆盖中间的敌人回合。
    /// </summary>
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player)
        {
            await PowerCmd.Remove(this);
        }
    }

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (Owner is null || target != Owner) return 0m;
        if (amount <= 0m || Owner.Player is not { } player) return 0m;

        int famished = GluttonFeed.Famished(player);
        if (famished <= 0) return 0m;

        return -Math.Min((decimal)famished, amount);
    }

    /// <summary>
    /// Power 描述是非 smart 描述，默认只会注入 {Amount}；这里追加当前饥涸层数，
    /// 让悬停提示显示此刻真实的减伤数值。
    /// </summary>
    public void AddDumbVariablesToPowerDescription(LocString description)
    {
        int famished = Owner?.Player is { } player ? GluttonFeed.Famished(player) : 0;
        description.Add("CurrentFamished", famished);
    }
}
