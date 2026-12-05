using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Glutton.Powers;

/// <summary>
/// 厌食症：本回合你无法获得饱食；本回合每次获得饥涸，获得 Amount × 层数 点敏捷。
/// </summary>
/// <remarks>
/// 敏捷**不回收**（用户 m08508：「厌食症的设定上敏捷不会减少」）：
/// 这里直接给常驻的 <see cref="DexterityPower"/>，不做回合末反向扣减。
/// 「本回合」只约束**触发窗口**（这张牌只在这一回合里生效），不约束已经给出的敏捷；
/// 能力自身仍由 `TemporaryPower` 在己方回合结束时移除，所以下回合不会再触发。
/// </remarks>
public class AnorexiaPower : TemporaryPower
{
    public override PowerType Type => PowerType.Buff;

    /// <summary>按「本次获得的饥涸层数」发放敏捷，由 <see cref="GluttonFeed.GainFamished"/> 调用。</summary>
    public async Task GrantDexterity(PlayerChoiceContext ctx, int famishedGained)
    {
        if (famishedGained <= 0 || Amount <= 0) return;
        if (Owner is null) return;

        await PowerCmd.Apply<DexterityPower>(ctx, Owner, Amount * famishedGained, Owner, null);
    }
}
