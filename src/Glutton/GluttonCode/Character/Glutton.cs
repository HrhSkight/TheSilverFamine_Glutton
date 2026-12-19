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

    public override Color NameColor => new("D9D2F0");

    public override CharacterGender Gender => CharacterGender.Feminine;

    public override int StartingHp => 56;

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
        ModelDb.Card<SitDown>(),
        ModelDb.Card<Taste>()
    ];

    public override IReadOnlyList<RelicModel> StartingRelics => [ModelDb.Relic<SilverForkKnife>()];

    /// <summary>
    /// 战斗左下角的能量计数器。默认走 PlaceholderCharacterModel 的 ironclad 场景（红球），
    /// 所以必须显式换成自己的：BaseLib 的 NEnergyCounter.Create 前缀会用这里的 5 层贴图
    /// 现搭一个 NEnergyCounter。
    ///
    /// 层序即绘制顺序（1 最底、5 最上），其中第 2/3 层挂在 %RotationLayers 下，
    /// 由 NEnergyCounter._Process 按 30°/s、60°/s 旋转（能量为 0 时降为 5/10 而几乎静止）——
    /// 所以动态全靠这两层，贴图由 tools/gen_energy_orb_layers.py 从主图标派生。
    /// </summary>
    public override CustomEnergyCounter? CustomEnergyCounter =>
        new(LayerPath, OutlineColor, BurstColor);

    private const string CounterResRoot = "res://Glutton/images/ui/combat";

    private static string LayerPath(int layer) => layer switch
    {
        1 => $"{CounterResRoot}/glutton_energy_orb.png",   // 球体本体（静态）
        2 => $"{CounterResRoot}/glutton_orb_sheen.png",    // 旋转扫光 30°/s
        3 => $"{CounterResRoot}/glutton_orb_ring.png",     // 旋转流光环 60°/s
        4 => $"{CounterResRoot}/glutton_orb_halo.png",     // 外发光（静态）
        5 => $"{CounterResRoot}/glutton_orb_rim.png",      // 轮廓高光（静态）
        _ => $"{CounterResRoot}/glutton_energy_orb.png"
    };

    private static Color OutlineColor => new("2E1F45");

    private static Color BurstColor => new("DCE4F5");

    /// <summary>
    /// 头像小图（85×85）。原版路径是 <c>ui/top_panel/character_icon_&lt;entry&gt;.png</c>，
    /// 走 <see cref="PlaceholderCharacterModel"/> 时会回退成铁甲战士那张 —— 所以必须显式覆盖，
    /// 否则顶栏 / 存档信息 / 统计页显示的都是红头盔。
    /// 尺寸与 <c>character_icon_ironclad.png</c> 一致（从 pck 的 ctex 头实测 85×85）。
    /// </summary>
    public override string? CustomIconTexturePath => $"{IconResRoot}/character_icon_glutton.png";

    /// <summary>同尺寸的纯白剪影，多人地图上显示队友轮廓用（原版 <c>..._outline.png</c>）。</summary>
    public override string? CustomIconOutlineTexturePath => $"{IconResRoot}/character_icon_glutton_outline.png";

    /// <summary>
    /// 选人界面头像（132×195）。当前使用 2026-12-18 生成的宽幅立绘裁剪版（临时素材）。
    /// </summary>
    public override string? CustomCharacterSelectIconPath => $"{SelectResRoot}/char_select_glutton.png";

    /// <summary>锁定状态头像（132×195）：同图灰度暗化版。</summary>
    public override string? CustomCharacterSelectLockedIconPath => $"{SelectResRoot}/char_select_glutton_locked.png";

    /// <summary>
    /// 运行中左上角的角色图标。原版是一个 <c>ui/character_icons/&lt;entry&gt;_icon.tscn</c> 场景
    /// （单个 TextureRect，FullRect + KeepAspectCentered），PckPacker 不支持打包 .tscn，
    /// 所以这里用 C# 现场搭一个等价的 Control —— 节点结构与属性照抄
    /// <c>scenes/ui/character_icons/ironclad_icon.tscn</c>。
    /// </summary>
    public override Control? CustomIcon
    {
        get
        {
            var texture = ResourceLoader.Load<Texture2D>(CustomIconTexturePath!, null, ResourceLoader.CacheMode.Reuse);
            if (texture == null)
            {
                return null;
            }

            var rect = new TextureRect
            {
                Texture = texture,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                GrowHorizontal = Control.GrowDirection.Both,
                GrowVertical = Control.GrowDirection.Both,
            };
            rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            return rect;
        }
    }

    private const string IconResRoot = "res://Glutton/images/ui/top_panel";

    private const string SelectResRoot = "res://Glutton/images/ui/char_select";
}
