// HookFixtures: a test-only stand-in assembly for tools/DisplayAudit runtime
// checks. It answers one question: when the game changes underneath the patch,
// does one broken hook take the whole display fix down?
//
//   FixtureTargets.LoadTable  -> GuardedFieldHook (row field removed) + HealthySiblingHook
//   FixtureTargets.RelayA/B   -> healthy hooks registered after the broken ones
//   AttributeFailsHook        -> the Harmony attribute cannot even be constructed
//   MissingTypeHook           -> the patch target type does not exist in this build
//   MissingFieldHook          -> a required FieldInfo resolved to null, so the hook
//                                must warn once and stop instead of returning quietly
//
// Nothing here is packaged: tools/ is not part of the release ZIP, and the plugin
// never references this assembly.

using System;
using System.Reflection;
using HarmonyLib;
using WorldOfKungfuKoreanPatch;

namespace WorldOfKungfuKoreanPatch.HookFixtures
{
    public static class FixtureTargets
    {
        public static int LoadTableCalls;
        public static int HealthyHits;
        public static int RelayAHits;
        public static int RelayBHits;

        /// <summary>Incremented only when a hook got past its required-field check.</summary>
        public static int MissingFieldHits;

        /// <summary>Stands in for a patched game method: it only shows what it was given.</summary>
        public static string LoadTable(object row)
        {
            LoadTableCalls++;
            return DisplayTextHelpers.TranslateExactOrKeep("仿真行");
        }

        public static string RelayA() { RelayAHits++; return "A"; }

        public static string RelayB() { RelayBHits++; return "B"; }
    }

    /// <summary>A row of the current build, with the field the hook expects.</summary>
    public sealed class Row
    {
        public string zh_CH = "中文名称";
        public string name_Trans = "";
    }

    /// <summary>A row of the "updated game": the field the hook reads is gone.</summary>
    public sealed class RenamedRow
    {
        public string Title = "标题";
    }

    // --- hooks that must fail without stopping registration -------------------

    /// <summary>
    /// An attribute subclass whose constructor throws, which is what a Harmony
    /// attribute carrying a vanished typeof() does at lookup time. The lookup
    /// itself must be inside the registration try block.
    /// </summary>
    public sealed class BrokenAttribute : HarmonyPatch
    {
        public BrokenAttribute()
        {
            throw new InvalidOperationException("simulated Harmony attribute failure");
        }
    }

    [BrokenAttribute]
    public static class AttributeFailsHook
    {
        public static void Postfix() { }
    }

    [HarmonyPatch("Fixture.InBuild.This.Type.Is.Gone", "InitLanguage")]
    public static class MissingTypeHook
    {
        public static void Postfix() { }
    }

    // --- hooks that must survive a neighbour's failure ------------------------

    /// <summary>
    /// Reads a row field the way the real table hooks do. In the real plugin the
    /// access is compile-time bound and raises MissingFieldException when the
    /// field is gone; the same fault is raised here explicitly.
    /// </summary>
    [HarmonyPatch(typeof(FixtureTargets), nameof(FixtureTargets.LoadTable))]
    public static class GuardedFieldHook
    {
        public const string Label = "fixture.LoadTable.row-field";

        public static void Postfix(object row)
        {
            HookGuard.Run(Label, row, Apply);
        }

        private static void Apply(object row)
        {
            var field = row?.GetType().GetField("zh_CH",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (field == null)
                throw new MissingFieldException(row == null ? "null" : row.GetType().FullName, "zh_CH");
            field.SetValue(row, DisplayTextHelpers.TranslateExactOrKeep((string)field.GetValue(row)));
        }
    }

    /// <summary>
    /// A hook whose required FieldInfo resolved to null because this game build no
    /// longer has the field. It must not return quietly: HookGuard.Require raises,
    /// Run logs one warning, and only this hook stops.
    /// </summary>
    [HarmonyPatch(typeof(FixtureTargets), nameof(FixtureTargets.LoadTable))]
    public static class MissingFieldHook
    {
        public const string Label = "fixture.LoadTable.required-field";
        public const string FieldName = "m_VanishedField";

        public static void Postfix()
        {
            HookGuard.Run(Label, Apply);
        }

        private static void Apply()
        {
            var field = typeof(Row).GetField(FieldName,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            HookGuard.Require(field, typeof(Row).FullName, FieldName);
            FixtureTargets.MissingFieldHits++;
        }
    }

    /// <summary>Well-behaved neighbour on the same method: it must keep running.</summary>
    [HarmonyPatch(typeof(FixtureTargets), nameof(FixtureTargets.LoadTable))]
    public static class HealthySiblingHook
    {
        public const string Label = "fixture.LoadTable.healthy-sibling";

        public static void Postfix()
        {
            HookGuard.Run(Label, () => FixtureTargets.HealthyHits++);
        }
    }

    [HarmonyPatch(typeof(FixtureTargets), nameof(FixtureTargets.RelayA))]
    public static class RelayHookA
    {
        public static void Postfix() { }
    }

    [HarmonyPatch(typeof(FixtureTargets), nameof(FixtureTargets.RelayB))]
    public static class RelayHookB
    {
        public static void Postfix() { }
    }
}
