using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using Glutton.Character;

namespace Glutton.Api;

/// <summary>
/// 本 mod 所有药水的基类：把图标指到自己 pck 里的 png（不依赖图集 .tres）。
/// [Pool] 必须打在抽象基类上（PoolAttribute.Inherited = true），否则
/// CustomPotionModel 构造里的 CustomContentDictionary.AddModel 会抛
/// "must be marked with a PoolAttribute"，ModelDb.Init 在启动期实例化 → 启动即崩。
/// </summary>
[Pool(typeof(GluttonPotionPool))]
public abstract class GluttonPotion : CustomPotionModel
{
    private string Slug => Id.Entry.RemovePrefix().ToLowerInvariant();

    public override string? CustomPackedImagePath => $"{MainFile.ResPath}/images/potions/{Slug}.png";

    public override string? CustomPackedOutlinePath => $"{MainFile.ResPath}/images/potions/{Slug}_outline.png";
}
