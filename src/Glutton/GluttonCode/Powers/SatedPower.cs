using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace Glutton.Powers;

/// <summary>
/// 饱食：Counter 型 Buff，回合结束不自动衰减、跨回合保留。
/// 战斗结束时按层数回血；层数为负则掉血，**可以致死**（SetCurrentHp 在 HP ≤ 0 时内部走 Kill）。
/// </summary>
public class SatedPower : GluttonPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>允许负数：饱食可以被透支，负数在战斗结束时按掉血结算。</summary>
    public override bool AllowNegative => true;

    /// <summary>最近一次获得饱食的回合号（小菜判定「本回合是否已获得过」用）。战斗内有效即可。</summary>
    public int LastGainTurn { get; private set; } = -1;

    public void MarkGained(Player player) => LastGainTurn = player.PlayerCombatState.TurnNumber;

    public override async Task AfterCombatEnd(CombatRoom room)
    {
        Creature? creature = Owner;
        int amount = Amount;
        if (creature == null || amount == 0) return;

        if (amount > 0)
            await CreatureCmd.Heal(creature, amount);
        else
            // 规则：饱食为负可以打到 0 或以下并致死，因此下限是 0 而不是 1。
            await CreatureCmd.SetCurrentHp(creature, Math.Max(0, creature.CurrentHp + amount));

        MainFile.Logger.Info($"[Glutton] Sated settled at combat end: {(amount > 0 ? "+" : "")}{amount}");
    }
}
