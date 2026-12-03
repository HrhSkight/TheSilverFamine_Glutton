using Glutton.Powers;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Glutton.Api;

/**
 * 【实现思路】v0.2.1 的「词条解释」与「关联卡牌预览」。
 *
 * 一、为什么要扫描描述文本，而不是每张卡手动挂提示？
 *   原版是每张卡自己写 `ExtraHoverTips => [FromPower<VulnerablePower>()]`（718 张卡里有 380 张这么写）。
 *   我们的卡有 56 张，且「饱食/饥涸/吞食/银质/佳肴」这五个词在描述里到处都是，
 *   逐个手写既容易漏、又会随着以后改描述而失同步。
 *   所以改成：在基类 ExtraHoverTips 里读本卡描述的**原始文本**，
 *   哪个词出现了就挂哪个词条 —— 描述改了什么，提示就自动跟着变，不会不一致。
 *
 * 二、为什么要用「标题文本」而不是固定中文字符串做判定？
 *   游戏有 zhs/eng 两套文本，写死「饱食」在英文下就失效。
 *   词条标题本身来自本地化表（powers.json / static_hover_tips.json），
 *   拿它的 GetFormattedText() 去比对，就能语言无关地识别。
 *
 * 三、为什么整段包 try/catch？
 *   ExtraHoverTips 会在 ModelDb.Preload、卡牌图鉴、奖励预览等"还没进战斗"的时机被调用，
 *   那时 LocManager 可能尚未加载完 mod 表。宁可不显示提示，也不能因为取文本失败而崩游戏。
 *   （v0.0.1 的启动崩溃就是同类问题：对可能为 null 的资源直接取属性。）
 */
public static class GluttonTips
{
    private static readonly IReadOnlyList<IHoverTip> None = [];

    /// <summary>静态词条：吞食。</summary>
    public static IHoverTip Devour => Static("DEVOUR");

    /// <summary>静态词条：银质。</summary>
    public static IHoverTip Silver => Static("SILVER");

    /// <summary>静态词条：佳肴。</summary>
    public static IHoverTip Gourmet => Static("GOURMET");

    /// <summary>静态词条：主动消耗。</summary>
    public static IHoverTip ActivelyExhaust => Static("ACTIVE_EXHAUST");

    /// <summary>按描述文本自动挂上本卡涉及的词条解释。</summary>
    public static IReadOnlyList<IHoverTip> ConceptTips(CardModel card)
    {
        string text;
        try
        {
            text = card.Description.GetRawText();
        }
        catch
        {
            // 本地化表还没就绪（ModelDb.Preload 阶段）或该卡缺条目：不挂提示即可。
            return None;
        }

        if (string.IsNullOrWhiteSpace(text)) return None;

        var tips = new List<IHoverTip>(6);

        // 两个核心机制：走 Power 提示，能显示能力图标与完整规则。
        AddPower<SatedPower>(tips, text);
        AddPower<FamishedPower>(tips, text);

        // 四个自定义概念：走 static_hover_tips（原版「格挡」「烹饪」也是这么做的）。
        AddStatic(tips, text, "DEVOUR");
        AddStatic(tips, text, "SILVER");
        AddStatic(tips, text, "GOURMET");
        AddStatic(tips, text, "ACTIVE_EXHAUST");

        // 通用词条：和原版卡一样，提到就解释。
        AddStaticTip(tips, text, StaticHoverTip.Block);
        AddPower<StrengthPower>(tips, text);
        AddPower<WeakPower>(tips, text);
        AddPower<VulnerablePower>(tips, text);

        return tips;
    }

    /// <summary>
    /// 关联卡牌预览用的提示（如「银枪列队」旁边显示「银质火铳」「银质液珠」）。
    /// 注意这里必须用 **FromCard**（只带卡面预览），
    /// 不能用 FromCardWithCardHoverTips —— 后者的语义是"预览这张卡 + 它自己的全部提示"，
    /// 而银质火铳与银质液珠互相引用，会无限递归。
    /// </summary>
    public static IHoverTip CardPreview<T>(bool upgrade = false) where T : CardModel
        => HoverTipFactory.FromCard<T>(upgrade);

    private static void AddPower<T>(List<IHoverTip> tips, string text) where T : PowerModel
    {
        try
        {
            var model = ModelDb.Power<T>();
            var title = model.Title.GetFormattedText();
            if (string.IsNullOrWhiteSpace(title)) return;
            if (!text.Contains(title, StringComparison.Ordinal)) return;
            tips.Add(HoverTipFactory.FromPower<T>());
        }
        catch
        {
            // 该 Power 未注册（或本地化未就绪）时静默跳过。
        }
    }

    private static void AddStatic(List<IHoverTip> tips, string text, string key)
    {
        try
        {
            var title = new LocString("static_hover_tips", key + ".title").GetFormattedText();
            if (string.IsNullOrWhiteSpace(title)) return;
            if (!text.Contains(title, StringComparison.Ordinal)) return;
            tips.Add(Static(key));
        }
        catch
        {
            // mod 的 static_hover_tips 还没合并进来：跳过。
        }
    }

    private static void AddStaticTip(List<IHoverTip> tips, string text, StaticHoverTip tip)
    {
        // 原版静态词条（BLOCK 等）的标题在 static_hover_tips 里，按标题文本判定。
        // 键名必须走 StringHelper.Slugify（"ReplayDynamic" -> "REPLAY_DYNAMIC"），
        // 不能直接 ToLower —— 表里的键是全大写蛇形，大小写不匹配会取不到标题、提示静默丢失。
        try
        {
            var title = new LocString("static_hover_tips", StringHelper.Slugify(tip.ToString()) + ".title").GetFormattedText();
            if (string.IsNullOrWhiteSpace(title)) return;
            if (!text.Contains(title, StringComparison.Ordinal)) return;
            tips.Add(HoverTipFactory.Static(tip));
        }
        catch
        {
        }
    }

    private static IHoverTip Static(string key) =>
        new HoverTip(
            new LocString("static_hover_tips", key + ".title"),
            new LocString("static_hover_tips", key + ".description"));
}