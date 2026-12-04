/**
 * SilverOvenPower（银质烤箱）—— 设计稿 R134 对应的能力：在你的回合开始时，将一张随机「佳肴」加入手牌。
 * 升级版（卡牌升级后 Amount = 1）加入的是**升级过的**佳肴。
 *
 * 实现思路：
 * 1. 触发点 BeforeHandDraw（抽牌之前），理由同「铸银」：先造牌再抽牌，不吃手牌上限。
 * 2. 随机取牌靠 CardFactory.GetDistinctForCombat（原版 InfernalBlade / 试吃 同法），
 *    候选池 = ModelDb.AllCards 里所有 GourmetCard，新增佳肴自动纳入。
 * 3. "升级版 / 未升级版"用 Amount 传进来（1 = 升级过），避免在 Power 里读卡牌状态。
 * 4. 取 1 张就够：设计稿是"一张随机佳肴"。
 */

using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Powers;

/// <summary>银质烤箱：每回合免费烤一份随机佳肴。</summary>
public class SilverOvenPower : GluttonPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override bool AllowNegative => false;

    /// <summary>是否给出升级过的佳肴（由 SilverOven 挂载时写入；多张烤箱取并集）。</summary>
    public bool GivesUpgraded { get; set; }

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext ctx, ICombatState combatState)
    {
        if (player != Owner.Player)
            return;

        // 候选池：所有「佳肴」（GourmetCard 基类）。
        var gourmets = GourmetKit.CanonicalPool();
        if (gourmets.Count == 0)
            return;

        var pick = CardFactory.GetDistinctForCombat(
            player, gourmets, 1, player.RunState.Rng.CombatCardGeneration).FirstOrDefault();

        if (pick == null)
            return;

        // 开关来自卡牌升级态（见 GivesUpgraded 注释）。
        if (GivesUpgraded)
            CardCmd.Upgrade(pick);

        // v0.5 预改动 #7：交给你的佳肴获得「虚无」——当回合不用就会烧掉。
        CardCmd.ApplyKeyword(pick, CardKeyword.Ethereal);

        await CardPileCmd.AddGeneratedCardToCombat(pick, PileType.Hand, player);
    }
}
