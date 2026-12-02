using BaseLib.Patches.Content;
using MegaCrit.Sts2.Core.Entities.Cards;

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
}
