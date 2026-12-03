using BaseLib.Abstracts;
using Glutton.Api;
using Glutton.Cards;
using Glutton.Relics;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using Godot;

namespace Glutton.Character;

/// <summary>
/// 角色「贪食」。继承 PlaceholderCharacterModel：场景/图标/音效全部复用原版 ironclad，
/// 原型阶段因此不需要任何角色美术资源。
/// </summary>
public class Glutton : PlaceholderCharacterModel
{
    /// <summary>
    /// 角色标识。游戏的 Player.CharacterId 是 ModelId，实际取值为 Id.Entry，
    /// 即「前缀 + 类名 slug」= GLUTTON-GLUTTON；本地化 key 因此是 GLUTTON-GLUTTON.title。
    /// </summary>
    public const string CharacterId = "Glutton";

    public override Color NameColor => new("c8a24a");

    public override CharacterGender Gender => CharacterGender.Neutral;

    public override int StartingHp => 48;

    public override CardPoolModel CardPool => ModelDb.CardPool<GluttonCardPool>();

    public override RelicPoolModel RelicPool => ModelDb.RelicPool<GluttonRelicPool>();

    public override PotionPoolModel PotionPool => ModelDb.PotionPool<GluttonPotionPool>();

    public override IEnumerable<CardModel> StartingDeck =>
    [
        // 用本角色自己的打击/防御：原版 StrikeIronclad/DefendIronclad 的 Pool 是铁甲战士卡池，
        // 引擎变形时取原牌的 Pool，会导致"变化卡牌"产出战士牌（v0.1.0 反馈第 2 条）。
        ModelDb.Card<GluttonStrike>(),
        ModelDb.Card<GluttonStrike>(),
        ModelDb.Card<GluttonStrike>(),
        ModelDb.Card<GluttonStrike>(),
        ModelDb.Card<GluttonDefend>(),
        ModelDb.Card<GluttonDefend>(),
        ModelDb.Card<GluttonDefend>(),
        ModelDb.Card<GluttonDefend>(),
        ModelDb.Card<GluttonDefend>(),
        ModelDb.Card<Taste>()
    ];

    public override IReadOnlyList<RelicModel> StartingRelics => [ModelDb.Relic<SilverForkKnife>()];
}
