using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using Glutton.Character;
using Godot;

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

    /// <summary>
    /// 描边层：素材缺失时回退到主体图，而不是让引擎去 Load 一个不存在的 png。
    /// </summary>
    /// <remarks>
    /// 探伤 H1：<c>RelicModel.cs:146 IconOutline => ResourceLoader.Load(PackedIconOutlinePath)</c>
    /// 既不判空也不回退，路径不存在时每次渲染都刷两条 <c>ERROR: No loader found for resource</c>，
    /// 且描边层显示为空白（不崩、无提示，所以一直没被察觉）。
    /// v0.7.9 补了 <c>pure_silver_drop_outline.png</c>，这里再加一层兜底：
    /// 以后新加遗物忘了画描边也不会刷错误。
    /// </remarks>
    protected override string PackedIconOutlinePath
    {
        get
        {
            string outline = $"{MainFile.ResPath}/images/relics/{Slug}_outline.png";
            return ResourceLoader.Exists(outline) ? outline : PackedIconPath;
        }
    }

    protected override string BigIconPath => $"{MainFile.ResPath}/images/relics/{Slug}_big.png";
}
