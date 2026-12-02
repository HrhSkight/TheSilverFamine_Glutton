using BaseLib.Abstracts;
using BaseLib.Extensions;

namespace Glutton.Api;

/// <summary>
/// 本 mod 所有遗物的基类：把图标直接指到自己 pck 里的 png。
/// </summary>
public abstract class GluttonRelic : CustomRelicModel
{
    private string Slug => Id.Entry.RemovePrefix().ToLowerInvariant();

    public override string PackedIconPath => $"{MainFile.ResPath}/images/relics/{Slug}.png";

    protected override string PackedIconOutlinePath => $"{MainFile.ResPath}/images/relics/{Slug}_outline.png";

    protected override string BigIconPath => $"{MainFile.ResPath}/images/relics/{Slug}_big.png";
}
