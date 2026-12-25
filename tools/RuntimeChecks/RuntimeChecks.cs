// RuntimeChecks: runs the built plugin's own code paths against the real
// Assembly-CSharp.dll inside a plain .NET process. No game window, no GPU.
//
//   RuntimeChecks --refs <dir with game/Unity/BepInEx dlls> \
//                 --game <Assembly-CSharp.dll> --plugin <WorldOfKungfuKoreanPatch.dll> \
//                 --fixture <WorldOfKungfuKoreanPatch.HookFixtures.dll>
//   (all four arguments are required)
//
// Two groups of checks:
//   1. always: hook registration resilience and hook fault isolation. These
//      drive the plugin's PatchClasses/HookGuard/Diagnostics code directly, so
//      they run even where Harmony itself cannot initialise.
//   2. only when Harmony can initialise in this process: apply the plugin's
//      patches to the game assembly and check numeral conversion and the
//      display-time lookups. Where that is impossible the group is reported as
//      NOT_RUN, never as a pass.
//
// This runs as its own tool on purpose: HarmonyX builds its fast invokers
// through MonoMod, which binds to the Mono.Cecil the game ships. The IL audit
// tool carries Mono.Cecil 0.11.5 for its own work, and once that assembly is
// loaded in the same process Harmony's invoker initialisation fails.

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;

internal static class RuntimeChecks
{
    private sealed class PatchSite
    {
        internal string Name;
        internal Type Type;
        internal MethodBase Target;
        internal MethodInfo PatchMethod;
        internal string Kind;
    }

    private static readonly string[] PatchClassNames =
    {
        "Patch_MapController_Explore",
        "Patch_Menu2Controller_Open",
        "Patch_SkillHoverShowInfo_SkillUI",
        "Patch_SharedData_FormatDynamicText",
        "Patch_TraitPackageController_RefreshTraitInfo",
        "Patch_CommonFunc_ConvertToChineseNumber",
        "Patch_SharedData_Translate2Hanzi",
        "Patch_MapController_Chat",
        "Patch_MapController_AddChatList",
        "Patch_TraitIcon_InitTraitIcon"
    };

    internal static int Run(string refsDir, string gameDll, string pluginDll, string fixtureDll, string glyphTsv = null)
    {
        var report = new Report();
        if (!File.Exists(gameDll) || !File.Exists(pluginDll) || !Directory.Exists(refsDir)
            || string.IsNullOrEmpty(fixtureDll) || !File.Exists(fixtureDll))
        {
            Console.Error.WriteLine("runtime: --refs <dir>, --game <dll>, --plugin <dll> and --fixture <dll> are all required");
            return 2;
        }

        AssemblyLoadContext.Default.Resolving += (context, name) =>
        {
            string candidate = Path.Combine(refsDir, name.Name + ".dll");
            return File.Exists(candidate) ? context.LoadFromAssemblyPath(candidate) : null;
        };

        Assembly game, plugin;
        try
        {
            game = Assembly.LoadFrom(gameDll);
            plugin = Assembly.LoadFrom(pluginDll);
        }
        catch (Exception ex)
        {
            report.Fail($"load failed: {ex.GetType().Name}: {ex.Message}");
            return report.Finish("runtime (plugin behaviour)");
        }
        report.Pass($"loaded {game.GetName().Name} and {plugin.GetName().Name}");

        if (TryInitHarmony(refsDir, report, out Type harmonyType, out object harmony))
        {
            ApplyPatchSites(harmonyType, harmony, plugin, report);
            CheckNumerals(game, report);
            CheckDisplayHelpers(plugin, game, report);
        }

        CheckHookRobustness(plugin, fixtureDll, report);
        CheckNicknameGate(plugin, game, refsDir, report);
        CheckSingleCharCell(plugin, report);
        CheckUsedStamp(plugin, report);
        CheckTraitGlyphMap(plugin, glyphTsv, report);
        CheckEngineLauncher(plugin, report);
        return report.Finish("runtime (plugin behaviour)");
    }

    // Harmony can only be exercised where the HarmonyX/MonoMod pair shipped with
    // the game agrees with itself. Probe the invoker path the plugin's own patch
    // classes use (AccessTools.Method), and report the whole group as NOT_RUN
    // when it cannot initialise -- a skipped check must not look like a pass.
    private static bool TryInitHarmony(string refsDir, Report report, out Type harmonyType, out object harmony)
    {
        harmonyType = null;
        harmony = null;
        Type loaded;
        try
        {
            loaded = Assembly.LoadFrom(Path.Combine(refsDir, "0Harmony.dll")).GetType("HarmonyLib.Harmony", throwOnError: true);
        }
        catch (Exception ex)
        {
            report.Note($"NOT_RUN live Harmony checks: 0Harmony not loadable ({ex.GetType().Name})");
            return false;
        }
        try
        {
            harmony = Activator.CreateInstance(loaded, new object[] { "twokf-display-tests" });
        }
        catch (Exception ex)
        {
            report.Note($"NOT_RUN live Harmony checks: Harmony instance failed ({Inner(ex)})");
            return false;
        }
        try
        {
            var accessTools = loaded.Assembly.GetType("HarmonyLib.AccessTools", true);
            var method = accessTools.GetMethod("Method", new[] { typeof(Type), typeof(string), typeof(Type[]), typeof(Type[]) });
            method.Invoke(null, new object[] { typeof(List<string>), "Add", new[] { typeof(string) }, null });
        }
        catch (Exception ex)
        {
            report.Note($"NOT_RUN live Harmony checks: Harmony AccessTools cannot initialise in this process ({Inner(ex)})");
            return false;
        }
        harmonyType = loaded;
        return true;
    }

    private static string Inner(Exception ex)
    {
        Exception current = ex;
        while (current.InnerException != null) current = current.InnerException;
        return current.GetType().Name + ": " + current.Message;
    }

    // FormatDynamicText reads several lists and dictionaries. The patch may only
    // wrap the item load whose list came from m_NicknameList: any other get_Item
    // keeps its original code, and when the shape is not there at all the
    // original IL stays. This drives the plugin's own predicate with synthetic
    // instruction sequences, so the rule is checked without Harmony.
    private static void CheckNicknameGate(Assembly plugin, Assembly game, string refsDir, Report report)
    {
        var gateType = plugin.GetType("WorldOfKungfuKoreanPatch.Patch_SharedData_FormatDynamicText");
        var predicate = gateType?.GetMethod("ReadsNicknameList",
            BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        if (predicate == null)
        {
            report.Fail("nickname gate: ReadsNicknameList missing");
            return;
        }

        Type codeInstruction;
        try
        {
            codeInstruction = Assembly.LoadFrom(Path.Combine(refsDir, "0Harmony.dll")).GetType("HarmonyLib.CodeInstruction", true);
        }
        catch (Exception ex)
        {
            report.Fail($"nickname gate: HarmonyLib.CodeInstruction unavailable ({Inner(ex)})");
            return;
        }
        var opCodeType = typeof(System.Reflection.Emit.OpCode);
        var makeCtor = codeInstruction.GetConstructor(new[] { opCodeType, typeof(object) });
        if (makeCtor == null)
        {
            report.Fail("nickname gate: CodeInstruction(OpCode, object) constructor missing");
            return;
        }

        object Op(string name) => typeof(System.Reflection.Emit.OpCodes)
            .GetField(name, BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
        object Instruction(string name, object operand = null) => makeCtor.Invoke(new[] { Op(name), operand });

        var listType = typeof(List<>).MakeGenericType(codeInstruction);
        FieldInfo nickname = game.GetType("CharaData")?.GetField("m_NicknameList", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        var otherField = game.GetType("CharaData")?.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .FirstOrDefault(f => f.Name != "m_NicknameList" && f.FieldType.Name == "List`1");
        var dictionaryField = game.GetType("SharedData")?.GetField("m_TempParas", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        var listItem = typeof(List<string>).GetMethod("get_Item");
        if (nickname == null || listItem == null)
        {
            report.Fail($"nickname gate: m_NicknameList or List<string>.get_Item missing in the game assembly");
            return;
        }

        bool Gate(params object[] instructions)
        {
            var list = (IList)Activator.CreateInstance(listType);
            foreach (var ins in instructions) list.Add(ins);
            return (bool)predicate.Invoke(null, new object[] { list, instructions.Length - 1 });
        }

        // The real shape: ldarg.0; ldfld CharaData::m_NicknameList; ldc.i4.0; callvirt get_Item
        if (Gate(Instruction("Ldarg_0"), Instruction("Ldfld", nickname), Instruction("Ldc_I4_0"), Instruction("Callvirt", listItem)))
            report.Pass("nickname gate: a list item read from m_NicknameList is translated");
        else
            report.Fail("nickname gate: the m_NicknameList item load was NOT recognised");

        // A different List<string> on the same object: must be left alone (regression guard).
        if (otherField != null)
        {
            if (!Gate(Instruction("Ldarg_0"), Instruction("Ldfld", otherField), Instruction("Ldc_I4_0"), Instruction("Callvirt", listItem)))
                report.Pass($"nickname gate: {otherField.Name} item load is left untranslated");
            else
                report.Fail($"nickname gate: {otherField.Name} item load would be translated");
        }
        else
        {
            report.Note("nickname gate: no second List<string> field on CharaData to test with");
        }

        // A dictionary lookup in the same method: never a nickname.
        if (dictionaryField != null)
        {
            if (!Gate(Instruction("Ldarg_0"), Instruction("Ldfld", dictionaryField), Instruction("Ldloc_0"), Instruction("Callvirt", dictionaryField.FieldType.GetMethod("get_Item"))))
                report.Pass("nickname gate: m_TempParas dictionary item load is left untranslated");
            else
                report.Fail("nickname gate: the m_TempParas dictionary lookup would be translated");
        }

        // A method call between the field read and the item load means a different expression.
        if (!Gate(Instruction("Ldarg_0"), Instruction("Ldfld", nickname), Instruction("Call", listItem), Instruction("Ldc_I4_0"), Instruction("Callvirt", listItem)))
            report.Pass("nickname gate: an intervening call stops the match");
        else
            report.Fail("nickname gate: the gate matched across an intervening call");

        // A list read further back than the lookback window is left alone.
        var pushes = new object[9];
        pushes[0] = Instruction("Ldarg_0");
        pushes[1] = Instruction("Ldfld", nickname);
        for (int i = 2; i < pushes.Length; i++) pushes[i] = Instruction("Ldc_I4_0");
        if (!Gate(pushes))
            report.Pass("nickname gate: a list read beyond the lookback window is left alone");
        else
            report.Fail("nickname gate: the lookback window is longer than documented");
    }

    private static Type FindType(Assembly fixture, string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        try
        {
            var direct = fixture.GetType(name, false);
            if (direct != null) return direct;
        }
        catch { }
        foreach (var loaded in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (loaded.IsDynamic) continue;
            try
            {
                var t = loaded.GetType(name, false);
                if (t != null) return t;
            }
            catch { }
        }
        return null;
    }

    private static MethodBase FindMethod(Assembly fixture, string typeName, string methodName)
    {
        var type = FindType(fixture, typeName);
        if (type == null || string.IsNullOrEmpty(methodName)) return null;
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        return (MethodBase)type.GetMethod(methodName, all) ?? type.GetConstructor(all, null, new[] { typeof(object) }, null);
    }

    private static string Describe(Exception ex)
    {
        var sb = new System.Text.StringBuilder();
        Exception current = ex;
        int depth = 0;
        while (current != null && depth++ < 4)
        {
            if (sb.Length > 0) sb.Append(" <- ");
            sb.Append(current.GetType().Name).Append(": ").Append(current.Message);
            current = current.InnerException;
        }
        return sb.ToString();
    }

    private static void ApplyPatchSites(Type harmonyType, object harmony, Assembly plugin, Report report)
    {
        var sites = new List<PatchSite>();
        foreach (string className in PatchClassNames)
        {
            var type = plugin.GetType(className, throwOnError: false)
                ?? plugin.GetType("WorldOfKungfuKoreanPatch." + className, throwOnError: false);
            if (type == null)
            {
                report.Fail($"{className}: patch class missing from plugin assembly");
                continue;
            }
            var targetMethod = type.GetMethod("TargetMethod", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (targetMethod == null)
            {
                report.Fail($"{className}: TargetMethod missing");
                continue;
            }
            MethodBase target = null;
            try { target = targetMethod.Invoke(null, null) as MethodBase; }
            catch (Exception ex) { report.Fail($"{className}: TargetMethod threw {Inner(ex)}"); continue; }
            if (target == null)
            {
                report.Fail($"{className}: target not found in game assembly (plugin would log a warning and skip)");
                continue;
            }
            string kind = "Transpiler";
            var patchMethod = type.GetMethod("Transpiler", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (patchMethod == null)
            {
                kind = "Prefix";
                patchMethod = type.GetMethod("Prefix", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            }
            if (patchMethod == null)
            {
                kind = "Postfix";
                patchMethod = type.GetMethod("Postfix", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            }
            if (patchMethod == null)
            {
                report.Fail($"{className}: no Transpiler/Prefix/Postfix");
                continue;
            }
            sites.Add(new PatchSite { Name = className, Type = type, Target = target, PatchMethod = patchMethod, Kind = kind });
        }

        var harmonyMethodType = harmonyType.Assembly.GetType("HarmonyLib.HarmonyMethod");
        var patchOverload = harmonyType.GetMethods(BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public)
            .Where(m => m.Name == "Patch" && m.GetParameters().Length >= 2
                        && m.GetParameters()[0].ParameterType == typeof(MethodBase)
                        && m.GetParameters().Any(p => p.Name == "transpiler" || p.Name == "prefix" || p.Name == "postfix"))
            .OrderBy(m => m.GetParameters().Length)
            .FirstOrDefault();
        if (patchOverload == null)
        {
            report.Fail("Harmony.Patch overload with transpiler/prefix/postfix not found");
            return;
        }

        foreach (var site in sites)
        {
            try
            {
                var parameters = patchOverload.GetParameters();
                var args = new object[parameters.Length];
                for (int i = 0; i < parameters.Length; i++)
                {
                    if (parameters[i].ParameterType == typeof(MethodBase))
                    {
                        args[i] = site.Target;
                        continue;
                    }
                    if (parameters[i].Name == site.Kind.ToLowerInvariant())
                    {
                        args[i] = Activator.CreateInstance(harmonyMethodType, new object[] { site.PatchMethod });
                        continue;
                    }
                    args[i] = parameters[i].HasDefaultValue ? parameters[i].DefaultValue : null;
                }
                patchOverload.Invoke(harmony, args);

                string plural = site.Kind == "Prefix" ? "Prefixes" : (site.Kind == "Postfix" ? "Postfixes" : "Transpilers");
                int count = PatchCount(harmonyType, harmony, site.Target, plural);
                if (count > 0)
                    report.Pass($"{site.Name}: Harmony applied {site.Kind} to {site.Target.DeclaringType?.Name}.{site.Target.Name} ({count})");
                else
                    report.Fail($"{site.Name}: patch registered {count} {site.Kind} on {site.Target.Name}");
            }
            catch (Exception ex)
            {
                report.Fail($"{site.Name}: Harmony patch failed {Describe(ex)}");
            }
        }
    }

    private static int PatchCount(Type harmonyType, object harmony, MethodBase target, string plural)
    {
        var getPatchInfo = harmonyType.GetMethod("GetPatchInfo", BindingFlags.Static | BindingFlags.Public);
        object info = getPatchInfo?.Invoke(null, new object[] { target });
        if (info == null) return 0;
        string singular = plural == "Prefixes" ? "prefixes" : (plural == "Postfixes" ? "postfixes" : "transpilers");
        object collection = info.GetType().GetProperty(plural)?.GetValue(info)
            ?? info.GetType().GetField(singular)?.GetValue(info);
        return collection is ICollection c ? c.Count : -1;
    }

    // The wugong hover prints one value into a one-character cell. What reaches the
    // cell is not the raw 是/否 row: CommonFunc.I18nGetLocalizedValue already returns
    // the translated words 예/아니 (measured on the 5090), and those are still words
    // the box cannot hold. The plugin maps all four to 유/무 there and nowhere else.
    // It also matches the four candidate words before it looks at any parent object,
    // because this rule runs on every Text/TMP setter call.
    private static void CheckSingleCharCell(Assembly plugin, Report report)
    {
        var type = plugin.GetType("WorldOfKungfuKoreanPatch.SingleCharCells");
        var localize = type?.GetMethod("Localize", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
            null, new[] { typeof(string), typeof(string), typeof(string), typeof(string) }, null);
        var isCandidate = type?.GetMethod("IsCandidate", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
            null, new[] { typeof(string) }, null);
        if (localize == null)
        {
            report.Fail("single-character cell rule (SingleCharCells.Localize) missing");
            return;
        }
        var cases = new (string Cell, string Parent, string Grand, string Value, string Expected)[]
        {
            ("Num", "AddDamage", "Range", "是", "유"),
            ("Num", "AddDamage", "Range", "否", "무"),
            ("Num", "AddDamage", "Range", "예", "유"),
            ("Num", "AddDamage", "Range", "아니", "무"),
            ("Num", "AddDamage", "Title", "아니", "아니"),
            ("Text", "AddDamage", "Range", "예", "예"),
            ("Num", "SpaceDis", "Range", "아니", "아니"),
            ("Num", "AtkDis", "Range", "1", "1"),
            ("Num", "AddDamage", "Range", "<color=#FBF2D9>2</color>", "<color=#FBF2D9>2</color>"),
            (null, null, null, "아니", "아니"),
        };
        foreach (var c in cases)
        {
            string actual = (string)localize.Invoke(null, new object[] { c.Cell, c.Parent, c.Grand, c.Value });
            if (actual != c.Expected)
                report.Fail($"single-character cell {c.Parent}/{c.Cell}: \"{c.Value}\" -> \"{actual}\", expected \"{c.Expected}\"");
            else
                report.Pass($"single-character cell {c.Parent}/{c.Cell}: \"{c.Value}\" -> \"{actual}\"");
        }

        // The parent lookup gate: only the four words that belong to this cell may
        // pay for walking up the transform chain.
        if (isCandidate == null)
        {
            report.Fail("single-character gate: SingleCharCells.IsCandidate missing, so every text set walks the parents");
            return;
        }
        var candidates = new (string Value, bool Expected)[]
        {
            ("是", true), ("否", true), ("예", true), ("아니", true),
            ("아", false), ("2", false), ("범위 피해 증가", false), ("", false), (null, false),
        };
        foreach (var c in candidates)
        {
            bool actual = (bool)isCandidate.Invoke(null, new object[] { c.Value });
            if (actual != c.Expected)
                report.Fail($"single-character gate: IsCandidate(\"{c.Value}\") = {actual}, expected {c.Expected}");
            else
                report.Pass($"single-character gate: IsCandidate(\"{c.Value}\") = {actual}");
        }
    }

    private static string Describe(string value)
    {
        return value == null ? "(null)" : "\"" + value + "\"";
    }

    // The trait scroll's 已使用 stamp is an Image whose LangSelect selected the
    // Chinese-only sprite; the translated TMP child next to it stays inactive. The
    // plugin's display-time hook switches those two and moves the pair into the
    // card's free strip, so two rules matter here:
    //   * the target rule -- only the ues-cn sprite with a Text child carrying the
    //     stamp text may be switched (the same prefab also carries 队友 and a
    //     person-name badge), and the hook must hang off LangSelect.Start;
    //   * the placement rule -- the strip the hook writes must stay right of the
    //     prefab's number cell and above the trait glyph on both card sizes, and
    //     the font size it computes must keep three Korean syllables on one line.
    private static void CheckUsedStamp(Assembly plugin, Report report)
    {
        var type = plugin.GetType("WorldOfKungfuKoreanPatch.StampNodes");
        var shouldSwitch = type?.GetMethod("ShouldSwitch", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
            null, new[] { typeof(string), typeof(string), typeof(bool), typeof(string), typeof(bool) }, null);
        var stampSprite = type?.GetMethod("IsUsedStampSprite", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
            null, new[] { typeof(string) }, null);
        var stampText = type?.GetMethod("IsStampText", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
            null, new[] { typeof(string) }, null);
        var stampFont = type?.GetMethod("StampFontSize", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
            null, new[] { typeof(float) }, null);
        if (shouldSwitch == null || stampSprite == null || stampText == null || stampFont == null)
        {
            report.Fail("used stamp: StampNodes.ShouldSwitch/IsUsedStampSprite/IsStampText/StampFontSize missing");
            return;
        }
        var cases = new (string Sprite, string Child, bool HasText, string Text, bool ChildActive, bool Expected)[]
        {
            ("ues-cn", "Text", true, "已使用", false, true),
            ("ues-cn", "Text", true, "사용됨", false, true),
            ("UES-CN", "Text", true, "사용됨", false, true),
            ("ues-cn", "Text", true, "사용됨", true, false),
            ("ues", "Text", true, "사용됨", false, false),
            ("ues-cht", "Text", true, "사용됨", false, false),
            (null, "Text", true, "사용됨", false, false),
            ("ues-cn", "Value", true, "사용됨", false, false),
            ("ues-cn", null, true, "사용됨", false, false),
            ("ues-cn", "Text", false, "사용됨", false, false),
            // The same prefab's other Text children must stay untouched.
            ("ues-cn", "Text", true, "队友", false, false),
            ("ues-cn", "Text", true, "上官楠", false, false),
            ("ues-cn", "Text", true, "", false, false),
            ("ues-cn", "Text", true, null, false, false),
        };
        foreach (var c in cases)
        {
            bool actual = (bool)shouldSwitch.Invoke(null, new object[] { c.Sprite, c.Child, c.HasText, c.Text, c.ChildActive });
            if (actual != c.Expected)
                report.Fail($"used stamp {Describe(c.Sprite)}/{Describe(c.Child)} text={Describe(c.Text)} hasText={c.HasText} childActive={c.ChildActive}: {actual}, expected {c.Expected}");
            else
                report.Pass($"used stamp {Describe(c.Sprite)}/{Describe(c.Child)} text={Describe(c.Text)} hasText={c.HasText} childActive={c.ChildActive}: {actual}");
        }
        foreach (string sprite in new[] { "ues", "ues-cht", null, "UES-CN" })
        {
            bool actual = (bool)stampSprite.Invoke(null, new object[] { sprite });
            bool expected = sprite == "UES-CN";
            if (actual != expected)
                report.Fail($"used stamp: IsUsedStampSprite({Describe(sprite)}) = {actual}, expected {expected}");
            else
                report.Pass($"used stamp: IsUsedStampSprite({Describe(sprite)}) = {actual}");
        }

        CheckStampPlacement(type, stampFont, report);

        // The switch only happens at display time, on the object LangSelect fills.
        var hook = plugin.GetType("WorldOfKungfuKoreanPatch.Patch_LangSelect_Start");
        var postfix = hook?.GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        if (postfix == null)
        {
            report.Fail("used stamp: Patch_LangSelect_Start.Postfix missing (no display-time switch hook)");
            return;
        }
        var parameters = postfix.GetParameters();
        if (parameters.Length != 1 || parameters[0].ParameterType.Name != "LangSelect")
        {
            report.Fail("used stamp: Postfix parameters are " + string.Join(",", parameters.Select(p => p.ParameterType.Name)));
            return;
        }
        var owner = postfix.DeclaringType;
        var patchAttribute = owner.GetCustomAttributes(false)
            .FirstOrDefault(a => a.GetType().Name == "HarmonyPatch");
        if (patchAttribute == null)
        {
            report.Fail("used stamp: Patch_LangSelect_Start carries no HarmonyPatch attribute");
            return;
        }
        report.Pass("used stamp: display-time hook is a Harmony patch on LangSelect.Start and switches only the ues-cn stamp with its 已使用/사용됨 text child");
    }

    // The strip the hook writes into, checked against the prefab anchors it was
    // measured from: Index (number cell) x 0..0.3876, trait glyph Text y 0..0.831.
    // Written as plain arithmetic so the check needs no Unity assembly: the plugin
    // only exposes constants and one float helper for exactly this reason.
    private static void CheckStampPlacement(Type stampType, MethodInfo stampFont, Report report)
    {
        const float indexCellRight = 0.3876f;
        const float glyphTop = 0.831f;
        float bandLeft = ReadConst(stampType, "BandLeft", report);
        float bandBottom = ReadConst(stampType, "BandBottom", report);
        float bandRight = ReadConst(stampType, "BandRight", report);
        float bandTop = ReadConst(stampType, "BandTop", report);
        float heightRatio = ReadConst(stampType, "BandHeightRatio", report);
        float fontRatio = ReadConst(stampType, "BandFontRatio", report);
        float fallback = ReadConst(stampType, "FallbackFontSize", report);
        if (bandLeft < 0f || bandBottom < 0f || bandRight > 1f || bandTop > 1f
            || bandRight <= bandLeft || bandTop <= bandBottom)
        {
            report.Fail($"stamp placement: strip ({bandLeft},{bandBottom})-({bandRight},{bandTop}) is outside the card or empty");
            return;
        }
        bool bad = false;
        if (bandLeft <= indexCellRight)
        {
            report.Fail($"stamp placement: strip starts at {bandLeft} of the card width, i.e. on the number cell (ends at {indexCellRight})");
            bad = true;
        }
        if (bandBottom <= glyphTop)
        {
            report.Fail($"stamp placement: strip starts at {bandBottom} of the card height, i.e. on the trait glyph (top {glyphTop})");
            bad = true;
        }
        if (Math.Abs(heightRatio - (bandTop - bandBottom)) > 0.0005f)
        {
            report.Fail($"stamp placement: BandHeightRatio {heightRatio} does not match the strip height {(bandTop - bandBottom)}");
            bad = true;
        }
        if (!bad)
            report.Pass($"stamp placement: strip x {bandLeft}..{bandRight}, y {bandBottom}..{bandTop} of the card is clear of the number cell ({indexCellRight}) and the glyph ({glyphTop})");

        foreach (float card in new[] { 80f, 120f })
        {
            float width = (bandRight - bandLeft) * card;
            float height = (bandTop - bandBottom) * card;
            float font = (float)stampFont.Invoke(null, new object[] { card });
            float expectedFont = Math.Max(card * heightRatio * fontRatio, 6f);
            if (Math.Abs(font - expectedFont) > 0.01f)
            {
                report.Fail($"stamp placement: font size {font} for a {card} card is not {expectedFont} (strip height {height} * {fontRatio})");
                continue;
            }
            if (font > height)
            {
                report.Fail($"stamp placement: font size {font} for a {card} card is taller than the strip {height} (text cannot stay on one line)");
                continue;
            }
            if (3f * font > width)
            {
                report.Fail($"stamp placement: three syllables at {font} need {3f * font} of width, the {card} card strip is only {width}");
                continue;
            }
            report.Pass($"stamp placement: {card} card strip {width}x{height}, font {font} keeps 사용됨 on one line ({3f * font}<={width}, {font}<={height})");
        }
        float noSize = (float)stampFont.Invoke(null, new object[] { 0f });
        if (noSize != fallback)
            report.Fail($"stamp placement: font size for a card without a size is {noSize}, expected the {fallback} fallback");
        else
            report.Pass($"stamp placement: card without a size falls back to {noSize}pt");
    }

    private static float ReadConst(Type type, string name, Report report)
    {
        var field = type?.GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        const float missing = -99.5f;
        if (field == null || !field.IsLiteral)
        {
            report.Fail($"stamp placement: StampNodes.{name} is missing");
            return missing;
        }
        object raw = field.GetRawConstantValue();
        if (!(raw is float value))
        {
            report.Fail($"stamp placement: StampNodes.{name} is {raw}, expected a float");
            return missing;
        }
        return value;
    }

    // The trait nine-grid shows one Korean syllable per trait. The built plugin must
    // carry exactly the glyphs the table documents, each pointing at one syllable,
    // and must leave unknown names alone.
    private static void CheckTraitGlyphMap(Assembly plugin, string glyphTsv, Report report)
    {
        var type = plugin.GetType("WorldOfKungfuKoreanPatch.TraitGlyphMap");
        var reading = type?.GetMethod("Reading", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        var readingOf = type?.GetMethod("ReadingOf", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        var count = type?.GetProperty("Count", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (reading == null || readingOf == null || count == null)
        {
            report.Fail("trait glyph map missing from the plugin");
            return;
        }
        if (glyphTsv == null)
        {
            report.Note("trait glyph map: table cross-check skipped (--glyphs not given)");
        }
        else if (!File.Exists(glyphTsv))
        {
            report.Fail($"trait glyph map: {glyphTsv} missing");
        }
        else
        {
            var lines = File.ReadAllLines(glyphTsv);
            int bad = 0, rows = 0;
            foreach (string line in lines)
            {
                if (line.Length == 0 || line.StartsWith("glyph\t", StringComparison.Ordinal)) continue;
                string[] cells = line.Split('\t');
                if (cells.Length != 7 || cells[0].Length != 1 || cells[1].Length != 1)
                {
                    report.Fail($"trait glyph map: malformed row \"{line}\"");
                    bad++;
                    continue;
                }
                rows++;
                char actual = (char)reading.Invoke(null, new object[] { cells[0][0] });
                if (actual != cells[1][0])
                {
                    report.Fail($"trait glyph map: plugin reads {cells[0]} as {actual}, table says {cells[1]}");
                    bad++;
                }
            }
            int pluginCount = (int)count.GetValue(null);
            if (pluginCount != rows)
                report.Fail($"trait glyph map: plugin has {pluginCount} glyphs, table has {rows}");
            else if (bad == 0)
                report.Pass($"trait glyph map: plugin and table agree on {rows} glyphs");
        }
        var samples = new (string Name, string Expected)[]
        {
            ("鹰爪功", "응"), ("内功心法", "내"), ("无为而治", "무"),
            ("一鸣惊人", "일"), ("好整以暇", "호"), ("北冥神功", "북"),
        };
        foreach (var sample in samples)
        {
            string actual = (string)readingOf.Invoke(null, new object[] { sample.Name });
            if (actual != sample.Expected)
                report.Fail($"trait glyph: \"{sample.Name}\" -> \"{actual}\", expected {sample.Expected}");
            else
                report.Pass($"trait glyph: \"{sample.Name}\" -> {actual}");
        }
        if ((string)readingOf.Invoke(null, new object[] { "unknown" }) != null)
            report.Fail("trait glyph: an unknown name produced a reading");
        else
            report.Pass("trait glyph map leaves names it does not know alone");
    }

    // Every game patch ships EngineLauncher unchanged, so it must not depend on
    // this patch's types. Called once from Awake on a background thread, it runs
    // <game root>\HyupPatch\hyup-patcher.exe with -mode auto -quiet -game-dir.
    // A missing executable is a no-op, and a path with spaces or a trailing
    // backslash must survive Windows command-line quoting.
    private static void CheckEngineLauncher(Assembly plugin, Report report)
    {
        var type = plugin.GetType("HyupPatch.EngineLauncher", throwOnError: false)
            ?? plugin.GetType("EngineLauncher", throwOnError: false);
        var buildArguments = type?.GetMethod("BuildArguments", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
            null, new[] { typeof(string) }, null);
        var quoteArgument = type?.GetMethod("QuoteArgument", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
            null, new[] { typeof(string) }, null);
        var enginePath = type?.GetMethod("EnginePath", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
            null, new[] { typeof(string) }, null);
        var createStartInfo = type?.GetMethod("CreateStartInfo", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
            null, new[] { typeof(string), typeof(string) }, null);
        var launch = type?.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            .FirstOrDefault(m => m.Name == "Launch" && m.GetParameters().Length == 2);
        if (type == null || buildArguments == null || quoteArgument == null || enginePath == null
            || createStartInfo == null || launch == null)
        {
            report.Fail("engine launcher: EngineLauncher.BuildArguments/QuoteArgument/EnginePath/CreateStartInfo/Launch missing");
            return;
        }

        string spacedRoot = "C:\\Games\\World of Kungfu";
        string spacedExpected = "-mode auto -quiet -game-dir \"C:\\Games\\World of Kungfu\"";
        string spacedActual = (string)buildArguments.Invoke(null, new object[] { spacedRoot });
        if (spacedActual == spacedExpected)
            report.Pass($"engine launcher: path with spaces is quoted ({spacedActual})");
        else
            report.Fail($"engine launcher: path with spaces built \"{spacedActual}\", expected \"{spacedExpected}\"");

        string trailingRoot = "C:\\Games\\World of Kungfu\\";
        string trailingExpected = "-mode auto -quiet -game-dir \"C:\\Games\\World of Kungfu\\\\\"";
        string trailingActual = (string)buildArguments.Invoke(null, new object[] { trailingRoot });
        if (trailingActual == trailingExpected)
            report.Pass($"engine launcher: trailing backslash is doubled before the closing quote ({trailingActual})");
        else
            report.Fail($"engine launcher: trailing backslash built \"{trailingActual}\", expected \"{trailingExpected}\"");

        string quoteInput = "C:\\Games\\A \"B\"\\";
        string quoteExpected = "\"C:\\Games\\A \\\"B\\\"\\\\\"";
        string quoteActual = (string)quoteArgument.Invoke(null, new object[] { quoteInput });
        if (quoteActual == quoteExpected)
            report.Pass("engine launcher: embedded quote and trailing backslash are escaped");
        else
            report.Fail($"engine launcher: QuoteArgument returned \"{quoteActual}\", expected \"{quoteExpected}\"");

        string root = "C:\\Games\\World of Kungfu\\";
        string expectedPath = Path.Combine(root, "HyupPatch", "hyup-patcher.exe");
        string actualPath = (string)enginePath.Invoke(null, new object[] { root });
        if (string.Equals(actualPath, expectedPath, StringComparison.OrdinalIgnoreCase))
            report.Pass("engine launcher: executable path is <game root>\\HyupPatch\\hyup-patcher.exe");
        else
            report.Fail($"engine launcher: executable path {Describe(actualPath)}, expected {Describe(expectedPath)}");

        try
        {
            object info = createStartInfo.Invoke(null, new object[] { expectedPath, spacedActual });
            bool useShellExecute = (bool)info.GetType().GetProperty("UseShellExecute").GetValue(info);
            bool createNoWindow = (bool)info.GetType().GetProperty("CreateNoWindow").GetValue(info);
            if (!useShellExecute && createNoWindow)
                report.Pass("engine launcher: start info uses UseShellExecute=false and CreateNoWindow=true");
            else
                report.Fail($"engine launcher: UseShellExecute={useShellExecute}, CreateNoWindow={createNoWindow}");
        }
        catch (Exception ex)
        {
            report.Fail($"engine launcher: CreateStartInfo threw {Describe(ex)}");
        }

        // No exe under this root: Launch must do nothing and report it did not start a thread.
        var ensure = type.GetMethod("EnsureEngine", BindingFlags.Static | BindingFlags.NonPublic);
        var recovery = Directory.CreateTempSubdirectory("wok-engine-");
        try
        {
            string exe = Path.Combine(recovery.FullName, "hyup-patcher.exe");
            string old = Path.Combine(recovery.FullName, "hyup-patcher.old.exe");
            File.WriteAllText(old, "previous");
            if (ensure?.Invoke(null, new object[] { exe }) is true && !File.Exists(old) && File.ReadAllText(exe) == "previous")
                report.Pass("engine launcher: interrupted swap restored");
            else report.Fail("engine launcher: interrupted swap not restored");
            File.WriteAllText(old, "stale");
            if (ensure?.Invoke(null, new object[] { exe }) is true && File.ReadAllText(exe) == "previous")
                report.Pass("engine launcher: current engine preferred");
            else report.Fail("engine launcher: current engine overwritten");
        }
        finally { recovery.Delete(true); }

        string missingRoot = Path.Combine(Path.GetTempPath(), "wok-hyup-missing-" + Guid.NewGuid().ToString("N"));
        try
        {
            bool started = (bool)launch.Invoke(null, new object[] { missingRoot, null });
            bool emptyStarted = (bool)launch.Invoke(null, new object[] { "", null });
            if (!started && !emptyStarted)
                report.Pass("engine launcher: missing hyup-patcher.exe is a no-op (no process started, no exception)");
            else
                report.Fail($"engine launcher: missing exe launch returned started={started}, empty={emptyStarted}");
        }
        catch (Exception ex)
        {
            report.Fail($"engine launcher: missing exe launch threw {Describe(ex)}");
        }
    }

    private static void CheckNumerals(Assembly game, Report report)
    {
        var commonFunc = game.GetType("CommonFunc");
        var sharedData = game.GetType("SharedData");
        var convert = commonFunc?.GetMethod("ConvertToChineseNumber", BindingFlags.Public | BindingFlags.Static);
        var hanzi = sharedData?.GetMethod("Translate2Hanzi", BindingFlags.Public | BindingFlags.Instance);

        if (convert == null || hanzi == null)
        {
            report.Fail("numeral methods missing");
            return;
        }

        foreach (var value in new[] { 0, 3, 9, 125 })
        {
            string result = (string)convert.Invoke(null, new object[] { value });
            if (result == value.ToString())
                report.Pass($"ConvertToChineseNumber({value}) = \"{result}\" (Arabic)");
            else
                report.Fail($"ConvertToChineseNumber({value}) = \"{result}\", expected Arabic");
        }

        object shared = null;
        try { shared = Activator.CreateInstance(sharedData); } catch { }
        if (shared == null)
        {
            report.Fail("SharedData instance could not be created for Translate2Hanzi");
            return;
        }
        foreach (var value in new[] { 0, 3, 25 })
        {
            string result = (string)hanzi.Invoke(shared, new object[] { value });
            if (result == value.ToString())
                report.Pass($"Translate2Hanzi({value}) = \"{result}\" (Arabic)");
            else
                report.Fail($"Translate2Hanzi({value}) = \"{result}\", expected Arabic");
        }
    }

    private static void CheckDisplayHelpers(Assembly plugin, Assembly game, Report report)
    {
        var pluginType = plugin.GetType("WorldOfKungfuKoreanPatch.TwokfKoreanPatchPlugin");

        var helpers = plugin.GetType("WorldOfKungfuKoreanPatch.DisplayTextHelpers");
        var hooks = plugin.GetType("WorldOfKungfuKoreanPatch.DisplayHooks");
        var koMapField = pluginType?.GetField("KoMap", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        var koMap = koMapField?.GetValue(null) as IDictionary;
        if (koMap == null || helpers == null || hooks == null)
        {
            report.Fail("plugin display helpers not reachable");
            return;
        }

        koMap["破庙大侠"] = "폐묘대협";
        koMap["荒郊野坟，啥都没有。"] = "황야의 무덤이라 뭐가 있겠어.";

        var translate = helpers.GetMethod("TranslateExactOrKeep", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (translate != null)
        {
            string nickname = (string)translate.Invoke(null, new object[] { "破庙大侠" });
            string tomb = (string)translate.Invoke(null, new object[] { "荒郊野坟，啥都没有。" });
            string untouched = (string)translate.Invoke(null, new object[] { "not-a-key" });
            if (nickname == "폐묘대협") report.Pass($"chat/nickname display translation: 破庙大侠 -> {nickname}");
            else report.Fail($"chat/nickname display translation returned {nickname}");
            if (tomb == "황야의 무덤이라 뭐가 있겠어.") report.Pass("chat display translation: tomb horimono translated");
            else report.Fail($"chat display translation returned {tomb}");
            if (untouched == "not-a-key") report.Pass("chat display translation leaves unknown text untouched");
            else report.Fail($"unknown text was modified: {untouched}");
        }
        else
        {
            report.Fail("TranslateExactOrKeep missing");
        }

        var noteDisplay = hooks.GetMethod("B12NoteDisplay", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        var rowType = game.GetType("gang_b12Table")?.GetNestedType("Row", BindingFlags.Public | BindingFlags.NonPublic);
        if (noteDisplay == null || rowType == null)
        {
            report.Fail("b12 Note_Trans helper or Row type missing");
            return;
        }
        try
        {
            object row = Activator.CreateInstance(rowType);
            rowType.GetField("Note")?.SetValue(row, "原始说明");
            rowType.GetField("Note_Trans")?.SetValue(row, "번역된 설명");
            string translated = (string)noteDisplay.Invoke(null, new object[] { row });
            if (translated == "번역된 설명") report.Pass("b12 tooltip shows Note_Trans when present");
            else report.Fail($"b12 tooltip returned '{translated}', expected Note_Trans");
            rowType.GetField("Note_Trans")?.SetValue(row, "");
            string fallback = (string)noteDisplay.Invoke(null, new object[] { row });
            if (fallback == "原始说明") report.Pass("b12 tooltip falls back to Note when Note_Trans is empty");
            else report.Fail($"b12 fallback returned '{fallback}'");
        }
        catch (Exception ex)
        {
            report.Fail($"b12 helper threw {Describe(ex)}");
        }
    }

    // A game update must not be able to take the whole patch down. Both checks
    // drive the plugin's own code, so they need no working Harmony:
    //   A. PatchClasses: a hook whose Harmony attribute cannot be constructed and
    //      a hook whose target type is gone are both skipped with one warning
    //      each, and the hook classes after them are still registered.
    //   B. HookGuard: a hook that reads a row field the new game format no
    //      longer has keeps its exception inside the hook, logs one warning,
    //      turns only itself off, and leaves its neighbour running.
    private static void CheckHookRobustness(Assembly plugin, string fixturePath, Report report)
    {
        if (string.IsNullOrEmpty(fixturePath) || !File.Exists(fixturePath))
        {
            report.Fail($"hook robustness: fixture assembly missing ({fixturePath ?? "--fixture not given"})");
            return;
        }

        var pluginType = plugin.GetType("WorldOfKungfuKoreanPatch.TwokfKoreanPatchPlugin");
        var diagnostics = plugin.GetType("WorldOfKungfuKoreanPatch.Diagnostics");
        var guard = plugin.GetType("WorldOfKungfuKoreanPatch.HookGuard");
        var patchClasses = pluginType?.GetMethod("PatchClasses",
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        var sinkField = diagnostics?.GetField("Sink",
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        var isDisabled = guard?.GetMethod("IsDisabled",
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (patchClasses == null || sinkField == null || isDisabled == null)
        {
            report.Fail("hook robustness: plugin registration/guard surface missing");
            return;
        }

        var messages = new List<string>();
        sinkField.SetValue(null, (Action<string>)messages.Add);

        // The fixture's guarded hook translates the row field it reads, so the
        // normal case has a visible result.
        var koMap = pluginType.GetField("KoMap",
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) as IDictionary;
        if (koMap != null) koMap["中文名称"] = "한국어 이름";

        Assembly fixture;
        try
        {
            fixture = Assembly.LoadFrom(fixturePath);
        }
        catch (Exception ex)
        {
            report.Fail($"hook robustness: fixture load failed {Describe(ex)}");
            return;
        }

        var ns = "WorldOfKungfuKoreanPatch.HookFixtures.";
        Type targets, rowType, renamedType;
        try
        {
            targets = fixture.GetType(ns + "FixtureTargets", throwOnError: true);
            rowType = fixture.GetType(ns + "Row", throwOnError: true);
            renamedType = fixture.GetType(ns + "RenamedRow", throwOnError: true);
        }
        catch (Exception ex)
        {
            report.Fail($"hook robustness: fixture types missing {Describe(ex)}");
            return;
        }

        // A. registration continuation. The patcher stands in for Harmony: it
        // resolves the type named by a [HarmonyPatch("<type>", "<method>")] attribute
        // and fails when that type is gone, which is exactly what Harmony does.
        var registered = new List<string>();
        int patched;
        try
        {
            Func<Type, bool> harmonyLike = type =>
            {
                var data = type.GetCustomAttributesData().FirstOrDefault(d =>
                    d.AttributeType.Name == "HarmonyPatch" && d.ConstructorArguments.Count == 2
                    && d.ConstructorArguments.All(a => a.ArgumentType == typeof(string)));
                if (data != null)
                {
                    string typeName = data.ConstructorArguments[0].Value as string;
                    string methodName = data.ConstructorArguments[1].Value as string;
                    if (FindType(fixture, typeName) == null)
                        throw new InvalidOperationException($"target type {typeName} not found");
                    if (FindMethod(fixture, typeName, methodName) == null)
                        throw new InvalidOperationException($"target method {typeName}.{methodName} not found");
                }
                registered.Add(type.Name);
                return true;
            };
            patched = (int)patchClasses.Invoke(null, new object[] { fixture, harmonyLike });
        }
        catch (Exception ex)
        {
            report.Fail($"hook robustness (registration): PatchClasses threw {Describe(ex)}");
            return;
        }

        if (patched >= 4)
            report.Pass($"hook robustness: registration continued past broken hooks ({patched} hook classes registered)");
        else
            report.Fail($"hook robustness: only {patched} hook class(es) registered, a broken hook stopped the scan");

        foreach (string expected in new[] { "GuardedFieldHook", "MissingFieldHook", "HealthySiblingHook", "RelayHookA", "RelayHookB" })
        {
            if (registered.Contains(expected))
                report.Pass($"hook robustness: {expected} registered after the broken hooks");
            else
                report.Fail($"hook robustness: {expected} was not registered");
        }

        foreach (string broken in new[] { "AttributeFailsHook", "MissingTypeHook" })
        {
            if (registered.Contains(broken))
                report.Fail($"hook robustness: {broken} was registered although it cannot work");
            if (messages.Any(m => m.Contains(broken)))
                report.Pass($"hook robustness: {broken} skipped with a warning, scan continued");
            else
                report.Fail($"hook robustness: no warning for {broken}");
        }

        // B. field-access containment, first with the field present
        MethodInfo fieldPostfix = null, siblingPostfix = null;
        foreach (string typeName in new[] { "GuardedFieldHook", "HealthySiblingHook" })
        {
            var hookType = fixture.GetType(ns + typeName);
            var postfix = hookType?.GetMethod("Postfix", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (hookType == null || postfix == null)
            {
                report.Fail($"hook robustness: {typeName}.Postfix missing");
                return;
            }
            if (typeName == "GuardedFieldHook") fieldPostfix = postfix;
            else siblingPostfix = postfix;
        }

        object goodRow, renamedRow;
        try
        {
            goodRow = Activator.CreateInstance(rowType);
            renamedRow = Activator.CreateInstance(renamedType);
        }
        catch (Exception ex)
        {
            report.Fail($"hook robustness: fixture rows not creatable {Describe(ex)}");
            return;
        }

        messages.Clear();
        try
        {
            fieldPostfix.Invoke(null, new[] { goodRow });
            siblingPostfix.Invoke(null, Array.Empty<object>());
            string translated = rowType.GetField("zh_CH")?.GetValue(goodRow) as string;
            if (translated == "한국어 이름")
                report.Pass($"hook robustness: the guard passes the normal case through (zh_CH -> {translated})");
            else
                report.Fail($"hook robustness: guarded hook did not translate the present field (got '{translated}')");
            if (messages.Count == 0)
                report.Pass("hook robustness: no warning while the row field is present");
            else
                report.Fail($"hook robustness: {messages.Count} warning(s) while the row field was present: {messages[0]}");
        }
        catch (Exception ex)
        {
            report.Fail($"hook robustness (field present): {Describe(ex)}");
            return;
        }

        // C. a required field that no longer exists must not end the hook quietly:
        //    HookGuard.Require raises, Run logs one warning, only that hook stops.
        var missingFieldPostfix = fixture.GetType(ns + "MissingFieldHook")
            ?.GetMethod("Postfix", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (missingFieldPostfix == null)
        {
            report.Fail("hook robustness: MissingFieldHook.Postfix missing");
            return;
        }

        messages.Clear();
        bool missingFieldEscaped = false;
        for (int call = 1; call <= 2; call++)
        {
            try
            {
                missingFieldPostfix.Invoke(null, Array.Empty<object>());
            }
            catch (Exception ex)
            {
                missingFieldEscaped = true;
                report.Fail($"hook robustness (required field): exception escaped on call {call}: {Describe(ex)}");
            }
        }
        if (!missingFieldEscaped)
            report.Pass("hook robustness: a vanished required field stayed inside the hook");

        int missingFieldHits = (int)(targets.GetField("MissingFieldHits")?.GetValue(null) ?? -1);
        if (missingFieldHits == 0)
            report.Pass("hook robustness: the hook body stopped at the required-field check (0 runs)");
        else
            report.Fail($"hook robustness: the hook body ran {missingFieldHits} time(s) past a missing required field");

        const string requiredLabel = "fixture.LoadTable.required-field";
        int requiredWarnings = messages.Count(m => m.Contains(requiredLabel));
        if (requiredWarnings == 1)
            report.Pass("hook robustness: one warning for the vanished required field across two calls");
        else
            report.Fail($"hook robustness: {requiredWarnings} warning(s) for the vanished required field, expected exactly 1");
        if ((bool)isDisabled.Invoke(null, new object[] { requiredLabel }))
            report.Pass("hook robustness: the hook with the vanished field turned itself off");
        else
            report.Fail("hook robustness: the hook with the vanished field stayed enabled");

        // D. the same hook after the game drops the field
        messages.Clear();
        targets.GetField("HealthyHits")?.SetValue(null, 0);
        bool reachedCaller = false;
        for (int call = 1; call <= 2; call++)
        {
            try
            {
                fieldPostfix.Invoke(null, new[] { renamedRow });
                siblingPostfix.Invoke(null, Array.Empty<object>());
            }
            catch (Exception ex)
            {
                reachedCaller = true;
                report.Fail($"hook robustness (field gone): exception reached the game on call {call}: {Describe(ex)}");
            }
        }
        if (!reachedCaller)
            report.Pass("hook robustness: missing row field stayed inside the hook, the game call returned normally");

        int fieldWarnings = messages.Count(m => m.Contains("[hook] fixture.LoadTable.row-field"));
        if (fieldWarnings == 1)
            report.Pass("hook robustness: one warning for the disabled hook across two calls");
        else
            report.Fail($"hook robustness: {fieldWarnings} warning(s) for the field-less hook, expected exactly 1");

        int healthyHits = (int)(targets.GetField("HealthyHits")?.GetValue(null) ?? -1);
        if (healthyHits == 2)
            report.Pass($"hook robustness: the neighbouring hook kept running ({healthyHits}/2 calls after the fault)");
        else
            report.Fail($"hook robustness: neighbouring hook ran {healthyHits} time(s), expected 2");

        if ((bool)isDisabled.Invoke(null, new object[] { "fixture.LoadTable.row-field" }))
            report.Pass("hook robustness: only the faulting hook turned itself off");
        else
            report.Fail("hook robustness: the faulting hook was not disabled after the field disappeared");
        if ((bool)isDisabled.Invoke(null, new object[] { "fixture.LoadTable.healthy-sibling" }))
            report.Fail("hook robustness: the healthy hook was disabled by its neighbour's fault");
        else
            report.Pass("hook robustness: the healthy neighbour hook is still enabled");
    }
}
