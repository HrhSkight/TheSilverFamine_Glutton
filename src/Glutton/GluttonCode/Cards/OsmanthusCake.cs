using BaseLib.Utils;
using Glutton.Api;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「桂花糕」：1 费 TOKEN 佳肴，消耗；主动消耗时抽 2 张牌（升级 3 张）。
 * 它是佳肴里最便宜的"过牌"，把多余的 1 费转化成手牌数量，
 * 用来把银质铺场件或更多佳肴找出来。
 * 实现要点：
 *   1) 抽牌数走 Cards 变量（2），升级 +1；
 *   2) 抽牌统一走 CommonActions.Draw——它读的就是 DynamicVars.Cards，
 *      与卡面 {Cards:diff()} 完全同源，不会出现"描述说 2 张、实际抽 3 张"。
 */
public class OsmanthusCake : GourmetCard
{
    public OsmanthusCake() : base(1, CardType.Skill, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    /// <summary>「佳肴」标签：所有「每消耗/吞食一张佳肴」的效果靠它识别。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Gourmet];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

    public override async Task OnActivelyConsumed(PlayerChoiceContext ctx, CardPlay? play)
    {
        // 抽牌，张数取 Cards 变量（默认 2，升级 3）。
        await CommonActions.Draw(this, ctx);
    }

    /// <summary>升级：抽 2 → 抽 3（设计稿值）。</summary>
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);
}
