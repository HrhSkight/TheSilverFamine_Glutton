/**
 * 烘焙 —— v0.5.4.3 反馈 12：从「下个回合开始时获得 2(3) 张佳肴」改成「立即获得 2(3) 张随机佳肴」。
 *
 * v0.5.4.5 反馈 1：消耗不再挂在佳肴上，而是挂在**烘焙自己**身上 ——
 * 佳肴是当场吃掉的食材，让它带消耗等于限制了后续的吞食/保留玩法；烘焙是一次性工具，才该消耗。
 *
 * 实现要点：
 *   1) 用 GourmetKit.AddRandomToHand 生成（与饱足同一入口，保证随机池一致）；
 *   2) 生成前后各取一次手牌快照，差集就是这次新加的牌；
 *   3) 用 CardCmd.ApplyKeyword 给新牌挂 Retain（走引擎刷新，卡面立刻出徽章）。
 */

using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/// <summary>烘焙：当场烤好一批佳肴（带保留），这张牌本身带消耗。</summary>
public class Bake : GluttonCard
{
    public Bake() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
    }

    /// <summary>v0.5.4.10 反馈 4：这张牌自己带「消耗」（v0.5.4.5 的注释写了，但关键字一直漏加）。</summary>
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Count", 2m)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        HashSet<CardModel> before = CardPile.GetCards(Owner, PileType.Hand).ToHashSet();

        await GourmetKit.AddRandomToHand(ctx, Owner, DynamicVars["Count"].IntValue);

        foreach (var card in CardPile.GetCards(Owner, PileType.Hand).Where(c => !before.Contains(c)))
        {
            CardCmd.ApplyKeyword(card, CardKeyword.Retain);
        }
    }

    protected override void OnUpgrade() => DynamicVars["Count"].UpgradeValueBy(1m);
}
