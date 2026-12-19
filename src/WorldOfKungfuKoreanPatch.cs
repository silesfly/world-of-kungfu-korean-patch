using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace WorldOfKungfuKoreanPatch
{
    [BepInPlugin("com.hyupwiki.twokf.koreanpatch", "World of Kungfu Korean Patch (대강호: 창룡과 백조 한국어 패치)", "1.0.1")]
    public sealed class TwokfKoreanPatchPlugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static string PluginDir;

        internal static readonly Dictionary<string, string> KoMap = new Dictionary<string, string>(40000, StringComparer.Ordinal);

        internal static Font KoreanSansFont;
        internal static Font KoreanSerifFont;
        internal static Font KoreanLegacyFont;
        internal static TMP_FontAsset KoreanSansTmp;
        internal static TMP_FontAsset KoreanSerifTmp;

        private static bool _fontsInitialized;
        private static readonly HashSet<int> OrigFontHasHangul = new HashSet<int>();
        private static readonly HashSet<int> OrigFontNoHangul = new HashSet<int>();

        [ThreadStatic]
        internal static bool InTextHook;

        private Harmony _harmony;

        private void Awake()
        {
            Log = Logger;
            PluginDir = Path.GetDirectoryName(Info.Location) ?? AppDomain.CurrentDomain.BaseDirectory;

            LoadTsv(Path.Combine(PluginDir, "data", "translations.tsv"));
            LoadTsv(Path.Combine(PluginDir, "data", "translations_extra.tsv"));
            TryInitFonts();

            SceneManager.sceneLoaded += OnSceneLoaded;

            _harmony = new Harmony("com.hyupwiki.twokf.koreanpatch");
            foreach (var type in Assembly.GetExecutingAssembly().GetTypes())
            {
                if (type.GetCustomAttribute<HarmonyPatch>() == null)
                    continue;
                try
                {
                    _harmony.CreateClassProcessor(type).Patch();
                }
                catch (Exception ex)
                {
                    Log.LogWarning($"Harmony patch skipped for {type.Name}: {ex.Message}");
                }
            }

            StartCoroutine(DelayedInitialSweep());
            Log.LogInfo(
                $"World of Kungfu Korean Patch v1.0.1 ready | Strings={KoMap.Count}, " +
                $"SansTmp={(KoreanSansTmp != null ? "OK" : "NULL")}, LegacyFont={(KoreanLegacyFont != null ? "OK" : "NULL")}");
        }

        private IEnumerator DelayedInitialSweep()
        {
            yield return null;
            TryInitFonts();
            SweepLoadedUi();
            yield return new WaitForSeconds(0.5f);
            SweepLoadedUi();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            TryInitFonts();
            SweepLoadedUi();
        }

        private static string UnescapeTsv(string s)
        {
            if (string.IsNullOrEmpty(s) || s.IndexOf('\\') < 0)
                return s;
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '\\' && i + 1 < s.Length)
                {
                    char c = s[i + 1];
                    if (c == 'n') { sb.Append('\n'); i++; continue; }
                    if (c == 'r') { sb.Append('\r'); i++; continue; }
                    if (c == 't') { sb.Append('\t'); i++; continue; }
                    if (c == '\\') { sb.Append('\\'); i++; continue; }
                }
                sb.Append(s[i]);
            }
            return sb.ToString();
        }

        private static void LoadTsv(string path)
        {
            if (!File.Exists(path))
                return;
            foreach (var line in File.ReadLines(path, Encoding.UTF8))
            {
                if (string.IsNullOrEmpty(line)) continue;
                int tab = line.IndexOf('\t');
                if (tab <= 0) continue;
                string key = UnescapeTsv(line.Substring(0, tab));
                string val = UnescapeTsv(line.Substring(tab + 1));
                if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(val))
                {
                    KoMap[key] = val;
                }
            }
        }

        internal static void TryInitFonts()
        {
            if (_fontsInitialized)
                return;
            try
            {
                string fontsDir = Path.Combine(PluginDir, "fonts");
                string sansPath = Path.Combine(fontsDir, "NotoSansKR-Medium.ttf");
                string serifPath = Path.Combine(fontsDir, "SongMyung-Regular.ttf");

                if (KoreanSansFont == null && File.Exists(sansPath))
                {
                    KoreanSansFont = new Font(sansPath);
                    KoreanSansFont.name = "TWOKF_NotoSansKR";
                    KoreanSansFont.hideFlags = HideFlags.HideAndDontSave;
                }
                if (KoreanSerifFont == null && File.Exists(serifPath))
                {
                    KoreanSerifFont = new Font(serifPath);
                    KoreanSerifFont.name = "TWOKF_SongMyung";
                    KoreanSerifFont.hideFlags = HideFlags.HideAndDontSave;
                }
                if (KoreanLegacyFont == null)
                {
                    KoreanLegacyFont = KoreanSansFont
                        ?? Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "NanumGothic", "Gulim" }, 24);
                    if (KoreanLegacyFont != null)
                        KoreanLegacyFont.hideFlags = HideFlags.HideAndDontSave;
                }

                if (KoreanSansFont != null && KoreanSansTmp == null)
                {
                    KoreanSansTmp = TMP_FontAsset.CreateFontAsset(
                        KoreanSansFont, 90, 9, GlyphRenderMode.SDFAA,
                        2048, 2048, AtlasPopulationMode.Dynamic, true);
                    if (KoreanSansTmp != null)
                    {
                        KoreanSansTmp.name = "TWOKF_NotoSansKR_SDF";
                        KoreanSansTmp.hideFlags = HideFlags.HideAndDontSave;
                        if (KoreanSansTmp.material != null)
                            KoreanSansTmp.material.hideFlags = HideFlags.HideAndDontSave;
                    }
                }
                if (KoreanSerifFont != null && KoreanSerifTmp == null)
                {
                    KoreanSerifTmp = TMP_FontAsset.CreateFontAsset(
                        KoreanSerifFont, 90, 9, GlyphRenderMode.SDFAA,
                        2048, 2048, AtlasPopulationMode.Dynamic, true);
                    if (KoreanSerifTmp != null)
                    {
                        KoreanSerifTmp.name = "TWOKF_SongMyung_SDF";
                        KoreanSerifTmp.hideFlags = HideFlags.HideAndDontSave;
                        if (KoreanSerifTmp.material != null)
                            KoreanSerifTmp.material.hideFlags = HideFlags.HideAndDontSave;
                    }
                }

                if (KoreanSansTmp != null || KoreanLegacyFont != null)
                {
                    _fontsInitialized = true;
                    InjectIntoAllLoadedTmpFonts();
                }
            }
            catch (Exception ex)
            {
                Log.LogWarning($"TryInitFonts exception: {ex.Message}");
            }
        }

        internal static bool HasCjk(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c >= '\u4e00' && c <= '\u9fff')
                    return true;
            }
            return false;
        }

        internal static string TranslateOrKeep(string zh, string fallback)
        {
            if (!string.IsNullOrEmpty(zh) && KoMap.TryGetValue(zh, out string ko))
                return ko;
            if (!string.IsNullOrEmpty(fallback) && KoMap.TryGetValue(fallback, out ko))
                return ko;
            return fallback;
        }

        internal static bool TryTranslate(string src, out string ko)
        {
            ko = null;
            if (string.IsNullOrEmpty(src)) return false;
            if (KoMap.TryGetValue(src, out ko)) return true;
            // Also try with | <-> \n normalization for LangSelect UI labels
            if (src.IndexOf('\n') >= 0 && KoMap.TryGetValue(src.Replace('\n', '|'), out ko))
            {
                ko = ko.Replace('|', '\n');
                return true;
            }
            return false;
        }

        private static bool IsCalligraphyFontName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return name.IndexOf("楷", StringComparison.Ordinal) >= 0
                || name.IndexOf("书", StringComparison.Ordinal) >= 0
                || name.IndexOf("書", StringComparison.Ordinal) >= 0
                || name.IndexOf("毛笔", StringComparison.Ordinal) >= 0
                || name.IndexOf("Title", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Song", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        internal static void EnsureUiFont(Text uiText)
        {
            if (uiText == null) return;
            if (!_fontsInitialized) TryInitFonts();
            if (KoreanLegacyFont == null) return;

            var cur = uiText.font;
            if (cur == KoreanLegacyFont || cur == KoreanSansFont || cur == KoreanSerifFont)
                return;

            if (cur != null)
            {
                int fid = cur.GetInstanceID();
                if (OrigFontHasHangul.Contains(fid))
                    return;
                if (!OrigFontNoHangul.Contains(fid))
                {
                    bool supports = cur.HasCharacter('가') && cur.HasCharacter('한') && cur.HasCharacter('협');
                    if (supports)
                    {
                        OrigFontHasHangul.Add(fid);
                        return;
                    }
                    OrigFontNoHangul.Add(fid);
                }
            }
            string origName = cur != null ? cur.name : string.Empty;
            uiText.font = (KoreanSerifFont != null && IsCalligraphyFontName(origName))
                ? KoreanSerifFont
                : KoreanLegacyFont;
        }

        internal static void EnsureTmpFallback(TMP_FontAsset fontAsset)
        {
            if (fontAsset == null) return;
            if (!_fontsInitialized) TryInitFonts();
            if (KoreanSansTmp == null || fontAsset == KoreanSansTmp || fontAsset == KoreanSerifTmp)
                return;

            var preferred = (KoreanSerifTmp != null && IsCalligraphyFontName(fontAsset.name))
                ? KoreanSerifTmp
                : KoreanSansTmp;

            if (fontAsset.fallbackFontAssetTable == null)
                fontAsset.fallbackFontAssetTable = new List<TMP_FontAsset>();
            if (!fontAsset.fallbackFontAssetTable.Contains(preferred))
                fontAsset.fallbackFontAssetTable.Insert(0, preferred);
            if (preferred != KoreanSansTmp && !fontAsset.fallbackFontAssetTable.Contains(KoreanSansTmp))
                fontAsset.fallbackFontAssetTable.Add(KoreanSansTmp);
        }

        internal static void InjectIntoAllLoadedTmpFonts()
        {
            if (KoreanSansTmp == null) return;
            try
            {
                var globals = TMP_Settings.fallbackFontAssets;
                if (globals != null)
                {
                    if (!globals.Contains(KoreanSansTmp))
                        globals.Add(KoreanSansTmp);
                    if (KoreanSerifTmp != null && !globals.Contains(KoreanSerifTmp))
                        globals.Add(KoreanSerifTmp);
                }
            }
            catch { }

            foreach (var fa in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                EnsureTmpFallback(fa);
            }
        }

        internal static void SweepLoadedUi()
        {
            InjectIntoAllLoadedTmpFonts();
            foreach (var uiText in Resources.FindObjectsOfTypeAll<Text>())
            {
                if (uiText == null) continue;
                EnsureUiFont(uiText);
                string cur = uiText.text;
                if (!string.IsNullOrEmpty(cur) && HasCjk(cur) && TryTranslate(cur, out string ko))
                {
                    InTextHook = true;
                    try { uiText.text = ko; }
                    finally { InTextHook = false; }
                }
            }
            foreach (var tmp in Resources.FindObjectsOfTypeAll<TMP_Text>())
            {
                if (tmp == null) continue;
                if (tmp.font != null) EnsureTmpFallback(tmp.font);
                string cur = tmp.text;
                if (!string.IsNullOrEmpty(cur) && HasCjk(cur) && TryTranslate(cur, out string ko))
                {
                    InTextHook = true;
                    try { tmp.text = ko; }
                    finally { InTextHook = false; }
                }
            }
        }
    }

    // 1. All 15 *_TransDict tables loaded into gang_tableI18n
    [HarmonyPatch(typeof(gang_tableI18n), nameof(gang_tableI18n.AddLoad))]
    internal static class Patch_gang_tableI18n_AddLoad
    {
        private static readonly FieldInfo RowDictField = AccessTools.Field(typeof(gang_tableI18n), "rowDict");

        private static void Postfix(gang_tableI18n __instance, string tableName)
        {
            if (__instance == null || RowDictField == null) return;
            if (RowDictField.GetValue(__instance) is Dictionary<string, Dictionary<string, gang_tableI18n.Row>> allDict
                && allDict.TryGetValue(tableName, out var tbl))
            {
                foreach (var row in tbl.Values)
                {
                    if (row == null || string.IsNullOrEmpty(row.zh_CH)) continue;
                    if (TwokfKoreanPatchPlugin.KoMap.TryGetValue(row.zh_CH, out string ko))
                    {
                        row.zh_CH = ko;
                        row.zh_TW = ko;
                        row.en_US = ko;
                        row.ja_JP = ko;
                    }
                }
            }
        }
    }

    // 2. Direct-i18n tables: e02, e04, e07, f01, f02, t01
    [HarmonyPatch(typeof(gang_e02Table), nameof(gang_e02Table.InitLanguage))]
    internal static class Patch_gang_e02Table_InitLanguage
    {
        private static void Postfix(gang_e02Table __instance)
        {
            if (__instance == null) return;
            foreach (var row in __instance.GetRowList())
            {
                row.side_Trans = TwokfKoreanPatchPlugin.TranslateOrKeep(row.side, row.side_Trans);
                row.chating_Trans = TwokfKoreanPatchPlugin.TranslateOrKeep(row.chating, row.chating_Trans);
            }
        }
    }

    [HarmonyPatch(typeof(gang_e04Table), nameof(gang_e04Table.InitLanguage))]
    internal static class Patch_gang_e04Table_InitLanguage
    {
        private static void Postfix(gang_e04Table __instance)
        {
            if (__instance == null) return;
            foreach (var row in __instance.GetRowList())
            {
                row.name_Trans = TwokfKoreanPatchPlugin.TranslateOrKeep(row.name_chn, row.name_Trans);
            }
        }
    }

    [HarmonyPatch(typeof(gang_e07Table), nameof(gang_e07Table.InitLanguage))]
    internal static class Patch_gang_e07Table_InitLanguage
    {
        private static void Postfix(gang_e07Table __instance)
        {
            if (__instance == null) return;
            foreach (var row in __instance.GetRowList())
            {
                row.name_Trans = TwokfKoreanPatchPlugin.TranslateOrKeep(row.name_chn, row.name_Trans);
            }
        }
    }

    [HarmonyPatch(typeof(gang_f01Table), nameof(gang_f01Table.InitLanguage))]
    internal static class Patch_gang_f01Table_InitLanguage
    {
        private static void Postfix(gang_f01Table __instance)
        {
            if (__instance == null) return;
            foreach (var row in __instance.GetRowList())
            {
                row.note_Trans = TwokfKoreanPatchPlugin.TranslateOrKeep(row.note, row.note_Trans);
            }
        }
    }

    [HarmonyPatch(typeof(gang_f02Table), nameof(gang_f02Table.InitLanguage))]
    internal static class Patch_gang_f02Table_InitLanguage
    {
        private static void Postfix(gang_f02Table __instance)
        {
            if (__instance == null) return;
            foreach (var row in __instance.GetRowList())
            {
                row.Title_Trans = TwokfKoreanPatchPlugin.TranslateOrKeep(row.Title, row.Title_Trans);
                row.Line_Trans = TwokfKoreanPatchPlugin.TranslateOrKeep(row.Line, row.Line_Trans);
            }
        }
    }

    [HarmonyPatch(typeof(gang_t01Table), nameof(gang_t01Table.InitLanguage))]
    internal static class Patch_gang_t01Table_InitLanguage
    {
        private static void Postfix(gang_t01Table __instance)
        {
            if (__instance == null) return;
            foreach (var row in __instance.GetRowList())
            {
                row.str_Trans = TwokfKoreanPatchPlugin.TranslateOrKeep(row.CHN, row.str_Trans);
            }
        }
    }

    // 3. Ensure SelectLangObject activates the primary CJK-sized layout object (translated to Korean)
    [HarmonyPatch(typeof(SelectLangObject), "Start")]
    internal static class Patch_SelectLangObject_Start
    {
        private static readonly FieldInfo FText = AccessTools.Field(typeof(SelectLangObject), "text");
        private static readonly FieldInfo FEn = AccessTools.Field(typeof(SelectLangObject), "text_EN");
        private static readonly FieldInfo FCht = AccessTools.Field(typeof(SelectLangObject), "text_CHT");
        private static readonly FieldInfo FJpn = AccessTools.Field(typeof(SelectLangObject), "text_JPN");

        private static void Postfix(SelectLangObject __instance)
        {
            if (__instance == null || FText == null) return;
            var goMain = FText.GetValue(__instance) as GameObject;
            if (goMain != null)
            {
                goMain.SetActive(true);
                if (FEn?.GetValue(__instance) is GameObject goEn) goEn.SetActive(false);
                if (FCht?.GetValue(__instance) is GameObject goCht) goCht.SetActive(false);
                if (FJpn?.GetValue(__instance) is GameObject goJpn) goJpn.SetActive(false);
            }
        }
    }

    // 4. UGUI Text & TMP_Text font + fallback CJK translation hooks
    [HarmonyPatch(typeof(Text), "OnEnable")]
    internal static class Patch_UiText_OnEnable
    {
        private static void Postfix(Text __instance)
        {
            if (__instance == null) return;
            TwokfKoreanPatchPlugin.EnsureUiFont(__instance);
            if (TwokfKoreanPatchPlugin.InTextHook) return;
            string cur = __instance.text;
            if (!string.IsNullOrEmpty(cur) && TwokfKoreanPatchPlugin.HasCjk(cur)
                && TwokfKoreanPatchPlugin.TryTranslate(cur, out string ko))
            {
                TwokfKoreanPatchPlugin.InTextHook = true;
                try { __instance.text = ko; }
                finally { TwokfKoreanPatchPlugin.InTextHook = false; }
            }
        }
    }

    [HarmonyPatch(typeof(Text), nameof(Text.text), MethodType.Setter)]
    internal static class Patch_UiText_SetText
    {
        private static void Prefix(Text __instance, ref string value)
        {
            if (__instance == null) return;
            TwokfKoreanPatchPlugin.EnsureUiFont(__instance);
            if (TwokfKoreanPatchPlugin.InTextHook || string.IsNullOrEmpty(value)) return;
            if (TwokfKoreanPatchPlugin.HasCjk(value) && TwokfKoreanPatchPlugin.TryTranslate(value, out string ko))
            {
                value = ko;
            }
        }
    }

    [HarmonyPatch(typeof(TMP_Text), nameof(TMP_Text.text), MethodType.Setter)]
    internal static class Patch_TmpText_SetText
    {
        private static void Prefix(TMP_Text __instance, ref string value)
        {
            if (__instance == null) return;
            if (__instance.font != null)
                TwokfKoreanPatchPlugin.EnsureTmpFallback(__instance.font);
            if (TwokfKoreanPatchPlugin.InTextHook || string.IsNullOrEmpty(value)) return;
            if (TwokfKoreanPatchPlugin.HasCjk(value) && TwokfKoreanPatchPlugin.TryTranslate(value, out string ko))
            {
                value = ko;
            }
        }
    }
}
