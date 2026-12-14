/**
 * GatheringMoment（小聚时刻）—— 设计稿 v5「卡牌设定」R103：1 费技能（稀有），
 * 在所有队友手中加入两张「佳肴」，它们可以被免费打出。升级：加入的两张是升级过的。
 *
 * 实现思路：
 * 1. 多人卡：遍历 `ICombatState.Players`，给**每个**在战玩家发牌（单人时就是自己）。
 * 2. 随机佳肴统一走 `GourmetKit.CreateRandom` —— 与「饱足/烘焙」共用同一候选池（已按 Id 排序，
 *    多人同种子结果一致），不另写一套随机逻辑。
 * 3. 「免费打出」用 `EnergyCost.SetThisTurnOrUntilPlayed(0)`：本回合免费、且保留到被打出为止，
 *    与 `CardModel.SetToFreeThisTurn` 同一入口，卡面费用会立刻显示 0。
 * 4. 升级只改「发的是升级过的佳肴」，张数不变，所以 `OnUpgrade` 不额外改数值，靠 `IsUpgraded` 判断。
 */

using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/// <summary>小聚时刻：给所有人手上各塞两份免费佳肴。</summary>
public class GatheringMoment : GluttonCard
{
    public GatheringMoment() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
    {
    }

    /// <summary>
    /// 多人卡：卡牌池/奖励/商店等所有获取入口只在多人对局里放出（v0.5.5.0）。
    /// 原版用 <see cref="CardPoolModel.GetUnlockedCards"/> + <see cref="CardMultiplayerConstraint"/>
    /// 做单/多人过滤，单人跑局会按 <c>SingleplayerOnly</c> 剔除本牌。
    /// </summary>
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    /// <summary>每人发几张（设计稿 2 张）。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (CombatState is not { } state)
        {
            return;
        }

        int count = DynamicVars.Cards.IntValue;

        foreach (Player player in state.Players)
        {
            if (player.PlayerCombatState is null) continue;
            if (player.Creature is not { IsAlive: true }) continue;

            foreach (CardModel card in GourmetKit.CreateRandom(player, count, IsUpgraded))
            {
                // 本回合免费，且保留到被打出（卡面费用立刻变 0）。
                card.EnergyCost.SetThisTurnOrUntilPlayed(0);
                await CardGift.Give(player, card);
            }
        }
    }

    /// <summary>
    /// 升级：发出去的两张佳肴变成升级版。张数不变、没有数值变量要改，
    /// 所以这里不改 DynamicVars，只靠 <see cref="CardModel.IsUpgraded"/> 在 OnPlay 里分支。
    /// </summary>
    protected override void OnUpgrade()
    {
    }
}
