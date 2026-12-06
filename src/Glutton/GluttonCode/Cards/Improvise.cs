using BaseLib.Utils;
using Glutton.Api;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「即兴料理」：0 费罕见技能 —— 获得 3 格挡；若这张牌是本回合打出的第一张牌，
 * 将一张随机「佳肴」加入手牌。升级：格挡 5。
 *
 * 「本回合第一张」用引擎的战斗历史计数（原版 Normality 同款）：
 * CombatManager.Instance.History.CardPlaysStarted 里数本回合、本玩家打出的张数。
 * 注意这时的计数**已经包含**正在打出的这张牌，所以"第一张"= 计数为 1。
 */
public class Improvise : GluttonCard
{
    public Improvise() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(3, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CommonActions.CardBlock(this, play);

        // 不用 `CombatState!`：战斗态取不到时，null 断言会让这一端抛 NRE、另一端照常给牌，
        // 多人锁步下就是牌组永久分歧。取不到就按"不是本回合第一张"处理（保守，不加牌）。
        int playedThisTurn = -1;
        if (CombatState is { } combatState)
        {
            playedThisTurn = CombatManager.Instance.History.CardPlaysStarted.Count(e =>
                e.HappenedThisTurn(combatState) && e.CardPlay.Player == Owner);
        }

        if (playedThisTurn == 1)
        {
            await GourmetKit.AddRandomToHand(ctx, Owner, 1);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2m);

    /// <summary>金边（条件已满足）：本回合还没打出过任何牌。</summary>
    protected override bool ShouldGlowGoldInternal => HasNotPlayedCardThisTurn();
}
