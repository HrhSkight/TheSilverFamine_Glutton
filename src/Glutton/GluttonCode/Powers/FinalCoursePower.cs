using Glutton.Api;
using MegaCrit.Sts2.Core.Entities.Powers;

namespace Glutton.Powers;

/// <summary>
/// 终盘：本场战斗中，你获得的[gold]饱食[/gold]会变为[gold]饥涸[/gold]。
/// 用可见能力承载转化状态，取代旧版 GluttonFeed 里的静态转化标记。
/// </summary>
public class FinalCoursePower : GluttonPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;
}
