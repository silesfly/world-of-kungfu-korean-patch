// DisplayAudit: verifies the World of Kungfu Korean patch display fixes against
// the real game assembly, without starting the game.
//
//   dotnet run -- inventory --game <Assembly-CSharp.dll> --out <inventory.tsv>
//   dotnet run -- verify    --game <Assembly-CSharp.dll> --tsv <translations.tsv> \
//                           --audit <docs/display-literal-audit.tsv> [--legacy]
//
// The live Harmony checks (including hook fault isolation) live in
// tools/RuntimeChecks: that tool must not carry Mono.Cecil 0.11.5 in its
// process, or HarmonyX's MonoMod invoker binds to the wrong Cecil version.
//
// verify checks, for the assembly the patch targets:
//   1. every fragment target method exists and still holds the Chinese literal,
//   2. every literal is replaced by a Korean fragment (no Han left in the map),
//   3. the composed sentences the game builds keep no Han,
//   4. the TSV keeps its [teammates] tokens and its format,
//   5. the display-time fix surfaces (b12 Note_Trans, Chat/AddChatList, numerals)
//      still exist and the numeral callers are the documented display sites,
//   6. every Chinese literal in the assembly is classified in the audit table
//      as translated / not shown / unverified, and none is left unhandled.
//
// --legacy runs the same checks with an empty fragment map, which is what the
// pre-fix plugin did (no replacement at all). It must fail; that is the
// negative control for these tests.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Mono.Cecil;
using Mono.Cecil.Cil;
using WorldOfKungfuKoreanPatch.Display;

internal sealed class InventoryEntry
{
    internal InventoryEntry(string type, string method, string literal)
    {
        Type = type;
        Method = method;
        Literal = literal;
    }

    internal string Type { get; }
    internal string Method { get; }
    internal string Literal { get; }
    internal string Key => Type + "\t" + Method + "\t" + Literal.Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");
}

internal static class Program
{
    private const int ExpectedTeammateTokenRows = 25;
    private const int ExpectedTagFragmentRows = 4;

    private static int Main(string[] args)
    {
        if (args.Length < 1) return Usage();
        string mode = args[0];
        var options = ParseOptions(args);
        string gamePath = options.GetValueOrDefault("game");
        if (gamePath == null || !File.Exists(gamePath)) return Usage();

        if (mode == "inventory")
        {
            string outPath = options.GetValueOrDefault("out");
            if (outPath == null) return Usage();
            var inventoryEntries = Inventory(gamePath);
            var sb = new StringBuilder();
            sb.AppendLine("type\tmethod\tliteral");
            foreach (var entry in inventoryEntries)
                sb.Append(entry.Key).Append('\n');
            File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(false));
            Console.WriteLine($"inventory: {inventoryEntries.Count} Chinese literals -> {outPath}");
            return 0;
        }

        if (mode == "trace")
        {
            string traceOut = options.GetValueOrDefault("out");
            if (traceOut == null) return Usage();
            var traceModule = AssemblyDefinition.ReadAssembly(gamePath).MainModule;
            string rendered = RenderTrace(traceModule);
            File.WriteAllText(traceOut, rendered, new UTF8Encoding(false));
            Console.WriteLine($"trace: {CallSites(traceModule).Count} call sites -> {traceOut}");
            return 0;
        }

        if (mode != "verify") return Usage();

        string tsvPath = options.GetValueOrDefault("tsv");
        string auditPath = options.GetValueOrDefault("audit");
        bool legacy = options.ContainsKey("legacy");
        if (tsvPath == null || !File.Exists(tsvPath) || auditPath == null || !File.Exists(auditPath))
            return Usage();

        var module = AssemblyDefinition.ReadAssembly(gamePath).MainModule;
        var report = new Report();
        var entries = Inventory(gamePath);
        var tsv = LoadTsv(tsvPath);
        var audit = LoadAudit(auditPath);
        var mappedByMethod = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        var mappedLiterals = new HashSet<string>(StringComparer.Ordinal);
        if (!legacy)
        {
            foreach (var target in DisplayFragmentMap.Targets)
            {
                mappedByMethod[target.TypeName + "." + target.MethodName] = target.Literals;
                foreach (var pair in target.Literals)
                    mappedLiterals.Add(pair.Key);
            }
        }

        CheckFragments(module, report, mappedByMethod, legacy);
        CheckComposition(report, legacy);
        CheckTsv(tsv, report);
        CheckDisplaySurfaces(module, report);
        CheckCallFlows(module, report);
        CheckStorageScope(module, report);
        CheckNicknameItemLoad(module, report);
        CheckRangeCells(module, report);
        CheckTraitIconGlyphSource(module, report);
        CheckSceneTextAudit(tsv, Path.GetDirectoryName(auditPath), report);
        CheckTraitGlyphTable(tsv, Path.GetDirectoryName(auditPath), report);
        string pluginPath = options.GetValueOrDefault("plugin");
        CheckNoLayoutWrites(pluginPath, report);

        string tracePath = options.GetValueOrDefault("trace");
        if (tracePath != null)
        {
            if (!File.Exists(tracePath))
                report.Fail($"call trace: {tracePath} missing (regenerate with the trace mode)");
            else if (NormalizeNewlines(File.ReadAllText(tracePath)) != NormalizeNewlines(RenderTrace(module)))
                report.Fail($"call trace: {tracePath} does not match the assembly (regenerate with the trace mode)");
            else
                report.Pass($"call trace: {tracePath} matches the assembly call sites");
        }
        CheckAuditCoverage(entries, tsv, audit, mappedLiterals, report);

        if (legacy)
            report.Note("legacy mode: fragment map disabled (pre-fix behaviour)");
        return report.Finish(legacy ? "legacy (pre-fix) run" : "display fix verification");
    }

    // The trace is written with AppendLine, so the tool writes CRLF on Windows and LF
    // elsewhere; the committed table is stored with LF. Normalising the newlines keeps
    // a checkout written on either platform from failing the comparison for a reason
    // that has nothing to do with the assembly.
    private static string NormalizeNewlines(string text)
    {
        return text == null ? "" : text.Replace("\r\n", "\n");
    }

    private static int Usage()
    {
        Console.Error.WriteLine("usage: DisplayAudit inventory --game <Assembly-CSharp.dll> --out <inventory.tsv>");
        Console.Error.WriteLine("       (live Harmony checks: tools/RuntimeChecks --refs <dll dir> --game <Assembly-CSharp.dll> --plugin <WorldOfKungfuKoreanPatch.dll> --fixture <HookFixtures.dll>)");
        Console.Error.WriteLine("       DisplayAudit verify --game <Assembly-CSharp.dll> --tsv <translations.tsv> --audit <audit.tsv>");
        Console.Error.WriteLine("                            [--trace <docs/display-call-trace.tsv>] [--plugin <WorldOfKungfuKoreanPatch.dll>] [--legacy]");
        Console.Error.WriteLine("       (scene text audit and the trait glyph table are read from the --audit directory)");
        Console.Error.WriteLine("       DisplayAudit trace  --game <Assembly-CSharp.dll> --out <call-trace.tsv>");
        return 2;
    }

    private static Dictionary<string, string> ParseOptions(string[] args)
    {
        var options = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int i = 1; i < args.Length; i++)
        {
            if (!args[i].StartsWith("--", StringComparison.Ordinal)) continue;
            string name = args[i].Substring(2);
            if (i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                options[name] = args[++i];
            }
            else
            {
                options[name] = "";
            }
        }
        return options;
    }

    private static List<InventoryEntry> Inventory(string gamePath)
    {
        var module = AssemblyDefinition.ReadAssembly(gamePath).MainModule;
        var entries = new List<InventoryEntry>();
        foreach (var type in CecilHelpers.AllTypes(module))
        {
            foreach (var method in type.Methods)
            {
                if (!method.HasBody) continue;
                foreach (var instruction in method.Body.Instructions)
                {
                    if (instruction.OpCode != OpCodes.Ldstr) continue;
                    if (!(instruction.Operand is string literal) || !CecilHelpers.HasCjk(literal)) continue;
                    entries.Add(new InventoryEntry(type.FullName, method.Name, literal));
                }
            }
        }
        return entries;
    }

    private static void CheckFragments(ModuleDefinition module, Report report,
        Dictionary<string, Dictionary<string, string>> mappedByMethod, bool legacy)
    {
        foreach (var target in DisplayFragmentMap.Targets)
        {
            string label = target.TypeName + "." + target.MethodName;
            var type = module.GetType(target.TypeName) ?? CecilHelpers.AllTypes(module)
                .FirstOrDefault(t => t.FullName == target.TypeName);
            if (type == null)
            {
                report.Fail($"{label}: type not found in assembly");
                continue;
            }

            var method = CecilHelpers.FindMethod(type, target.MethodName, -1);
            if (method == null)
            {
                report.Fail($"{label}: method not found in assembly");
                continue;
            }
            report.Pass($"{label}: method present ({method.Body.Instructions.Count} IL instructions)");

            var literals = method.Body.Instructions
                .Where(i => i.OpCode == OpCodes.Ldstr)
                .Select(i => i.Operand as string)
                .Where(s => s != null)
                .ToList();

            if (legacy)
            {
                // Pre-fix behaviour: the method still returns Chinese fragments.
                int leaked = literals.Count(CecilHelpers.HasCjk);
                report.Note($"{label}: legacy -> {leaked} Chinese literals still reach the display path (expected)");
                if (leaked == 0)
                    report.Fail($"{label}: legacy run found no Chinese literal, test would not catch the defect");
                continue;
            }

            int found = 0;
            int korean = 0;
            foreach (var pair in target.Literals)
            {
                if (literals.Contains(pair.Key)) found++;
                else report.Fail($"{label}: literal missing in method body: {Truncate(pair.Key)}");
                if (CecilHelpers.HasCjk(pair.Value))
                    report.Fail($"{label}: replacement still contains Han: {Truncate(pair.Value)}");
                else
                    korean++;
            }

            report.Pass($"{label}: {found}/{target.Literals.Count} Chinese literals found, {korean}/{target.Literals.Count} replaced by Han-free Korean");
            if (found != target.Literals.Count) report.Fail($"{label}: only {found}/{target.Literals.Count} literals matched");
        }
    }

    private static void CheckComposition(Report report, bool legacy)
    {
        var sampleMap = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        if (!legacy)
        {
            foreach (var target in DisplayFragmentMap.Targets)
                sampleMap[target.TypeName + "." + target.MethodName] = target.Literals;
        }

        foreach (var sample in DisplayFragmentMap.Samples)
        {
            if (!sampleMap.TryGetValue(sample.Target, out var map))
            {
                report.Fail($"compose {sample.Target}: no fragment table");
                continue;
            }
            var text = new StringBuilder();
            int resolved = 0;
            bool missing = false;
            foreach (var part in sample.Parts)
            {
                if (part.StartsWith("@", StringComparison.Ordinal))
                {
                    string original = part.Substring(1);
                    if (map.TryGetValue(original, out string korean))
                    {
                        text.Append(korean);
                        resolved++;
                    }
                    else
                    {
                        text.Append(original);
                        missing = true;
                        report.Fail($"compose {sample.Target}: unmapped part {Truncate(original)}");
                    }
                }
                else
                {
                    text.Append(part);
                }
            }
            string composed = text.ToString();
            if (legacy)
            {
                if (CecilHelpers.HasCjk(composed))
                    report.Note($"compose legacy {sample.Target}: \"{Truncate(composed)}\" still has Han (expected to fail)");
                else
                    report.Fail($"compose legacy {sample.Target}: no Han, test would not catch the defect");
                continue;
            }
            if (CecilHelpers.HasCjk(composed))
                report.Fail($"compose {sample.Target}: Han left in \"{Truncate(composed)}\"");
            else if (resolved == 0)
                report.Fail($"compose {sample.Target}: no mapped part used");
            else
                report.Pass($"compose {sample.Target}: \"{Truncate(composed)}\" is Han-free");
            if (missing) report.Fail($"compose {sample.Target}: mapping incomplete");
        }
    }

    private sealed class TsvData
    {
        internal List<KeyValuePair<string, string>> Rows = new List<KeyValuePair<string, string>>();
        internal HashSet<string> Keys = new HashSet<string>(StringComparer.Ordinal);
        internal Dictionary<string, string> Values = new Dictionary<string, string>(StringComparer.Ordinal);
    }

    private static TsvData LoadTsv(string path)
    {
        var data = new TsvData();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var line in File.ReadLines(path, Encoding.UTF8))
        {
            if (line.Length == 0) continue;
            int tab = line.IndexOf('\t');
            if (tab <= 0) continue;
            string key = line.Substring(0, tab);
            string value = line.Substring(tab + 1);
            data.Rows.Add(new KeyValuePair<string, string>(key, value));
            data.Keys.Add(key);
            if (seen.Add(key))
                data.Values[key] = value;
        }
        return data;
    }

    private static void CheckTsv(TsvData tsv, Report report)
    {
        report.Pass($"TSV: {tsv.Rows.Count} rows loaded");

        if (tsv.Rows.Count != tsv.Keys.Count)
            report.Fail($"TSV: duplicate keys present ({tsv.Rows.Count - tsv.Keys.Count})");
        else
            report.Pass("TSV: keys unique");

        int emptyValues = tsv.Rows.Count(r => string.IsNullOrEmpty(r.Value));
        if (emptyValues != 0) report.Fail($"TSV: {emptyValues} empty translations");
        else report.Pass("TSV: no empty translations");

        int cjkValues = tsv.Rows.Count(r => CecilHelpers.HasCjk(r.Value));
        if (cjkValues != 0) report.Fail($"TSV: {cjkValues} translations still contain Han");
        else report.Pass("TSV: no Han in translations");

        int tokenKeys = tsv.Rows.Count(r => r.Key.Contains("[teammates]"));
        int tokenValues = tsv.Rows.Count(r => r.Value.Contains("[teammates]"));
        if (tokenKeys != ExpectedTeammateTokenRows)
            report.Fail($"TSV: [teammates] source rows {tokenKeys} != {ExpectedTeammateTokenRows}");
        else
            report.Pass($"TSV: [teammates] source rows {tokenKeys}");
        if (tokenValues != tokenKeys)
            report.Fail($"TSV: [teammates] kept in {tokenValues}/{tokenKeys} translations");
        else
            report.Pass($"TSV: [teammates] token kept in all {tokenValues} translations");

        int localizedTokens = tsv.Rows.Count(r => r.Value.Contains("[동료]") || r.Value.Contains("[아군]"));
        if (localizedTokens != 0)
            report.Fail($"TSV: {localizedTokens} translations replace the game token with Korean text");
        else
            report.Pass("TSV: no [동료]/[아군] token replacements");

        int unbalancedWhileKeyBalanced = 0;
        int fragmentRows = 0;
        int placeholderMismatch = 0;
        int totalOpen = 0;
        int totalClose = 0;
        foreach (var row in tsv.Rows)
        {
            int keyOpen = CountOf(row.Key, "<color");
            int keyClose = CountOf(row.Key, "</color>");
            int open = CountOf(row.Value, "<color");
            int close = CountOf(row.Value, "</color>");
            totalOpen += open;
            totalClose += close;
            if (keyOpen != keyClose)
            {
                // Known tag fragments: the game concatenates several rows into one
                // coloured sentence, and one documented row carries a '/color>'
                // typo in the source while its translation closes correctly.
                fragmentRows++;
                continue;
            }
            if (open != close) unbalancedWhileKeyBalanced++;
            foreach (var token in new[] { "{0}", "{1}", "{2}", "$1", "%s" })
            {
                if (CountOf(row.Key, token) != CountOf(row.Value, token)) placeholderMismatch++;
            }
        }
        // Tag fragments are rows whose *source* also carries an unbalanced tag:
        // the game concatenates them into one coloured sentence (30472, 30547,
        // 30548) or the source has the documented '/color>' typo (19836).
        if (fragmentRows != ExpectedTagFragmentRows)
            report.Fail($"TSV: {fragmentRows} tag-fragment rows, expected {ExpectedTagFragmentRows}");
        else
            report.Pass($"TSV: {fragmentRows} documented tag/typo fragment rows (source unbalanced)");
        report.Note($"TSV: <color> tags {totalOpen} opens / {totalClose} closes (fragments excluded from the per-row rule)");
        if (unbalancedWhileKeyBalanced != 0) report.Fail($"TSV: {unbalancedWhileKeyBalanced} rows with unbalanced <color> tags");
        else report.Pass("TSV: <color> balanced in every row whose source is balanced");
        if (placeholderMismatch != 0) report.Fail($"TSV: {placeholderMismatch} rows with placeholder count mismatch");
        else report.Pass("TSV: placeholders preserved");

        foreach (var pair in DisplayFragmentMap.DisplayTimeLiterals)
        {
            if (!tsv.Values.TryGetValue(pair.Key, out string translated))
            {
                report.Fail($"TSV: display-time literal key missing: {Truncate(pair.Key)}");
                continue;
            }
            if (translated != pair.Value)
                report.Fail($"TSV: display-time literal {Truncate(pair.Key)} is '{Truncate(translated)}', expected '{Truncate(pair.Value)}'");
        }
        if (tsv.Values.ContainsKey("荒郊野坟，啥都没有。"))
            report.Pass("TSV: tomb chat fallback key present (translated at display time)");
        else
            report.Fail("TSV: tomb chat fallback key missing");
        if (tsv.Values.ContainsKey("矮油！这不是<color=red>大师兄</color>的坟嘛？"))
            report.Pass("TSV: gang_e03 tomb horimono key present (translated at display time)");
        else
            report.Fail("TSV: gang_e03 tomb horimono key missing");
    }

    private static void CheckDisplaySurfaces(ModuleDefinition module, Report report)
    {
        var b12Row = CecilHelpers.AllTypes(module).FirstOrDefault(t => t.FullName == "gang_b12Table/Row");
        if (b12Row == null) report.Fail("gang_b12Table/Row type not found");
        else
        {
            bool note = b12Row.Fields.Any(f => f.Name == "Note");
            bool noteTrans = b12Row.Fields.Any(f => f.Name == "Note_Trans");
            if (note && noteTrans) report.Pass("b12 Row: Note and Note_Trans present (tooltip shows Note_Trans)");
            else report.Fail($"b12 Row: Note={note}, Note_Trans={noteTrans}");
        }

        var map = module.GetType("MapController");
        if (map == null) report.Fail("MapController type not found");
        else
        {
            bool chat = map.Methods.Any(m => m.Name == "Chat" && m.Parameters.Count == 6);
            bool addChat = map.Methods.Any(m => m.Name == "AddChatList" && m.Parameters.Count == 2);
            if (chat && addChat) report.Pass("MapController: Chat/AddChatList overloads present (raw CSV chat translated)");
            else report.Fail($"MapController: Chat={chat}, AddChatList={addChat}");
        }

        var commonFunc = module.GetType("CommonFunc");
        var sharedData = module.GetType("SharedData");
        bool convert = commonFunc != null && commonFunc.Methods.Any(m => m.Name == "ConvertToChineseNumber" && m.Parameters.Count == 1);
        bool hanzi = sharedData != null && sharedData.Methods.Any(m => m.Name == "Translate2Hanzi" && m.Parameters.Count == 1);
        if (convert && hanzi) report.Pass("numerals: ConvertToChineseNumber/Translate2Hanzi present (prefixed to Arabic digits)");
        else report.Fail($"numerals: ConvertToChineseNumber={convert}, Translate2Hanzi={hanzi}");

        var numeralCallers = CallersOf(module, "CommonFunc", "ConvertToChineseNumber");
        if (numeralCallers.SetEquals(new[] { "SectCanvasController", "TraitIconController" }))
            report.Pass("numerals: ConvertToChineseNumber callers are display-only " + string.Join(",", numeralCallers.OrderBy(x => x)));
        else
            report.Fail("numerals: ConvertToChineseNumber callers changed: " + string.Join(",", numeralCallers.OrderBy(x => x)));
        var hanziCallers = CallersOf(module, "SharedData", "Translate2Hanzi");
        if (hanziCallers.SetEquals(new[] { "DataRecordManager", "ManualController", "MapController" }))
            report.Pass("numerals: Translate2Hanzi callers are display-only " + string.Join(",", hanziCallers.OrderBy(x => x)));
        else
            report.Fail("numerals: Translate2Hanzi callers changed: " + string.Join(",", hanziCallers.OrderBy(x => x)));
    }

    private static HashSet<string> CallersOf(ModuleDefinition module, string typeName, string methodName)
    {
        var declared = module.GetType(typeName)?.Methods.FirstOrDefault(m => m.Name == methodName);
        var callers = new HashSet<string>(StringComparer.Ordinal);
        foreach (var type in CecilHelpers.AllTypes(module))
        {
            foreach (var method in type.Methods)
            {
                if (!method.HasBody) continue;
                foreach (var instruction in method.Body.Instructions)
                {
                    MethodReference called = instruction.Operand as MethodReference;
                    if (called == null || called.Name != methodName || called.DeclaringType?.Name != typeName) continue;
                    if (declared != null)
                    {
                        try { if (called.Resolve() != declared) continue; }
                        catch { continue; }
                    }
                    callers.Add(type.Name);
                }
            }
        }
        return callers;
    }

    private sealed class AuditRow
    {
        internal string Class;
        internal string Evidence;
    }

    private static Dictionary<string, AuditRow> LoadAudit(string path)
    {
        var rows = new Dictionary<string, AuditRow>(StringComparer.Ordinal);
        foreach (var line in File.ReadLines(path, Encoding.UTF8))
        {
            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal) || line.StartsWith("type\t", StringComparison.Ordinal))
                continue;
            var cells = line.Split('\t');
            if (cells.Length < 5) continue;
            string key = cells[0] + "\t" + cells[1] + "\t" + cells[2];
            rows[key] = new AuditRow { Class = cells[3].Trim(), Evidence = cells[4].Trim() };
        }
        return rows;
    }

    private sealed class CallSite
    {
        internal string Target;
        internal string Caller;
        internal string[] Consumers;
        internal string Verdict;
        internal string Evidence;
    }

    // The three functions whose results the patch changes are display-only: no
    // call site stores the value in a field, compares it, or hands it to a save
    // routine. This walks every call site and fails the run if the value reaches
    // anything other than string building and text output.
    private static readonly (string Type, string Method)[] TracedTargets =
    {
        ("SharedData", "FormatDynamicText"),
        ("MapController", "FormatDynamicText"),
        ("CommonFunc", "ConvertToChineseNumber"),
        ("SharedData", "Translate2Hanzi")
    };

    private static readonly string[] ForbiddenConsumerNames =
    {
        "Equals", "op_Equality", "op_Inequality", "CompareTo", "Add", "Insert", "set_Item",
        "SaveConfig", "SaveMapSnapshot", "Serialize", "WriteAllText", "WriteAllBytes", "AppendAllText",
        "set_PlayerPrefs", "SetInt", "SetString"
    };

    private static List<CallSite> CallSites(ModuleDefinition module)
    {
        var sites = new List<CallSite>();
        foreach (var pair in TracedTargets)
        {
            foreach (var type in CecilHelpers.AllTypes(module))
            {
                foreach (var method in type.Methods)
                {
                    if (!method.HasBody) continue;
                    var body = method.Body.Instructions;
                    for (int i = 0; i < body.Count; i++)
                    {
                        var ins = body[i];
                        if (ins.OpCode != OpCodes.Call && ins.OpCode != OpCodes.Callvirt) continue;
                        var target = ins.Operand as MethodReference;
                        if (target == null || target.Name != pair.Method) continue;
                        if (target.DeclaringType == null || target.DeclaringType.Name != pair.Type) continue;

                        var consumers = new List<string>();
                        var forbidden = new List<string>();
                        for (int j = i + 1; j < Math.Min(body.Count, i + 5); j++)
                        {
                            consumers.Add(Describe(body[j]));
                            if (!IsForbidden(body[j])) continue;
                            forbidden.Add(Describe(body[j]));
                        }
                        // When the value is parked in a local, follow that local
                        // inside the same method: the real consumer may be further
                        // down (a chat call or a Text assignment, not a field store).
                        int? local = i + 1 < body.Count ? LocalIndex(body[i + 1], read: false) : null;
                        if (local.HasValue)
                        {
                            var later = new List<string>();
                            for (int k = i + 2; k < body.Count; k++)
                            {
                                if (!LocalIndex(body[k], read: true).HasValue) continue;
                                if (LocalIndex(body[k], read: true) != local.Value) continue;
                                for (int m = k + 1; m < Math.Min(body.Count, k + 3); m++)
                                {
                                    string use = Describe(body[m]);
                                    if (later.Contains(use)) continue;
                                    later.Add(use);
                                    if (IsForbidden(body[m])) forbidden.Add(use + " (local use)");
                                }
                            }
                            if (later.Count > 0)
                                consumers.Add("local V" + local.Value + " -> " + string.Join(" | ", later.GetRange(0, Math.Min(3, later.Count))));
                        }
                        sites.Add(new CallSite
                        {
                            Target = pair.Type + "." + pair.Method,
                            Caller = (type.Name ?? "?") + "." + method.Name,
                            Consumers = consumers.ToArray(),
                            Verdict = forbidden.Count == 0 ? "표시 전용" : "저장·비교 의심",
                            Evidence = forbidden.Count == 0
                                ? "결과가 문자열 조립·Text 표시로만 흐름"
                                : "금지 소비: " + string.Join(",", forbidden)
                        });
                    }
                }
            }
        }
        return sites;
    }

    private static int? LocalIndex(Instruction ins, bool read)
    {
        string name = ins.OpCode.Name;
        string prefix = read ? "ldloc" : "stloc";
        if (!name.StartsWith(prefix, StringComparison.Ordinal)) return null;
        string tail = name.Substring(prefix.Length);
        if (tail.StartsWith(".", StringComparison.Ordinal) && tail.Length == 2 && char.IsDigit(tail[1]))
            return tail[1] - '0';
        if (ins.Operand is VariableDefinition variable) return variable.Index;
        return null;
    }

    // In-memory chat UI entries and the MapController fields that back them. They
    // are written while a chat line is being shown and read by MapController.Update
    // for drawing; no save routine touches them (CheckStorageScope enforces that).
    private static readonly Dictionary<string, string> DisplayStoreOwners = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        { "ChatInfo::text", "MapController" },
        { "ChatInfo::name", "MapController" },
        { "ChatInfo::message", "MapController" },
        { "ChatInfo::ev", "MapController" },
        { "ChatInfo::position", "MapController" },
        { "MapController::m_chat_content", "MapController" },
        { "MapController::m_chat_process", "MapController" },
        { "MapController::m_Chat_Icon", "MapController" }
    };

    private static bool IsForbidden(Instruction ins)
    {
        if (ins.OpCode == OpCodes.Stfld || ins.OpCode == OpCodes.Stsfld)
        {
            var stored = ins.Operand as FieldReference;
            if (stored != null && DisplayStoreOwners.ContainsKey(stored.DeclaringType?.Name + "::" + stored.Name))
                return false;
            return true;
        }
        if (ins.OpCode == OpCodes.Ceq) return true;
        var method = ins.Operand as MethodReference;
        return method != null && ForbiddenConsumerNames.Any(n => method.Name == n);
    }

    // Those UI fields must stay inside their controller (and its compiler-generated
    // nested types): a reference from a serializer or a save routine would mean
    // translated text reaches stored data.
    private static void CheckStorageScope(ModuleDefinition module, Report report)
    {
        var offenders = new HashSet<string>(StringComparer.Ordinal);
        foreach (var type in CecilHelpers.AllTypes(module))
        {
            foreach (var method in type.Methods)
            {
                if (!method.HasBody) continue;
                foreach (var ins in method.Body.Instructions)
                {
                    var field = ins.Operand as FieldReference;
                    if (field == null) continue;
                    string pair = field.DeclaringType?.Name + "::" + field.Name;
                    if (!DisplayStoreOwners.TryGetValue(pair, out string owner)) continue;
                    if (IsOwnedBy(type, owner)) continue;
                    offenders.Add(pair + " <- " + type.Name + "." + method.Name);
                }
            }
        }
        if (offenders.Count == 0)
            report.Pass($"storage scope: {DisplayStoreOwners.Count} chat UI fields are referenced only inside MapController and its nested types");
        else
            report.Fail("storage scope: chat UI field referenced outside its controller: " + string.Join(", ", offenders));
    }

    private static bool IsOwnedBy(TypeDefinition type, string owner)
    {
        var current = type;
        while (current != null)
        {
            if (current.Name == owner) return true;
            current = current.DeclaringType;
        }
        return false;
    }

    private static string Describe(Instruction ins)
    {
        if (ins.Operand is MethodReference method) return method.DeclaringType?.Name + "::" + method.Name;
        if (ins.Operand is FieldReference field) return ins.OpCode.Name + " " + field.DeclaringType?.Name + "::" + field.Name;
        if (ins.Operand is string text) return "ldstr \"" + Truncate(text) + "\"";
        return ins.OpCode.Name;
    }

    // FormatDynamicText reads a nickname list and other containers. The patch wraps
    // only the item load fed by m_NicknameList, so this pins the shape it relies on:
    // every List<string>.get_Item in the method must be that one, or nickname
    // translation would silently stop covering the slot the game actually shows.
    private static void CheckNicknameItemLoad(ModuleDefinition module, Report report)
    {
        var method = module.GetType("SharedData")?.Methods.FirstOrDefault(m => m.Name == "FormatDynamicText");
        if (method == null || !method.HasBody)
        {
            report.Fail("nickname item load: SharedData.FormatDynamicText not found");
            return;
        }
        var body = method.Body.Instructions;
        int listItems = 0, fromNicknameList = 0;
        for (int i = 0; i < body.Count; i++)
        {
            var ins = body[i];
            if (ins.OpCode != OpCodes.Call && ins.OpCode != OpCodes.Callvirt) continue;
            var called = ins.Operand as MethodReference;
            if (called == null || called.Name != "get_Item" || called.DeclaringType?.Name != "List`1") continue;
            listItems++;
            for (int j = i - 1, steps = 0; j >= 0 && steps < 6; j--, steps++)
            {
                var prev = body[j];
                if (prev.OpCode == OpCodes.Ldfld)
                {
                    if ((prev.Operand as FieldReference)?.Name == "m_NicknameList") fromNicknameList++;
                    break;
                }
                if (prev.OpCode == OpCodes.Ldflda || prev.OpCode == OpCodes.Call || prev.OpCode == OpCodes.Callvirt) break;
            }
        }
        if (listItems > 0 && listItems == fromNicknameList)
            report.Pass($"nickname item load: all {listItems} List<string> get_Item read m_NicknameList (gate target matches the game)");
        else
            report.Fail($"nickname item load: {fromNicknameList} of {listItems} List<string> get_Item read m_NicknameList; the gate skips the rest untranslated");
    }

    private static string RenderTrace(ModuleDefinition module)
    {
        var sb = new StringBuilder();
        sb.AppendLine("target\tcaller\tresult-consumer\tverdict\tevidence");
        foreach (var site in CallSites(module))
            sb.AppendLine(string.Join("\t", new[]
            {
                site.Target, site.Caller,
                Escape(string.Join(" | ", site.Consumers)),
                site.Verdict, Escape(site.Evidence)
            }));
        return sb.ToString();
    }

    private static void CheckCallFlows(ModuleDefinition module, Report report)
    {
        var sites = CallSites(module);
        foreach (var pair in TracedTargets)
        {
            var target = pair.Type + "." + pair.Method;
            var ofTarget = sites.Where(x => x.Target == target).ToList();
            if (ofTarget.Count == 0)
            {
                report.Fail($"call flow: no call site found for {target}");
                continue;
            }
            var bad = ofTarget.Where(x => x.Verdict != "표시 전용").ToList();
            if (bad.Count == 0)
                report.Pass($"call flow: {target} result reaches display only ({ofTarget.Count} site(s))");
            else
                report.Fail($"call flow: {target} result reaches storage or comparison at {string.Join(", ", bad.Select(x => x.Caller))}");
        }
    }

    // The one-character cells in the wugong hover print a data string for the
    // three distances (digits, short enough for the box) and 是/否 for "범위 피해
    // 증가". The plugin swaps only that cell's 是/否 for 유/무; this check pins the
    // call site so the swap cannot be applied to some other cell by accident.
    private static void CheckRangeCells(ModuleDefinition module, Report report)
    {
        var expected = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "Range/SelectDis/Num", "Row::Area" },
            { "Range/AtkDis/Num", "Row::Range" },
            { "Range/SpaceDis/Num", "Row::Space" },
            { "Range/AddDamage/Num", "I18N_False|I18N_True|Row::Decreaserate" },
        };
        var found = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var type in CecilHelpers.AllTypes(module))
        {
            foreach (var method in type.Methods)
            {
                if (!method.HasBody) continue;
                if (type.Name != "SkillHoverShowInfo" || method.Name != "SetHoverWugongItem") continue;
                var instructions = method.Body.Instructions;
                for (int i = 0; i < instructions.Count; i++)
                {
                    if (instructions[i].OpCode != OpCodes.Ldstr || !(instructions[i].Operand is string cell)) continue;
                    if (!expected.ContainsKey(cell)) continue;
                    var sources = new List<string>();
                    for (int j = i + 1; j < instructions.Count; j++)
                    {
                        var ins = instructions[j];
                        if (ins.OpCode == OpCodes.Ldstr && ins.Operand is string next
                            && next.StartsWith("Range/", StringComparison.Ordinal))
                            break;
                        if (ins.OpCode == OpCodes.Ldfld && ins.Operand is FieldReference field
                            && field.DeclaringType.Name == "Row")
                            sources.Add(field.DeclaringType.Name + "::" + field.Name);
                        if (ins.OpCode == OpCodes.Ldstr && ins.Operand is string literal
                            && literal.StartsWith("I18N_", StringComparison.Ordinal))
                            sources.Add(literal);
                        if (ins.OpCode == OpCodes.Callvirt && ins.Operand is MethodReference call
                            && call.Name == "set_text" && call.DeclaringType.Name == "Text")
                            break;
                    }
                    sources.Sort(StringComparer.Ordinal);
                    found[cell] = string.Join("|", sources);
                }
            }
        }
        foreach (var pair in expected)
        {
            if (!found.TryGetValue(pair.Key, out string actual))
                report.Fail($"range cell {pair.Key}: not found in SkillHoverShowInfo.SetHoverWugongItem");
            else if (actual != pair.Value)
                report.Fail($"range cell {pair.Key}: fed by {actual}, expected {pair.Value}");
            else
                report.Pass($"range cell {pair.Key}: fed by {actual}");
        }
    }

    // The trait scroll draws the first Han character of the trait name. Pin that
    // source so the glyph table's "one reading per first character" contract holds.
    private static void CheckTraitIconGlyphSource(ModuleDefinition module, Report report)
    {
        bool nameLoad = false, charAt = false, textSet = false;
        foreach (var type in CecilHelpers.AllTypes(module))
        {
            if (type.Name != "TraitIconController") continue;
            foreach (var method in type.Methods)
            {
                if (!method.HasBody || method.Name != "InitTraitIcon") continue;
                var instructions = method.Body.Instructions;
                for (int i = 0; i < instructions.Count; i++)
                {
                    var ins = instructions[i];
                    if (ins.OpCode == OpCodes.Ldfld && ins.Operand is FieldReference field
                        && field.Name == "name" && field.DeclaringType.Name == "Row")
                        nameLoad = true;
                    if ((ins.OpCode == OpCodes.Call || ins.OpCode == OpCodes.Callvirt)
                        && ins.Operand is MethodReference call && call.Name == "get_Chars")
                        charAt = true;
                    if (ins.OpCode == OpCodes.Ldstr && ins.Operand is string path && path == "Text")
                        textSet = true;
                }
            }
        }
        if (nameLoad && charAt && textSet)
            report.Pass("trait icon: b06 row name first character is written to the Text child (glyph table applies)");
        else
            report.Fail($"trait icon: source pattern incomplete (name load {nameLoad}, get_Chars {charAt}, Text child {textSet})");
    }

    // Scene-baked literals: the audit table is the record of what was extracted, which
    // of those strings the game actually shows and which are replaced at run time.
    // Every shown or uncertain row must be in the TSV with exactly the documented
    // value, and every row marked as a placeholder must stay out of it.
    private static void CheckSceneTextAudit(TsvData tsv, string docsDir, Report report)
    {
        string path = Path.Combine(docsDir ?? ".", "scene-text-audit.tsv");
        if (!File.Exists(path))
        {
            report.Fail($"scene text audit: {path} missing");
            return;
        }
        var lines = File.ReadAllLines(path, Encoding.UTF8);
        if (lines.Length == 0)
        {
            report.Fail("scene text audit: empty file");
            return;
        }
        string header = lines[0];
        if (header != "scene_text\tclasses\toccurrences\tsample_path\tverdict\tevidence\taction\ttranslation")
        {
            report.Fail($"scene text audit: unexpected header \"{header}\"");
            return;
        }
        int shown = 0, placeholders = 0, uncertain = 0, bad = 0;
        var byText = new Dictionary<string, string[]>(StringComparer.Ordinal);
        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i];
            if (line.Length == 0) continue;
            string[] cells = line.Split('\t');
            if (cells.Length != 8)
            {
                report.Fail($"scene text audit line {i + 1}: {cells.Length} fields, expected 8");
                bad++;
                continue;
            }
            string text = cells[0], verdict = cells[4], action = cells[6], translation = cells[7];
            byText[text] = cells;
            if (verdict == "덮임") placeholders++;
            else if (verdict == "표시") shown++;
            else if (verdict == "불확실") uncertain++;
            else
            {
                report.Fail($"scene text audit line {i + 1}: unknown verdict {verdict}");
                bad++;
                continue;
            }
            if (verdict == "덮임")
            {
                if (action != "번역안함")
                {
                    report.Fail($"scene text audit: placeholder \"{Truncate(text)}\" is marked {action}");
                    bad++;
                }
                continue;
            }
            if (action == "번역안함")
            {
                report.Fail($"scene text audit: shown text \"{Truncate(text)}\" is not translated");
                bad++;
                continue;
            }
            if (!tsv.Values.TryGetValue(text, out string actual))
            {
                report.Fail($"scene text audit: \"{Truncate(text)}\" has no TSV row");
                bad++;
            }
            else if (actual != translation)
            {
                report.Fail($"scene text audit: \"{Truncate(text)}\" documents \"{Truncate(translation)}\" but the TSV has \"{Truncate(actual)}\"");
                bad++;
            }
        }
        if (!byText.TryGetValue("烧烤", out string[] campfire))
            report.Fail("scene text audit: campfire button 烧烤 missing");
        else if (campfire[7] != "굽기")
            report.Fail($"scene text audit: campfire button maps to \"{campfire[7]}\", expected 굽기");
        else if (!tsv.Values.TryGetValue("烧烤", out string campfireValue) || campfireValue != "굽기")
            report.Fail($"scene text audit: 烧烤 is not 굽기 in the TSV");
        else
            report.Pass("scene text audit: campfire button 烧烤 -> 굽기 is translated");

        if (byText.TryGetValue("已使用", out string[] stamp))
        {
            bool tmp = stamp[1].IndexOf("TextMeshProUGUI", StringComparison.Ordinal) >= 0;
            bool image = stamp[5].IndexOf("이미지", StringComparison.Ordinal) >= 0
                || stamp[5].IndexOf("Image", StringComparison.Ordinal) >= 0;
            if (tmp && image)
                report.Pass("scene text audit: 已使用 documents the image stamp (LangSelect sprite) and the inactive TMP child it switches to");
            else if (!tmp)
                report.Fail($"scene text audit: 已使用 class is \"{stamp[1]}\", expected TextMeshProUGUI");
            else
                report.Fail("scene text audit: 已使用 evidence does not say the stamp is shown as an image");
        }
        else
        {
            report.Fail("scene text audit: 已使用 missing");
        }
        if (bad == 0)
            report.Pass($"scene text audit: {lines.Length - 1} scene literals = {shown} displayed + {placeholders} placeholders + {uncertain} uncertain, all TSV rows agree");
    }

    // The trait nine-grid shows one Han character per trait, so each glyph needs one
    // Korean syllable reading -- never a word (无 -> 없음 would clip in the box).
    private static void CheckTraitGlyphTable(TsvData tsv, string docsDir, Report report)
    {
        string path = Path.Combine(docsDir ?? ".", "trait-glyph-map.tsv");
        if (!File.Exists(path))
        {
            report.Fail($"trait glyph table: {path} missing");
            return;
        }
        var lines = File.ReadAllLines(path, Encoding.UTF8);
        if (lines.Length == 0 || lines[0] != "glyph\treading\tbasis\ttrait_rows\tsample_trait_zh\tsample_trait_ko\tcandidates")
        {
            report.Fail("trait glyph table: unexpected header");
            return;
        }
        var glyphs = new HashSet<char>();
        var readings = new Dictionary<char, char>();
        int bad = 0, mapped = 0;
        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i];
            if (line.Length == 0) continue;
            string[] cells = line.Split('\t');
            if (cells.Length != 7)
            {
                report.Fail($"trait glyph table line {i + 1}: {cells.Length} fields, expected 7");
                bad++;
                continue;
            }
            if (cells[0].Length != 1)
            {
                report.Fail($"trait glyph table line {i + 1}: glyph \"{cells[0]}\" is not one character");
                bad++;
                continue;
            }
            char glyph = cells[0][0];
            if (cells[1].Length != 1 || cells[1][0] < '\uAC00' || cells[1][0] > '\uD7A3')
            {
                report.Fail($"trait glyph table line {i + 1}: reading \"{cells[1]}\" for {glyph} is not one Hangul syllable");
                bad++;
                continue;
            }
            if (!glyphs.Add(glyph))
            {
                report.Fail($"trait glyph table: {glyph} listed twice");
                bad++;
                continue;
            }
            readings[glyph] = cells[1][0];
            mapped++;
            string sampleZh = cells[4], sampleKo = cells[5];
            string sampleValue = null;
            if (sampleZh.Length > 0 && sampleZh[0] != glyph)
            {
                report.Fail($"trait glyph table: sample trait \"{sampleZh}\" does not start with {glyph}");
                bad++;
            }
            if (sampleKo.Length > 0 && !tsv.Values.TryGetValue(sampleZh, out sampleValue))
            {
                report.Fail($"trait glyph table: sample trait \"{sampleZh}\" has no TSV row");
                bad++;
            }
            else if (sampleKo.Length > 0 && sampleValue != sampleKo)
            {
                report.Fail($"trait glyph table: sample trait \"{sampleZh}\" documents \"{sampleKo}\" but the TSV has \"{sampleValue}\"");
                bad++;
            }
        }
        var expected = new Dictionary<char, char>
        {
            { '鹰', '응' }, { '内', '내' }, { '左', '좌' }, { '眉', '미' }, { '通', '통' },
            { '无', '무' }, { '一', '일' }, { '好', '호' }, { '北', '북' }, { '口', '구' },
        };
        foreach (var pair in expected)
        {
            if (!readings.TryGetValue(pair.Key, out char actual))
                report.Fail($"trait glyph table: {pair.Key} missing");
            else if (actual != pair.Value)
                report.Fail($"trait glyph table: {pair.Key} reads {actual}, expected {pair.Value}");
        }
        if (bad == 0)
            report.Pass($"trait glyph table: {mapped} glyphs, one Hangul reading each, samples match the TSV");
    }

    // The shop entry label was seen overlapped only under the capture harness. Make
    // sure the patch cannot be the cause: it must not touch any transform, rect,
    // anchor or scale member, only text, font and activation data.
    //
    // Accessors count: in IL a property write is set_position / set_sizeDelta, and
    // an earlier version of this check only compared the bare member names, so it
    // stayed silent about them and could not support a "no layout impact" claim.
    private static readonly HashSet<string> LayoutMemberNames = new HashSet<string>(StringComparer.Ordinal)
    {
        "position", "localPosition", "sizeDelta", "anchoredPosition", "anchoredPosition3D",
        "anchorMin", "anchorMax", "offsetMin", "offsetMax", "pivot", "localScale",
        "rect", "rectTransform", "SetParent", "SetSiblingIndex", "SetAsFirstSibling",
        "SetAsLastSibling", "ForceUpdateRectTransforms", "SetSizeWithCurrentAnchors",
        "SetPositionAndRotation", "Translate", "RotateAround"
    };

    // The used-stamp hook is the one place that moves a label on purpose: the stamp
    // object and its text child are moved into the free strip of the trait card (the
    // prefab fractions the plugin's StampNodes constants document). Every other
    // method must keep out of layout members, so hits are classified by owner: the
    // stamp hook may only touch the members listed here.
    private static readonly HashSet<string> StampLayoutOwners = new HashSet<string>(StringComparer.Ordinal)
    {
        "Patch_LangSelect_Start", "StampNodes"
    };

    private static readonly HashSet<string> StampLayoutAllowed = new HashSet<string>(StringComparer.Ordinal)
    {
        "anchorMin", "anchorMax", "anchoredPosition", "sizeDelta", "pivot",   // written
        "rect",                    // read: the card height sizes the stamp font only
        "RectTransform (cast)",    // the two RectTransform lookups the placement needs
        "GetComponent<RectTransform>"
    };

    private static string LayoutMemberName(Instruction instruction)
    {
        // Mono.Cecil's TypeReference derives from MemberReference, so a RectTransform
        // cast operand is matched by the MemberReference branch below before it ever
        // reaches its own test: that test never ran and the cast was invisible to this
        // audit. The cast is checked first for that reason.
        if (instruction.Operand is TypeReference typeRef && typeRef.Name == "RectTransform")
            return "RectTransform (cast)";
        if (instruction.Operand is GenericInstanceMethod generic
            && generic.ElementMethod.Name == "GetComponent"
            && generic.GenericArguments.Any(a => a.Name == "RectTransform"))
            return "GetComponent<RectTransform>";
        if (instruction.Operand is MemberReference member)
        {
            string name = member.Name;
            if (name.StartsWith("get_", StringComparison.Ordinal) || name.StartsWith("set_", StringComparison.Ordinal))
                name = name.Substring(4);
            return LayoutMemberNames.Contains(name) ? member.Name : null;
        }
        return null;
    }

    private static bool IsStampPlacement(TypeDefinition owner, string memberName)
    {
        if (owner == null || !StampLayoutOwners.Contains(owner.Name)) return false;
        string name = memberName ?? "";
        if (name.StartsWith("get_", StringComparison.Ordinal) || name.StartsWith("set_", StringComparison.Ordinal))
            name = name.Substring(4);
        return StampLayoutAllowed.Contains(name) || StampLayoutAllowed.Contains(memberName);
    }

    private static void CheckNoLayoutWrites(string pluginPath, Report report)
    {
        if (string.IsNullOrEmpty(pluginPath))
        {
            report.Note("layout check: skipped (--plugin not given)");
            return;
        }
        if (!File.Exists(pluginPath))
        {
            report.Fail($"layout check: {pluginPath} missing");
            return;
        }
        int hits = 0, placement = 0;
        var found = new List<string>();
        var placementMembers = new HashSet<string>(StringComparer.Ordinal);
        var module = AssemblyDefinition.ReadAssembly(pluginPath).MainModule;
        foreach (var type in CecilHelpers.AllTypes(module))
        {
            foreach (var method in type.Methods)
            {
                if (!method.HasBody) continue;
                foreach (var instruction in method.Body.Instructions)
                {
                    string name = LayoutMemberName(instruction);
                    if (name == null) continue;
                    if (IsStampPlacement(type, name))
                    {
                        placement++;
                        placementMembers.Add(name);
                        continue;
                    }
                    hits++;
                    if (found.Count < 6) found.Add($"{type.Name}.{method.Name}: {name}");
                }
            }
        }
        if (placement == 0)
            report.Fail("layout: the used-stamp placement is missing from the plugin (no card-anchor write), so the stamp stays on the glyph");
        else
            report.Pass($"layout: used-stamp placement touches {placementMembers.Count} documented member(s) ({string.Join(", ", placementMembers.OrderBy(n => n, StringComparer.Ordinal))})");
        if (hits == 0)
            report.Pass("layout: no layout member, accessors (get_/set_) included, outside the used-stamp placement, so no other label can be moved or resized");
        else
            report.Fail($"layout: {hits} undocumented layout member reference(s): {string.Join("; ", found)}");
    }

    private static void CheckAuditCoverage(List<InventoryEntry> entries, TsvData tsv,
        Dictionary<string, AuditRow> audit, HashSet<string> mappedLiterals, Report report)
    {
        int translated = 0;
        int notShown = 0;
        int unverified = 0;
        int left = 0;
        var problems = new List<string>();

        foreach (var entry in entries)
        {
            if (!audit.TryGetValue(entry.Key, out var row))
            {
                left++;
                problems.Add($"unclassified: {entry.Type}.{entry.Method} \"{Truncate(entry.Literal)}\"");
                continue;
            }
            switch (row.Class)
            {
                case "번역됨":
                    translated++;
                    if (!tsv.Keys.Contains(entry.Literal) && !mappedLiterals.Contains(entry.Literal))
                        problems.Add($"marked translated without a translation path: {entry.Type}.{entry.Method} \"{Truncate(entry.Literal)}\"");
                    break;
                case "화면에 안 나옴":
                    notShown++;
                    if (string.IsNullOrEmpty(row.Evidence))
                        problems.Add($"no evidence: {entry.Type}.{entry.Method} \"{Truncate(entry.Literal)}\"");
                    break;
                case "미확인":
                    unverified++;
                    break;
                case "남음":
                    left++;
                    problems.Add($"left untranslated: {entry.Type}.{entry.Method} \"{Truncate(entry.Literal)}\"");
                    break;
                default:
                    problems.Add($"unknown class '{row.Class}': {entry.Type}.{entry.Method} \"{Truncate(entry.Literal)}\"");
                    break;
            }
        }

        report.Note($"audit: {entries.Count} Chinese literals = 번역됨 {translated} + 화면에 안 나옴 {notShown} + 미확인 {unverified} + 남음 {left}");
        if (left != 0)
            report.Fail($"audit: {left} Chinese literals are not handled");
        else
            report.Pass("audit: 0 Chinese literals left unhandled (남음=0)");
        if (unverified != 0)
            report.Note($"audit: {unverified} literals are marked 미확인 (cannot be proven non-display)");
        foreach (var problem in problems.Take(40))
            report.Fail("audit: " + problem);
    }

    private static int CountOf(string haystack, string needle)
    {
        if (string.IsNullOrEmpty(haystack) || string.IsNullOrEmpty(needle)) return 0;
        int count = 0;
        int index = 0;
        while ((index = haystack.IndexOf(needle, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += needle.Length;
        }
        return count;
    }

    private static string Escape(string s)
    {
        return s.Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");
    }

    private static string Truncate(string s)
    {
        if (string.IsNullOrEmpty(s)) return "(empty)";
        s = s.Replace("\n", "\\n");
        return s.Length <= 40 ? s : s.Substring(0, 40) + "…";
    }
}
