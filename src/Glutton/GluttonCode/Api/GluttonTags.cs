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
    [CustomEnum]
    public static CardTag Silver;
}
