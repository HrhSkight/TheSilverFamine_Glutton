/**
 * 烘焙 —— v0.5.4.3 反馈 12：从「下个回合开始时获得 2(3) 张佳肴」改成「立即获得 2(3) 张随机佳肴」。
 *
 * v0.5.4.5 反馈 1：消耗不再挂在佳肴上，而是挂在**烘焙自己**身上 ——
 * 佳肴是当场吃掉的食材，让它带消耗等于限制了后续的吞食/保留玩法；烘焙是一次性工具，才该消耗。
 *
 * 实现要点：
 *   1) 用 GourmetKit.CreateRandom 生成（与饱足同一入口，保证随机池一致）；
 *   2) 只给这次生成的佳肴实例挂 Retain，并经 CardGift.Give 进手牌；
 *      不能用「生成前后手牌快照差集」：蠢蠢欲动可能在生成过程中抽牌，
 *      差集会把抽上来的牌也算进去，错误地给它挂上保留。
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
        foreach (CardModel card in GourmetKit.CreateRandom(Owner, DynamicVars["Count"].IntValue))
        {
            // CardGift.Give 会先用 CardCmd.ApplyKeyword 挂上关键词，再进手牌；
            // 这样蠢蠢欲动随后抽上来的牌不会被误加「保留」。
            await CardGift.Give(Owner, card, PileType.Hand, CardKeyword.Retain);
        }
    }

    protected override void OnUpgrade() => DynamicVars["Count"].UpgradeValueBy(1m);
}
