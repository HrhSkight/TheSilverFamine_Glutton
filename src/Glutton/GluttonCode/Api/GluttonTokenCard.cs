using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace Glutton.Api;

/**
 * 【实现思路】
 * 问题：GluttonCard 上打了 [Pool(typeof(GluttonCardPool))]，而 PoolAttribute 是 Inherited = true，
 *       BaseLib 在 ContentPatches 里用 modelType.GetCustomAttribute<PoolAttribute>() 取"最近的那个"，
 *       于是所有 Token 牌（前菜、银质三件套、佳肴）也被塞进了角色卡池，
 *       结果它们在奖励/商店/卡牌图鉴里和普通卡一起出现（v0.0.1 反馈第 1 条）。
 * 做法：为 Token 牌单独开一层基类，在它上面重新声明 [Pool(typeof(TokenCardPool))]。
 *       自定义特性"就近覆盖"，所以本类及其子类只会进 Token 池，不再进角色卡池。
 * 边界：Token 池的牌不会被 GetUnlockedCards 抽到，这正是我们想要的——
 *       佳肴只能由「试吃」「大宴会!」这类效果生成，前菜只能由初始遗物「银质刀叉」给。
 */
[Pool(typeof(TokenCardPool))]
public abstract class GluttonTokenCard(
    int baseCost,
    CardType type,
    TargetType target,
    bool showInCardLibrary = true)
    : GluttonCard(baseCost, type, CardRarity.Token, target, showInCardLibrary)
{
}
