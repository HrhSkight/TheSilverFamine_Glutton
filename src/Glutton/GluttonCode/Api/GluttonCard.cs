using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using Glutton.Character;

namespace Glutton.Api;

/// <summary>
/// 本 mod 所有卡的基类：统一卡池归属与卡图路径。
/// [Pool] 打在抽象基类上即可，BaseLib 会把所有子类收进该卡池。
/// </summary>
[Pool(typeof(GluttonCardPool))]
public abstract class GluttonCard(
    int baseCost,
    CardType type,
    CardRarity rarity,
    TargetType target,
    bool showInCardLibrary = true)
    : CustomCardModel(baseCost, type, rarity, target, showInCardLibrary)
{
    /// <summary>
    /// 占位卡图：Glutton/images/cards/glutton/&lt;slug&gt;.png
    /// 缺图时 BaseLib/原版会回退到默认卡面并打日志，不会崩。
    /// </summary>
    public override string? CustomPortraitPath =>
        $"{MainFile.ResPath}/images/cards/glutton/{Id.Entry.RemovePrefix().ToLowerInvariant()}.png";
}
