using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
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
    [BepInPlugin("com.hyupwiki.twokf.koreanpatch", "World of Kungfu Korean Patch (대강호: 창룡과 백조 한국어 패치)", "1.0.3")]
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

            // Runs once in the background. Missing engine or a startup failure
            // is logged at most once and never reaches the translation path.
            HyupPatch.EngineLauncher.Launch(Paths.GameRootPath, Log);

            LoadTsv(Path.Combine(PluginDir, "data", "translations.tsv"));
            LoadTsv(Path.Combine(PluginDir, "data", "translations_extra.tsv"));
            TryInitFonts();

            SceneManager.sceneLoaded += OnSceneLoaded;

            _harmony = new Harmony("com.hyupwiki.twokf.koreanpatch");
            RegisterPatches(_harmony, Assembly.GetExecutingAssembly());

            StartCoroutine(DelayedInitialSweep());
            Log.LogInfo(
                $"World of Kungfu Korean Patch v1.0.3 ready | Strings={KoMap.Count}, " +
                $"SansTmp={(KoreanSansTmp != null ? "OK" : "NULL")}, LegacyFont={(KoreanLegacyFont != null ? "OK" : "NULL")}");
        }

        // Registration must never stop at the first unusable hook. The Harmony
        // attribute lookup itself touches the game's own types (each attribute
        // carries a typeof() of a target class), so it lives inside the same try
        // as Patch(): a hook whose type or method disappeared in a game update
        // costs only its own warning, and every hook after it still registers.
        internal static int RegisterPatches(Harmony harmony, Assembly assembly)
        {
            if (harmony == null) return 0;
            return PatchClasses(assembly, type =>
            {
                harmony.CreateClassProcessor(type).Patch();
                return true;
            });
        }

        // Testable core of the registration above: scan the assembly for
        // [HarmonyPatch] classes and hand each one to patch(). The attribute
        // lookup and the patch call share one try, so a hook whose game type or
        // method disappeared only costs its own warning, and every hook after it
        // still registers. A type at any position that fails cannot abort the
        // scan, which is the fault this guards against.
        internal static int PatchClasses(Assembly assembly, Func<Type, bool> patch)
        {
            if (assembly == null || patch == null) return 0;

            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types == null ? new Type[0] : ex.Types.Where(t => t != null).ToArray();
                Diagnostics.Warn($"Harmony type scan: {ex.LoaderExceptions?.Length ?? 0} type(s) failed to load in " +
                    $"{assembly.GetName().Name}, continuing with {types.Length}");
            }
            catch (Exception ex)
            {
                Diagnostics.Warn($"Harmony type scan failed for {assembly.GetName().Name} " +
                    $"({ex.GetType().Name}: {ex.Message}); no hooks registered");
                return 0;
            }

            int registered = 0;
            foreach (var type in types)
            {
                if (type == null) continue;
                try
                {
                    if (type.GetCustomAttribute<HarmonyPatch>() == null)
                        continue;
                    if (patch(type)) registered++;
                }
                catch (Exception ex)
                {
                    Diagnostics.Warn($"Harmony patch skipped for {type.Name}: {ex.GetType().Name}: {ex.Message}");
                }
            }
            return registered;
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
            HookGuard.Run("gang_tableI18n.AddLoad", __instance, tableName, Apply);
        }

        private static void Apply(gang_tableI18n instance, string tableName)
        {
            if (instance == null) return;
            HookGuard.Require(RowDictField, "gang_tableI18n", "rowDict");
            if (RowDictField.GetValue(instance) is Dictionary<string, Dictionary<string, gang_tableI18n.Row>> allDict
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
            HookGuard.Run("gang_e02Table.InitLanguage", __instance, Apply);
        }

        private static void Apply(gang_e02Table instance)
        {
            if (instance == null) return;
            foreach (var row in instance.GetRowList())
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
            HookGuard.Run("gang_e04Table.InitLanguage", __instance, Apply);
        }

        private static void Apply(gang_e04Table instance)
        {
            if (instance == null) return;
            foreach (var row in instance.GetRowList())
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
            HookGuard.Run("gang_e07Table.InitLanguage", __instance, Apply);
        }

        private static void Apply(gang_e07Table instance)
        {
            if (instance == null) return;
            foreach (var row in instance.GetRowList())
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
            HookGuard.Run("gang_f01Table.InitLanguage", __instance, Apply);
        }

        private static void Apply(gang_f01Table instance)
        {
            if (instance == null) return;
            foreach (var row in instance.GetRowList())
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
            HookGuard.Run("gang_f02Table.InitLanguage", __instance, Apply);
        }

        private static void Apply(gang_f02Table instance)
        {
            if (instance == null) return;
            foreach (var row in instance.GetRowList())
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
            HookGuard.Run("gang_t01Table.InitLanguage", __instance, Apply);
        }

        private static void Apply(gang_t01Table instance)
        {
            if (instance == null) return;
            foreach (var row in instance.GetRowList())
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
            HookGuard.Run("SelectLangObject.Start", __instance, Apply);
        }

        private static void Apply(SelectLangObject instance)
        {
            if (instance == null) return;
            HookGuard.Require(FText, "SelectLangObject", "text");
            var goMain = FText.GetValue(instance) as GameObject;
            if (goMain != null)
            {
                goMain.SetActive(true);
                if (FEn?.GetValue(instance) is GameObject goEn) goEn.SetActive(false);
                if (FCht?.GetValue(instance) is GameObject goCht) goCht.SetActive(false);
                if (FJpn?.GetValue(instance) is GameObject goJpn) goJpn.SetActive(false);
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

    // TextMeshPro scene text is deserialized straight into the object and never
    // goes through the text setter, so the setter hook alone left every prefab
    // TMP literal in Chinese. OnEnable is the equivalent moment for TMP; both
    // hooks are idempotent because the second pass sees no CJK left. This covers
    // the text half of the trait scroll's 已使用 stamp only: what the screen shows
    // is the image variant, which Patch_LangSelect_Start switches (see StampNodes).
    [HarmonyPatch(typeof(TextMeshProUGUI), "OnEnable")]
    internal static class Patch_TmpText_OnEnable
    {
        private static void Postfix(TextMeshProUGUI __instance)
        {
            HookGuard.Run("TMP text OnEnable", __instance, Apply);
        }

        private static void Apply(TextMeshProUGUI tmp)
        {
            if (tmp == null) return;
            if (tmp.font != null) TwokfKoreanPatchPlugin.EnsureTmpFallback(tmp.font);
            if (TwokfKoreanPatchPlugin.InTextHook) return;
            string cur = tmp.text;
            if (string.IsNullOrEmpty(cur) || !TwokfKoreanPatchPlugin.HasCjk(cur)) return;
            if (TwokfKoreanPatchPlugin.TryTranslate(cur, out string ko))
            {
                TwokfKoreanPatchPlugin.InTextHook = true;
                try { tmp.text = ko; }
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
            value = SingleCharCells.Localize(__instance.transform, value);
            if (TwokfKoreanPatchPlugin.InTextHook || string.IsNullOrEmpty(value)) return;
            if (TwokfKoreanPatchPlugin.HasCjk(value) && TwokfKoreanPatchPlugin.TryTranslate(value, out string ko))
            {
                value = ko;
            }
        }
    }

    // Cells that hold one character by design. The wugong hover's "범위 피해 증가"
    // value is not the raw 是/否 row on screen: CommonFunc.I18nGetLocalizedValue(
    // I18N_True/I18N_False) already returns the translated words 예/아니, which the
    // one-character box then clips ("아" only, or the single "예"). Those words are
    // swapped for 유/무 in that cell only; the table entries stay as they are
    // because the same characters are shown as full words elsewhere.
    internal static class SingleCharCells
    {
        private static readonly Dictionary<string, string> RangeFlagByWord =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "是", "유" },
                { "否", "무" },
                { "예", "유" },
                { "아니", "무" }
            };

        // Runs on every Text/TMP setter call, so the four candidate words are
        // matched first and only a candidate pays for the parent lookups.
        internal static bool IsCandidate(string value)
        {
            return !string.IsNullOrEmpty(value) && RangeFlagByWord.ContainsKey(value);
        }

        internal static string Localize(Transform cell, string value)
        {
            if (!IsCandidate(value)) return value;
            var parent = cell != null ? cell.parent : null;
            var grand = parent != null ? parent.parent : null;
            return Localize(cell != null ? cell.name : null,
                parent != null ? parent.name : null,
                grand != null ? grand.name : null, value);
        }

        // Pure form so the rule can be tested without a Unity scene. Membership in
        // RangeFlagByWord is the only length rule: 예 is one syllable and 아니 is
        // two, and both belong to this cell, so a "must be one character" gate
        // cannot decide here.
        internal static string Localize(string cellName, string parentName, string grandName, string value)
        {
            if (!RangeFlagByWord.TryGetValue(value, out string ko)) return value;
            if (!string.Equals(cellName, "Num", StringComparison.Ordinal)) return value;
            if (!string.Equals(parentName, "AddDamage", StringComparison.Ordinal)) return value;
            if (!string.Equals(grandName, "Range", StringComparison.Ordinal)) return value;
            return ko;
        }
    }

    // The trait scroll's 已使用 stamp is drawn by an Image whose LangSelect picked
    // the Chinese-only artwork (sprite ues-cn: LangSelect.InitLang has no Korean
    // branch and falls through to spriteCHN). The same prefab also carries an
    // inactive TMP child with the translated text, but the game never activates it
    // in any language: LangSelect only swaps the sprite and the text of the
    // components it sits on, it does not toggle children. The display-time hook
    // below turns the Chinese image off, turns the text child on and moves the pair
    // into the strip of the card that the prefab leaves free, so the stamp stops
    // covering the trait's large glyph.
    internal static class StampNodes
    {
        internal const string TextChildName = "Text";

        // Only the confirmed stamp is a target: the artwork LangSelect picks for
        // Korean is exactly ues-cn, and the stamp text is the Chinese literal the
        // prefab carries or the Korean row the TMP OnEnable hook writes into it.
        // The same prefab also carries 队友 twice and a person-name badge under
        // children named Text, so both the sprite and the text are part of the rule.
        internal const string UsedStampSprite = "ues-cn";
        internal const string ChineseStampText = "已使用";
        internal const string KoreanStampText = "사용됨";

        // Free strip of the trait card, as card fractions measured from the prefab
        // (data.unity3d, 5090 read-only): the Index (number) cell anchors are
        // x 0..0.3876, y 0.6066..1 and the trait glyph Text anchors are x 0.1694..1,
        // y 0..0.831, so x 0.4..1, y 0.84..1 is above the glyph and right of the
        // number cell, with a 1-2 unit gap against both. 80x80 card -> 48x12.8 strip,
        // 120x120 card -> 72x19.2. Anchors are fractions of the card, so the strip
        // follows the card at any resolution or canvas scale.
        internal const float BandLeft = 0.4f;
        internal const float BandBottom = 0.84f;
        internal const float BandRight = 1f;
        internal const float BandTop = 1f;
        internal const float BandHeightRatio = 0.16f;   // BandTop - BandBottom
        internal const float BandFontRatio = 0.8f;      // keeps ascenders inside the strip
        internal const float FallbackFontSize = 10f;    // 80x80 card value, while the card reports no size

        private static readonly HashSet<string> LoggedSprites = new HashSet<string>(StringComparer.Ordinal);
        private static readonly object Gate = new object();

        internal static bool IsUsedStampSprite(string spriteName)
        {
            return !string.IsNullOrEmpty(spriteName)
                && string.Equals(spriteName, UsedStampSprite, StringComparison.OrdinalIgnoreCase);
        }

        internal static bool IsStampText(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            return string.Equals(text, ChineseStampText, StringComparison.Ordinal)
                || string.Equals(text, KoreanStampText, StringComparison.Ordinal);
        }

        // Pure form so the target rule can be tested without a Unity scene: only the
        // ues-cn stamp image, only with a Text child that carries the stamp text, and
        // only while that child is off (the image variant is the one being shown).
        internal static bool ShouldSwitch(string spriteName, string childName, bool childHasText,
            string childText, bool childActive)
        {
            if (!IsUsedStampSprite(spriteName)) return false;
            if (!string.Equals(childName, TextChildName, StringComparison.Ordinal)) return false;
            if (!childHasText) return false;
            if (!IsStampText(childText)) return false;
            return !childActive;
        }

        // One line inside the strip: the strip is BandHeightRatio of the card height
        // and the glyph box may use BandFontRatio of that. 120x120 card -> 15.4pt,
        // 80x80 card -> 10.2pt; both keep three Korean syllables inside the width.
        internal static float StampFontSize(float cardHeight)
        {
            if (cardHeight <= 0f) return FallbackFontSize;
            float size = cardHeight * BandHeightRatio * BandFontRatio;
            return size < 6f ? 6f : size;
        }

        // Move the stamp (the object LangSelect set the sprite on) into the free
        // strip and let its text child fill the strip. Only anchors, pivot,
        // anchoredPosition and sizeDelta are written, all as fractions of the parent
        // card, plus the font size taken from the card height, so the text stays on
        // one line at any resolution.
        internal static void Place(RectTransform stamp, RectTransform text, TMP_Text tmp, float cardHeight)
        {
            if (stamp == null) return;
            stamp.anchorMin = new Vector2(BandLeft, BandBottom);
            stamp.anchorMax = new Vector2(BandRight, BandTop);
            stamp.anchoredPosition = Vector2.zero;
            stamp.sizeDelta = Vector2.zero;
            stamp.pivot = new Vector2(0.5f, 0.5f);
            if (text != null)
            {
                text.anchorMin = Vector2.zero;
                text.anchorMax = Vector2.one;
                text.anchoredPosition = Vector2.zero;
                text.sizeDelta = Vector2.zero;
                text.pivot = new Vector2(0.5f, 0.5f);
            }
            float fontSize = StampFontSize(cardHeight);
            if (tmp != null)
            {
                tmp.enableWordWrapping = false;
                tmp.enableAutoSizing = false;
                tmp.fontSize = fontSize;
                return;
            }
            var legacy = text != null ? text.GetComponent<Text>() : null;
            if (legacy != null)
            {
                legacy.resizeTextForBestFit = false;
                legacy.fontSize = (int)Math.Ceiling(fontSize);
            }
        }

        internal static void LogOnce(string spriteName)
        {
            bool first;
            lock (Gate) first = LoggedSprites.Add(spriteName ?? "(null)");
            if (first)
                TwokfKoreanPatchPlugin.Log?.LogInfo(
                    $"[display] used-stamp: image ({spriteName}) hidden, text child shown in the card's top-right strip");
        }
    }

    // Display time for the stamp: LangSelect.Start runs after InitLang assigned the
    // sprite, so this is where the Chinese-only artwork becomes visible. The image
    // renderer, the child's activation and the stamp's own rect (card-relative
    // anchors) change; nothing else in the scene is moved. HookGuard keeps a missing
    // type/field from reaching the game.
    [HarmonyPatch(typeof(LangSelect), "Start")]
    internal static class Patch_LangSelect_Start
    {
        private static void Postfix(LangSelect __instance)
        {
            HookGuard.Run("LangSelect used stamp", __instance, Apply);
        }

        private static void Apply(LangSelect langSelect)
        {
            if (langSelect == null) return;
            var gameObject = langSelect.gameObject;
            if (gameObject == null) return;
            var image = gameObject.GetComponent<Image>();
            if (image == null) return;
            var sprite = image.sprite;
            var child = gameObject.transform.Find(StampNodes.TextChildName);
            if (child == null) return;
            var tmp = child.GetComponent<TMP_Text>();
            var legacy = tmp == null ? child.GetComponent<Text>() : null;
            if (!StampNodes.ShouldSwitch(sprite != null ? sprite.name : null, child.name,
                    tmp != null || legacy != null,
                    tmp != null ? tmp.text : (legacy != null ? legacy.text : null),
                    child.gameObject.activeSelf))
                return;
            if (!image.enabled && child.gameObject.activeSelf) return;
            var stampRect = gameObject.transform as RectTransform;
            var card = stampRect != null ? stampRect.parent as RectTransform : null;
            StampNodes.Place(stampRect, child as RectTransform, tmp, card != null ? card.rect.height : 0f);
            image.enabled = false;
            if (!child.gameObject.activeSelf) child.gameObject.SetActive(true);
            StampNodes.LogOnce(sprite.name);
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
            value = SingleCharCells.Localize(__instance.transform, value);
            if (TwokfKoreanPatchPlugin.InTextHook || string.IsNullOrEmpty(value)) return;
            if (TwokfKoreanPatchPlugin.HasCjk(value) && TwokfKoreanPatchPlugin.TryTranslate(value, out string ko))
            {
                value = ko;
            }
        }
    }

    // Every plugin warning goes through this one place, so the audit harness can
    // capture the messages without a Unity/BepInEx log source behind them.
    internal static class Diagnostics
    {
        /// <summary>Extra sink for tests; ignored when null.</summary>
        internal static Action<string> Sink;

        internal static void Warn(string message)
        {
            TwokfKoreanPatchPlugin.Log?.LogWarning(message);
            var sink = Sink;
            if (sink == null) return;
            try { sink(message); } catch { }
        }
    }

    // A hook reads the game's own types and fields. If a game update renames or
    // removes one of them, the fault must stay inside that single hook: the
    // exception never reaches the game, one warning is logged, the hook turns
    // itself off, and the other hooks keep running.
    internal static class HookGuard
    {
        private static readonly HashSet<string> Disabled = new HashSet<string>(StringComparer.Ordinal);
        private static readonly object Gate = new object();

        internal static bool IsDisabled(string label)
        {
            if (label == null) return false;
            lock (Gate) return Disabled.Contains(label);
        }

        internal static void Run(string label, Action body)
        {
            if (body == null) return;
            lock (Gate)
            {
                if (Disabled.Contains(label))
                    return;
            }
            try
            {
                body();
            }
            catch (Exception ex)
            {
                bool first;
                lock (Gate) first = Disabled.Add(label);
                if (first)
                    Diagnostics.Warn($"[hook] {label}: disabled, target type or field unavailable " +
                        $"({ex.GetType().Name}: {ex.Message}); other hooks keep running");
            }
        }

        // A hook whose required field no longer exists in the game's assembly
        // must not return quietly: throwing here routes it through Run(), which
        // logs one warning and turns that single hook off.
        internal static void Require(FieldInfo field, string typeName, string fieldName)
        {
            if (field == null) throw new MissingFieldException(typeName, fieldName);
        }

        internal static void Run<T>(string label, T instance, Action<T> body)
        {
            if (body == null) return;
            Run(label, () => body(instance));
        }

        internal static void Run<T1, T2>(string label, T1 first, T2 second, Action<T1, T2> body)
        {
            if (body == null) return;
            Run(label, () => body(first, second));
        }
    }

    internal static class DisplayTextHelpers
    {
        // Exact-match lookup for values that are only translated where they are
        // shown (save fields, chat text handed over from CSV columns).
        internal static string TranslateExactOrKeep(string src)
        {
            if (!string.IsNullOrEmpty(src) && TwokfKoreanPatchPlugin.KoMap.TryGetValue(src, out string ko))
                return ko;
            return src;
        }
    }

    // 5. Fragments that game code concatenates into a sentence
    //
    // The Text/TMP hooks only translate whole strings, so a composed sentence
    // never hits the TSV. Each target method therefore has its Chinese ldstr
    // constants replaced by Korean fragments. Checked call paths: these literals
    // only flow into Text.text / ChatLog / ChatInfo, never into comparisons,
    // dictionary keys or save values.
    internal static class DisplayHooks
    {
        private static readonly FieldInfo B12NoteField = FindB12Field("Note");
        private static readonly FieldInfo B12NoteTransField = FindB12Field("Note_Trans");
        internal static readonly MethodInfo B12NoteDisplayMethod =
            AccessTools.Method(typeof(DisplayHooks), nameof(B12NoteDisplay));
        internal static readonly MethodInfo TranslateNicknameMethod =
            AccessTools.Method(typeof(DisplayTextHelpers), nameof(DisplayTextHelpers.TranslateExactOrKeep));

        private static FieldInfo FindB12Field(string name)
        {
            try
            {
                var tableType = AccessTools.TypeByName("gang_b12Table");
                var rowType = tableType?.GetNestedType("Row", BindingFlags.Public | BindingFlags.NonPublic);
                return rowType?.GetField(name, BindingFlags.Public | BindingFlags.Instance);
            }
            catch
            {
                return null;
            }
        }

        internal static MethodBase Resolve(string label)
        {
            int dot = label.LastIndexOf('.');
            if (dot <= 0 || dot == label.Length - 1)
            {
                LogWarning($"[display] {label}: malformed target, skipped");
                return null;
            }
            string typeName = label.Substring(0, dot);
            string methodName = label.Substring(dot + 1);
            try
            {
                var type = AccessTools.TypeByName(typeName);
                if (type == null)
                {
                    LogWarning($"[display] {label}: type {typeName} not found, skipped");
                    return null;
                }
                var method = AccessTools.Method(type, methodName);
                if (method == null)
                    LogWarning($"[display] {label}: method {methodName} not found, skipped");
                return method;
            }
            catch (Exception ex)
            {
                LogWarning($"[display] {label}: resolve failed ({ex.GetType().Name}), skipped");
                return null;
            }
        }

        internal static void LogWarning(string message)
        {
            Diagnostics.Warn(message);
        }

        internal static void LogInfo(string message)
        {
            TwokfKoreanPatchPlugin.Log?.LogInfo(message);
        }

        internal static Display.LiteralTarget FindTarget(string label)
        {
            foreach (var target in Display.DisplayFragmentMap.Targets)
            {
                if (string.Equals(target.TypeName + "." + target.MethodName, label, StringComparison.Ordinal))
                    return target;
            }
            return null;
        }

        internal static IEnumerable<CodeInstruction> ReplaceFragments(IEnumerable<CodeInstruction> instructions, string label)
        {
            var list = new List<CodeInstruction>(instructions);
            var target = FindTarget(label);
            if (target == null)
            {
                LogWarning($"[display] {label}: no fragment table, skipped");
                return list;
            }

            var replaced = new HashSet<string>(StringComparer.Ordinal);
            foreach (var ins in list)
            {
                if (ins.opcode != OpCodes.Ldstr || !(ins.operand is string original))
                    continue;
                if (!target.Literals.TryGetValue(original, out string korean))
                    continue;
                ins.operand = korean;
                replaced.Add(original);
            }

            foreach (var pair in target.Literals)
            {
                if (!replaced.Contains(pair.Key))
                    LogWarning($"[display] {label}: literal not found in method body, skipped: {Truncate(pair.Key)}");
            }
            LogInfo($"[display] {label}: {replaced.Count}/{target.Literals.Count} fragments replaced");
            return list;
        }

        private static string Truncate(string s)
        {
            if (string.IsNullOrEmpty(s)) return "(empty)";
            return s.Length <= 24 ? s : s.Substring(0, 24) + "…";
        }

        // Called from the FormatDynamicText transpiler: the nickname list is a
        // MessagePack save field, so the stored value stays the original Chinese
        // and the translation happens here, where the name is put on screen.
        internal static string TranslateNickname(string nickname)
        {
            return DisplayTextHelpers.TranslateExactOrKeep(nickname);
        }

        // Called from the TraitPackageController transpiler: display row.Note_Trans
        // (already Korean through the gang_tableI18n hook) instead of row.Note.
        internal static string B12NoteDisplay(object row)
        {
            if (row == null) return string.Empty;
            string translated = B12NoteTransField?.GetValue(row) as string;
            if (!string.IsNullOrEmpty(translated)) return translated;
            return B12NoteField?.GetValue(row) as string ?? string.Empty;
        }
    }

    [HarmonyPatch]
    internal static class Patch_MapController_Explore
    {
        private static MethodBase TargetMethod() => DisplayHooks.Resolve(Display.DisplayFragmentMap.MapExplore);

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            return DisplayHooks.ReplaceFragments(instructions, Display.DisplayFragmentMap.MapExplore);
        }
    }

    [HarmonyPatch]
    internal static class Patch_Menu2Controller_Open
    {
        private static MethodBase TargetMethod() => DisplayHooks.Resolve(Display.DisplayFragmentMap.Menu2Open);

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            return DisplayHooks.ReplaceFragments(instructions, Display.DisplayFragmentMap.Menu2Open);
        }
    }

    [HarmonyPatch]
    internal static class Patch_SkillHoverShowInfo_SkillUI
    {
        private static MethodBase TargetMethod() => DisplayHooks.Resolve(Display.DisplayFragmentMap.SkillHoverSkillUI);

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            return DisplayHooks.ReplaceFragments(instructions, Display.DisplayFragmentMap.SkillHoverSkillUI);
        }
    }

    [HarmonyPatch]
    internal static class Patch_SharedData_FormatDynamicText
    {
        private const string NicknameListField = "m_NicknameList";

        private static MethodBase TargetMethod() => DisplayHooks.Resolve(Display.DisplayFragmentMap.FormatDynamicText);

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            string label = Display.DisplayFragmentMap.FormatDynamicText;
            var list = DisplayHooks.ReplaceFragments(instructions, label).ToList();

            var nicknameInserted = 0;
            for (int i = 0; i < list.Count; i++)
            {
                var ins = list[i];
                if (ins.opcode != OpCodes.Callvirt && ins.opcode != OpCodes.Call)
                    continue;
                if (!(ins.operand is MethodInfo called) || called.Name != "get_Item" || called.DeclaringType != typeof(List<string>))
                    continue;
                // FormatDynamicText reads several lists and dictionaries; only the
                // nickname slot is player-named text, so only the item load whose
                // list came from m_NicknameList is wrapped. Any other get_Item keeps
                // its original code.
                if (!ReadsNicknameList(list, i))
                    continue;
                list.Insert(i + 1, new CodeInstruction(OpCodes.Call, DisplayHooks.TranslateNicknameMethod));
                i++;
                nicknameInserted++;
            }
            if (nicknameInserted == 0)
                DisplayHooks.LogWarning($"[display] {label}: no m_NicknameList get_Item, original IL kept (nickname not translated)");
            else
                DisplayHooks.LogInfo($"[display] {label}: nickname translated at insertion ({nicknameInserted})");
            return list;
        }

        // Walks back over the value pushes that feed a get_Item and reports
        // whether the list they read is the nickname list.
        private static bool ReadsNicknameList(List<CodeInstruction> list, int getItemIndex)
        {
            const int lookback = 6;
            for (int j = getItemIndex - 1, steps = 0; j >= 0 && steps < lookback; j--, steps++)
            {
                var prev = list[j];
                if (prev.opcode == OpCodes.Ldfld)
                    return prev.operand is FieldInfo field && field.Name == NicknameListField;
                if (prev.opcode == OpCodes.Ldflda || prev.opcode == OpCodes.Call || prev.opcode == OpCodes.Callvirt)
                    return false;
                if (prev.opcode.FlowControl == FlowControl.Branch || prev.opcode.FlowControl == FlowControl.Cond_Branch
                    || prev.opcode.FlowControl == FlowControl.Return || prev.opcode.FlowControl == FlowControl.Throw)
                    return false;
                if (prev.opcode.StackBehaviourPop != StackBehaviour.Pop0)
                    return false;
            }
            return false;
        }
    }

    [HarmonyPatch]
    internal static class Patch_TraitPackageController_RefreshTraitInfo
    {
        private static MethodBase TargetMethod()
        {
            return DisplayHooks.Resolve("TraitPackageController.RefreshTraitInfo");
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var list = new List<CodeInstruction>(instructions);
            int replaced = 0;
            foreach (var ins in list)
            {
                if (ins.opcode != OpCodes.Ldfld || !(ins.operand is FieldInfo field))
                    continue;
                if (field.Name != "Note" || field.DeclaringType == null || field.DeclaringType.Name != "Row")
                    continue;
                if (field.DeclaringType.DeclaringType != null && field.DeclaringType.DeclaringType.Name != "gang_b12Table")
                    continue;
                ins.opcode = OpCodes.Call;
                ins.operand = DisplayHooks.B12NoteDisplayMethod;
                replaced++;
            }
            if (replaced == 0)
                DisplayHooks.LogWarning("[display] TraitPackageController.RefreshTraitInfo: row.Note load not found, skipped");
            else
                DisplayHooks.LogInfo($"[display] TraitPackageController.RefreshTraitInfo: Note_Trans display ({replaced})");
            return list;
        }
    }

    // The trait scroll prints one Han character in a one-character box: the game
    // takes b06Row.name[0] (TraitIconController.InitTraitIcon) and the generic table
    // turns a few of those characters into words (无 -> 없음, 一 -> 일, 好 -> 좋아)
    // while the rest stay Han, so the nine-grid mixes scripts. The whole grid uses
    // the dedicated reading table instead.
    [HarmonyPatch]
    internal static class Patch_TraitIcon_InitTraitIcon
    {
        private static MethodBase TargetMethod()
        {
            return typeof(TraitIconController).GetMethods(
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .FirstOrDefault(m => m.Name == "InitTraitIcon" && m.GetParameters().Length == 4);
        }

        private static void Postfix(TraitIconController __instance)
        {
            HookGuard.Run("trait icon glyph", __instance, Apply);
        }

        private static void Apply(TraitIconController icon)
        {
            var data = icon.traitItemData;
            var row = data != null ? data.b06Row : null;
            string reading = TraitGlyphMap.ReadingOf(row != null ? row.name : null);
            if (reading == null) return;
            var cell = icon.transform.Find("Text");
            var ui = cell != null ? cell.GetComponent<Text>() : null;
            if (ui == null) return;
            if (ui.text == reading) return;
            ui.text = reading;
        }
    }

    // 6. Chinese numerals: every caller only shows the result (TraitIconController
    // Index/Text, SectCanvasController TraitIcon/Text, DataRecordManager
    // HaveData/Name, ManualController Panel/Info, MapController round chat), so
    // the methods return Arabic digits instead of 零/一/二/三...
    [HarmonyPatch]
    internal static class Patch_CommonFunc_ConvertToChineseNumber
    {
        private static MethodBase TargetMethod()
        {
            return DisplayHooks.Resolve("CommonFunc.ConvertToChineseNumber");
        }

        private static bool Prefix(int number, ref string __result)
        {
            __result = number.ToString(CultureInfo.InvariantCulture);
            return false;
        }
    }

    [HarmonyPatch]
    internal static class Patch_SharedData_Translate2Hanzi
    {
        private static MethodBase TargetMethod()
        {
            return DisplayHooks.Resolve("SharedData.Translate2Hanzi");
        }

        private static bool Prefix(int value, ref string __result)
        {
            __result = value.ToString(CultureInfo.InvariantCulture);
            return false;
        }
    }

    // 7. Chat text that reaches the dialog box and the chat log straight from a
    // CSV column (gang_e03 TOMB horimono, MapController tomb fallback).
    // m_ChatList / m_ChatLog are in-memory only (never serialized), so the
    // original string does not have to be preserved for the save file.
    [HarmonyPatch]
    internal static class Patch_MapController_Chat
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(MapController), "Chat", new[]
            {
                typeof(MapController.Event), typeof(string), typeof(string), typeof(string), typeof(string), typeof(int)
            });
        }

        private static void Prefix(ref string _chat)
        {
            if (string.IsNullOrEmpty(_chat)) return;
            _chat = DisplayTextHelpers.TranslateExactOrKeep(_chat);
        }
    }

    [HarmonyPatch]
    internal static class Patch_MapController_AddChatList
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(MapController), "AddChatList", new[] { typeof(string), typeof(string) });
        }

        private static void Prefix(ref string _chat)
        {
            if (string.IsNullOrEmpty(_chat)) return;
            _chat = DisplayTextHelpers.TranslateExactOrKeep(_chat);
        }
    }
}
