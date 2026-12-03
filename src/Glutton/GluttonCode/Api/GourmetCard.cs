using MegaCrit.Sts2.Core.Entities.Cards;

namespace Glutton.Api;

/**
 * 【实现思路】
 * 「佳肴」不是一个新类型，而是 Token 牌里的一个子集，需要同时满足两件事：
 *   1) 卡片本身能被打出（技能/攻击），但只从 Token 池进入战斗，不参与奖励抽取；
 *   2) 其它效果能用 `card is GourmetCard` 或 `CardTag.Gourmet` 一次性识别全部 9 张佳肴，
 *      不必逐张枚举——「每消耗一张佳肴就……」这类效果都靠这个判定。
 * 做法：继承 GluttonTokenCard（自带 [Pool(TokenCardPool)] 与 Token 稀有度），
 *       并在 CanonicalTags 里挂上 [CustomEnum] 生成的 CardTag.Gourmet。
 * 注意：不要给佳肴加 CanBeGeneratedByModifiers = false，否则「大宴会!」自己就生成不出佳肴了。
 */
public abstract class GourmetCard(int baseCost, CardType type, TargetType target, bool showInCardLibrary = true)
    : GluttonTokenCard(baseCost, type, target, showInCardLibrary)
{
    /// <summary>给所有佳肴打上专属标签，供「吞食/消耗」类效果统一识别。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Gourmet];
}
