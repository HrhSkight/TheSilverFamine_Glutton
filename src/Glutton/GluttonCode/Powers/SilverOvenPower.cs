/**
 * SilverOvenPower（银质烤箱）—— 在你的回合开始时，将随机「佳肴」加入手牌。
 * 升级版加入的是**升级过的**佳肴（由 SilverOven 按层记录升级态）。
 *
 * 实现思路：
 * 1. 触发点 BeforeHandDraw（抽牌之前），理由同「铸银」：先造牌再抽牌，不吃手牌上限。
 * 2. v0.9.3 起统一走 `GourmetKit.CreateRandom` —— 与「就地取材 / 即兴 / 饱食 / 烘焙 / 值得称赞 / 大宴会!」
 *    同一个出口。此前这里单独用 `CardFactory.GetDistinctForCombat`，后果有二：
 *    ① 它不支持按牌权重（v0.8 起血羹 1/6、线面 1/3），烤箱会绕过权重、把它们当普通佳肴发；
 *    ② 随机获取佳肴的路子分散在两处，v0.8.0 那次实例化回归只在其中一处暴露，另一处是侥幸对的
 *    （`GetDistinctForCombat` 内部自己 `CreateCard`）。同一个语义只留一条实现路径。
 * 3. 每次打出的升级态按下层列表记录，普通/升级烤箱分别生成对应佳肴，互不覆盖。
 * 4. 层数（Amount）= 每回合产出的佳肴张数（重复打出叠加）。
 */

using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Powers;

/// <summary>银质烤箱：每回合免费烤 Amount 份随机佳肴。</summary>
public class SilverOvenPower : GluttonPower
{
    private sealed class InternalData
    {
        public List<bool> UpgradedLayers { get; } = new();
    }

    protected override object? InitInternalData() => new InternalData();

    private InternalData Data => GetInternalData<InternalData>();

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override bool AllowNegative => false;

    internal void AddLayer(bool upgraded) => Data.UpgradedLayers.Add(upgraded);

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext ctx, ICombatState combatState)
    {
        if (player != Owner.Player)
            return;

        // 层数（Amount）= 每回合产出的佳肴张数（重复打出同一张能力牌会叠加）。
        // 与其它「随机获得佳肴」共用同一个出口：权重、实例化、升级都在里面处理。
        int layers = Math.Max(Amount, Data.UpgradedLayers.Count);
        for (int i = 0; i < layers; i++)
        {
            bool upgraded = i < Data.UpgradedLayers.Count && Data.UpgradedLayers[i];
            CardModel? pick = GourmetKit.CreateRandom(player, 1, upgraded).FirstOrDefault();
            if (pick == null)
                continue;

            // v0.5 预改动 #7：交给你的佳肴获得「虚无」——当回合不用就会烧掉。
            // 关键词 + 进手牌统一走 CardGift（它内部用 CardCmd.ApplyKeyword，会刷新徽章）。
            await CardGift.Give(player, pick, PileType.Hand, CardKeyword.Ethereal);
        }
    }
}
