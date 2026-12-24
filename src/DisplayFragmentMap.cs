// Display fragment map: the Chinese string constants that game code concatenates
// into a sentence before handing the result to a Text/TMP component. Because the
// plugin's UGUI hooks only translate whole strings (exact match), a composed
// sentence never matches a translations.tsv key; the fragments themselves must
// therefore be Korean at the source.
//
// This file has no Unity/Harmony dependency so that tools/DisplayAudit can link
// it and verify every entry against the real Assembly-CSharp.dll. Keep it in
// sync with WorldOfKungfuKoreanPatch.cs (the transpilers read these tables).
//
// Every entry was checked against the decompiled call path: the literals below
// only ever flow into display strings (Text.text / ChatLog / ChatInfo). None of
// them is compared, used as a dictionary key, or stored in a save file.

using System;
using System.Collections.Generic;

namespace WorldOfKungfuKoreanPatch.Display
{
    internal sealed class LiteralTarget
    {
        internal LiteralTarget(string typeName, string methodName, Dictionary<string, string> literals)
        {
            TypeName = typeName;
            MethodName = methodName;
            Literals = literals;
        }

        internal string TypeName { get; }
        internal string MethodName { get; }
        internal Dictionary<string, string> Literals { get; }
    }

    /// <summary>A sentence assembled from fragments; "@key" parts refer to a mapped original.</summary>
    internal sealed class CompositionSample
    {
        internal CompositionSample(string target, params string[] parts)
        {
            Target = target;
            Parts = parts;
        }

        internal string Target { get; }
        internal string[] Parts { get; }
    }

    internal static class DisplayFragmentMap
    {
        internal const string MapExplore = "MapController.Explore";
        internal const string Menu2Open = "Menu2Controller.Open";
        internal const string SkillHoverSkillUI = "SkillHoverShowInfo.SkillUI";
        internal const string FormatDynamicText = "SharedData.FormatDynamicText";

        internal static readonly LiteralTarget[] Targets =
        {
            new LiteralTarget("MapController", "Explore", new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "！！江湖上还未有此属性【", "！！아직 강호에 없는 속성【" },
                { " 对你的好感度<color=green>上升</color>了 ", " 님의 호감도가 <color=green>올랐습니다</color>. 상승폭 " },
                { " 对你的好感度<color=red>降低</color>了 ", " 님의 호감도가 <color=red>내렸습니다</color>. 하락폭 " },
                { "物品【", "물품【" },
                { "】好像发生了很尴尬的事情", "】에 어색한 일이 일어난 것 같다" },
                { "！！江湖上还未有此物品【", "！！아직 강호에 없는 물품【" },
                { "！！江湖上还未有此武功【", "！！아직 강호에 없는 무공【" }
            }),
            new LiteralTarget("Menu2Controller", "Open", new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "好暖和的<color=orange>篝火</color>，烤点什么好呢？", "따뜻한 <color=orange>모닥불</color>이다. 뭘 구워 먹을까?" },
                { "好奇妙的<color=orange>火锅</color>，涮点什么好呢？", "신기한 <color=orange>훠궈</color>다. 뭘 데쳐 먹을까?" },
                { "你想对 <color=orange>", "<color=orange>" },
                { "</color> 做点什么？", "</color>에게 무엇을 할까?" },
                { "商店", "상점" },
                { "你想做点什么？", "무엇을 할까?" }
            }),
            // The 8 target/timing fragments below are measured dead in this build:
            // SkillUI overwrites text4/text6 with "" (IL offsets 0D23-0D2F) before
            // building info = text4 + text6 + text9. They are translated anyway so
            // the method body carries no display-reachable Chinese literal.
            new LiteralTarget("SkillHoverShowInfo", "SkillUI", new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "自身", "자신" },
                { "选中队友", "아군 선택" },
                { "选中敌人", "적 선택" },
                { "选中角色", "캐릭터 선택" },
                { "任意队友", "아군 아무나" },
                { "任意敌人", "적 아무나" },
                { "战斗开始时，", "전투 시작 시," },
                { "行动时，", "행동 시," }
            }),
            new LiteralTarget("SharedData", "FormatDynamicText", new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "写死数值", "이름 없음" }
            })
        };

        // Sentences as the game concatenates them. Parts that start with '@' are
        // originals resolved through the table above; everything else is a
        // placeholder standing in for a runtime value (names, numbers, I18N text).
        internal static readonly CompositionSample[] Samples =
        {
            new CompositionSample(MapExplore,
                "@！！江湖上还未有此属性【", "LV", "】= ", "3"),
            new CompositionSample(MapExplore,
                "폐묘대협", "@ 对你的好感度<color=green>上升</color>了 ", "3", "！"),
            new CompositionSample(MapExplore,
                "폐묘대협", "@ 对你的好感度<color=red>降低</color>了 ", "3", "！"),
            new CompositionSample(MapExplore,
                "@物品【", "고검", "@】好像发生了很尴尬的事情"),
            new CompositionSample(MapExplore,
                "@！！江湖上还未有此物品【", "고검", "】"),
            new CompositionSample(MapExplore,
                "@！！江湖上还未有此武功【", "고검", "】"),
            new CompositionSample(Menu2Open,
                "@好暖和的<color=orange>篝火</color>，烤点什么好呢？"),
            new CompositionSample(Menu2Open,
                "@好奇妙的<color=orange>火锅</color>，涮点什么好呢？"),
            new CompositionSample(Menu2Open,
                "@你想对 <color=orange>", "폐묘대협", "@</color> 做点什么？"),
            new CompositionSample(Menu2Open,
                "@你想做点什么？"),
            new CompositionSample(SkillHoverSkillUI,
                "@自身", "때,"),
            new CompositionSample(SkillHoverSkillUI,
                "@选中队友", "@战斗开始时，", "아군", "피해 10%"),
            new CompositionSample(SkillHoverSkillUI,
                "@任意队友", "@行动时，", "피해 10%"),
            new CompositionSample(FormatDynamicText,
                "@写死数值")
        };

        /// <summary>
        /// Literals whose value is resolved at display time instead of being
        /// replaced in the method body (the value is a save field, so the stored
        /// string stays the original Chinese).
        /// </summary>
        internal static readonly Dictionary<string, string> DisplayTimeLiterals =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                // CharaData.m_NicknameList is MessagePack-serialized into the save,
                // so FormatDynamicText translates the nickname as it is inserted.
                { "破庙大侠", "폐묘대협" }
            };
    }
}
