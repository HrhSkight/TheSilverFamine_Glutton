/**
 * ChunChunYuDongPower（蠢蠢欲动）—— 每生成 2 张牌，抽 1 张。
 *
 * 实现要点：
 * 1. 计数器放在 Power 实例字段里（`_generated`），不用 `Amount`：`Amount` 是"每 2 张抽几张"的系数，
 *    两个语义分开才不会互相干扰。换战斗时 Power 会被移除，计数自然归零。
 * 2. `AfterCardGeneratedForCombat` 的 `creator` 可能是 null（敌人给玩家塞牌），必须判空。
 * 3. `Amount` 是"每 N 张抽 Amount 张"里的抽数，默认 1，目前没有卡会把它叠高。
 */

using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Powers;

/// <summary>蠢蠢欲动：生成两张，抽一张。</summary>
public class ChunChunYuDongPower : GluttonPower
{
    private int _generated;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterCardGeneratedForCombat(CardModel card, Player? creator)
    {
        if (creator is null || Owner?.Player is not { } owner || creator != owner)
        {
            return;
        }

        _generated++;
        if (_generated < 2)
        {
            return;
        }

        _generated = 0;
        await CardPileCmd.Draw(new BlockingPlayerChoiceContext(), Amount, owner);
    }
}
