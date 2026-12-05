using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Glutton.Powers;

/// <summary>
/// 厌食症（v0.6.0 改版）：本回合每次获得饥涸，获得 Amount × 层数 点「敏捷」，回合结束扣回。
/// </summary>
/// <remarks>
/// 设计稿 v5 原文是「获得敏捷」（旧版是力量），反馈 5 明确要改。
/// 敏捷只能在本回合生效，而 `TemporaryDexterityPower` 是抽象类不能直接 Apply，
/// 所以这里自己记账：每次给出的敏捷都累加到 `_granted`，
/// `AfterSideTurnEnd` 里先按 `_granted` 反向施加一次，再交给 `TemporaryPower` 删除自己。
/// </remarks>
public class AnorexiaPower : TemporaryPower
{
    private int _granted;

    public override PowerType Type => PowerType.Buff;

    /// <summary>按「本次获得的饥涸层数」发放敏捷，由 <see cref="GluttonFeed.GainFamished"/> 调用。</summary>
    public async Task GrantDexterity(PlayerChoiceContext ctx, int famishedGained)
    {
        if (famishedGained <= 0 || Amount <= 0) return;
        if (Owner is null) return;

        int gain = Amount * famishedGained;
        _granted += gain;
        await PowerCmd.Apply<DexterityPower>(ctx, Owner, gain, Owner, null);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext ctx, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (Owner is not null && participants.Contains(Owner) && _granted > 0)
        {
            await PowerCmd.Apply<DexterityPower>(ctx, Owner, -_granted, Owner, null);
            _granted = 0;
        }

        await base.AfterSideTurnEnd(ctx, side, participants);
    }
}
