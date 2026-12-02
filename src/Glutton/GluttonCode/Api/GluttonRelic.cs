using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using Glutton.Character;

namespace Glutton.Api;

/// <summary>
/// 本 mod 所有遗物的基类：把图标直接指到自己 pck 里的 png。
/// [Pool] 必须打在抽象基类上（PoolAttribute.Inherited = true，子类自动继承）：
/// 缺了它，CustomRelicModel 的构造里 CustomContentDictionary.AddModel 会抛
/// "Model ... must be marked with a PoolAttribute"，而 ModelDb.Init 在启动期实例化所有模型 → 启动即崩。
/// 详见 debug/Lead-致命错误-启动崩溃-PoolAttribute.md
/// </summary>
[Pool(typeof(GluttonRelicPool))]
public abstract class GluttonRelic : CustomRelicModel
{
    private string Slug => Id.Entry.RemovePrefix().ToLowerInvariant();

    public override string PackedIconPath => $"{MainFile.ResPath}/images/relics/{Slug}.png";

    protected override string PackedIconOutlinePath => $"{MainFile.ResPath}/images/relics/{Slug}_outline.png";

    protected override string BigIconPath => $"{MainFile.ResPath}/images/relics/{Slug}_big.png";
}
