using BaseLib.Abstracts;
using BaseLib.Extensions;

namespace Glutton.Api;

/// <summary>
/// 本 mod 所有能力的基类：图标走 &lt;ResPath&gt;/images/powers/&lt;slug&gt;.png（64x64）。
/// </summary>
public abstract class GluttonPower : CustomPowerModel
{
    private string Slug => Id.Entry.RemovePrefix().ToLowerInvariant();

    public override string? CustomPackedIconPath => $"{MainFile.ResPath}/images/powers/{Slug}.png";
}
