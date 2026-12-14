/**
 * SilverVault（银之宝库）—— 设计稿 v5「卡牌设定」R102：2(1) 费技能（稀有），
 * 将所有玩家的手牌塞满带有「虚无」的「银质火铳+」。自身消耗。
 *
 * 实现思路：
 * 1. 多人卡：效果要覆盖**战斗内所有玩家**（单人时就是自己），所以遍历 `ICombatState.Players`，
 *    而不是只对 `Owner` 生效 —— 否则多人下等于只有自己吃到。
 * 2. 「塞满」= 补到 `CardPile.MaxCardsInHand`（10）张：先按 `10 - 手牌数` 算空位，
 *    逐张生成，避免手牌超上限把界面压爆。
 * 3. 生成的牌必须是**升级版 + 虚无**：`CardGift.Create<SilverMusket>` 建牌时挂 Ethereal，
 *    再 `CardCmd.Upgrade` 升级（+ 版火铳的伤害更高），最后 `CardGift.Give` 进手牌。
 * 4. 虚无让它当回合不打就烧掉，避免一口气 10 张 0 费牌被囤到后面。
 */

using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/// <summary>银之宝库：把所有人的手牌塞满虚无版「银质火铳+」。</summary>
public class SilverVault : GluttonCard
{
    public SilverVault() : base(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
    {
    }

    /// <summary>
    /// 多人卡：卡牌池/奖励/商店等所有获取入口只在多人对局里放出（v0.5.5.0）。
    /// 原版用 <see cref="CardPoolModel.GetUnlockedCards"/> + <see cref="CardMultiplayerConstraint"/>
    /// 做单/多人过滤，单人跑局会按 <c>SingleplayerOnly</c> 剔除本牌。
    /// </summary>
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    /// <summary>本牌属于银质轴。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>自身带「消耗」（设计稿 R102）。</summary>
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    /// <summary>描述里点名了「银质火铳+」，悬停要能预览那张牌的升级版。</summary>
    protected override IEnumerable<IHoverTip> RelatedCardTips =>
    [
        GluttonTips.CardPreview<SilverMusket>(upgrade: true),
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (CombatState is not { } state)
        {
            return;
        }

        foreach (Player player in state.Players)
        {
            // 没有战斗状态（旁观/已离场）或已阵亡的玩家不参与。
            if (player.PlayerCombatState is not { } combatState) continue;
            if (player.Creature is not { IsAlive: true }) continue;

            int room = CardPile.MaxCardsInHand - combatState.Hand.Cards.Count;
            for (int i = 0; i < room; i++)
            {
                CardModel musket = CardGift.Create<SilverMusket>(player, CardKeyword.Ethereal);
                CardCmd.Upgrade(musket);
                await CardGift.Give(player, musket);
            }
        }
    }

    /// <summary>升级：2 费 → 1 费（设计稿 R102 升级列）。</summary>
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
