using BaseLib.Patches.Content;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace Glutton.Api;

/// <summary>
/// 自定义 CardTag。BaseLib 的 [CustomEnum] 会在内容注册阶段把字段编译进 CardTag 枚举，
/// 因此银质卡可以直接把它放进 CanonicalTags。
/// 注意：每个 mod 的自定义枚举字段名必须全局唯一（建议都带 mod 前缀），值顺序决定内部 id。
/// </summary>
public static class GluttonTags
{
    /// <summary>银质：名字里带「银」的卡（设计稿「银质」判定）。</summary>
    [CustomEnum]
    public static CardTag Silver;

    /// <summary>佳肴：9 张「佳肴」系列 Token 牌，供「每消耗一张佳肴」类效果判定。</summary>
    [CustomEnum]
    public static CardTag Gourmet;

    /// <summary>
    /// 是不是银质牌。统一入口：不要在各处写 `card.Tags.Contains(GluttonTags.Silver)`，
    /// 一是空引用都要判一遍，二是以后若改判定口径（比如再加"衍生银质"标签）只需改这里。
    /// </summary>
    public static bool IsSilver(CardModel? card) => card is not null && card.Tags.Contains(Silver);

    /// <summary>所有银质牌的「规范模型」（ModelDb 原型，不是战斗实例），供随机生成/候选池使用。</summary>
    /// <remarks>
    /// 按 <c>Id.Entry</c> 显式排序，理由同 <see cref="GourmetKit.CanonicalPool"/>：
    /// 多人锁步下"取顺序"必须与平台/加载序无关，否则随机池的抽取结果可能两端不同。
    /// </remarks>
    public static List<CardModel> AllSilver() =>
        ModelDb.AllCards.Where(IsSilver).Cast<CardModel>()
            .OrderBy(c => c.Id.Entry, StringComparer.Ordinal)
            .ToList();

    /// <summary>
    /// 这张牌在当前对局模式下是否允许被生成/入池（v0.5.5.0）。
    /// 口径与原版 <see cref="CardPoolModel.GetUnlockedCards"/> 一致：
    /// 单人局排掉 <see cref="CardMultiplayerConstraint.MultiplayerOnly"/> 牌，多人局排掉 <see cref="CardMultiplayerConstraint.SingleplayerOnly"/> 牌。
    /// 我们自己手写的随机候选池（银质烛台、银质天灾）也要过这道，否则多人卡在单人仍会从这些入口冒出来。
    /// </summary>
    public static bool IsAvailableInRun(CardModel card, IRunState? runState)
    {
        if (runState is null)
        {
            return true;
        }

        return card.MultiplayerConstraint == CardMultiplayerConstraint.None
            || card.MultiplayerConstraint == runState.CardMultiplayerConstraint;
    }
}
