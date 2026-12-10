using Glutton.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Glutton.Powers;

/**
 * 「就坐」的临时敏捷：继承原版 TemporaryDexterityPower，按约定
 *   - InternallyAppliedPower 自动给 DexterityPower；
 *   - 该方回合结束时自动反向扣回；
 *   - Title 直接取 OriginModel（卡牌）的标题，所以不需要额外本地化键。
 */
public class SitDownDexterityPower : TemporaryDexterityPower
{
    public override AbstractModel OriginModel => ModelDb.Card<SitDown>();
}
