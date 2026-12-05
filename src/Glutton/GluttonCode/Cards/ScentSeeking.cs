using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「寻香」：0 费稀有攻击（稀有位里的"免费收益"），造成 3 点伤害（升级 4 点）；
 * **每当你获得饱食，就把这张牌放入手牌** —— 它是饱食轴的"发动机"：
 * 喂得越勤，这张牌回来越频繁，形成"喂食 → 免费输出 → 再造饱食"的循环。
 *
 * 实现要点：
 *   1) 回手不是自己监听，而是由机制层统一广播：GluttonFeed.GainSated 在每次
 *      成功获得饱食后调用 PullIntoHand —— 这样"从任何来源获得的饱食"都能触发，
 *      包括吞食、佳肴、能力，不需要每张产粮卡各写一遍。
 *   2) 从抽牌堆/弃牌堆/消耗堆三处找：设计稿写的是"将这张牌放入手中"，
 *      没有限定从哪里回来，消耗堆回来的版本更符合"香气又飘回来"的意象。
 *   3) 已经在手牌里的不重复搬动（CardPileCmd.Add 对同堆会走空操作，但仍显式跳过以免动画抖动）。
 */
public class ScentSeeking : GluttonCard
{
    public ScentSeeking() : base(0, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(3m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target, "play.Target");

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(ctx);
    }

    /// <summary>升级：6 → 8 点伤害。</summary>
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1m);

    /// <summary>
    /// 由 GluttonFeed.GainSated 在每次获得饱食后调用：把所有「寻香」从各个堆里收回手牌。
    /// </summary>
    internal static async Task PullIntoHand(PlayerChoiceContext ctx, Player player)
    {
        var candidates = CardPile
            .GetCards(player, PileType.Draw, PileType.Discard, PileType.Exhaust)
            .OfType<ScentSeeking>()
            .ToList();

        foreach (var card in candidates)
        {
            await CardPileCmd.Add(card, PileType.Hand);
        }
    }
}
