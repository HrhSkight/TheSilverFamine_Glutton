using Glutton.Character;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace Glutton.Api;

/// <summary>
/// 「佳肴」标记基类：所有佳肴都是 Token 稀有度的牌，且都带 <see cref="GluttonTags.Gourmet"/> 标签，
/// 因此「每消耗一张佳肴」「消耗堆里每张佳肴」这类判定只需 `card is GourmetCard` 或查标签，不用逐张枚举。
/// [Pool] 由 GluttonCard 继承而来（PoolAttribute 是 Inherited = true）。
/// </summary>
public abstract class GourmetCard(int baseCost, CardType type, TargetType target, bool showInCardLibrary = true)
    : GluttonCard(baseCost, type, CardRarity.Token, target, showInCardLibrary)
{
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Gourmet];
}
