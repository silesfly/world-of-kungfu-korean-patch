// RuntimeChecks entry point. Applies the built plugin to the real game assembly
// inside a plain .NET process and checks the observable behaviour. No game
// window, no GPU, no Mono.Cecil in this process (see RuntimeChecks.cs).

using System;
using System.Collections.Generic;
using System.IO;

internal static class Program
{
    private static int Main(string[] args)
    {
        var options = ParseOptions(args);
        string refsDir = options.GetValueOrDefault("refs");
        string gamePath = options.GetValueOrDefault("game");
        string pluginPath = options.GetValueOrDefault("plugin");
        string fixturePath = options.GetValueOrDefault("fixture");
        string glyphPath = options.GetValueOrDefault("glyphs");

        if (refsDir == null || gamePath == null || pluginPath == null || fixturePath == null
            || !Directory.Exists(refsDir) || !File.Exists(gamePath) || !File.Exists(pluginPath)
            || !File.Exists(fixturePath))
            return Usage();

        return RuntimeChecks.Run(refsDir, gamePath, pluginPath, fixturePath, glyphPath);
    }

    private static int Usage()
    {
        Console.Error.WriteLine("usage: RuntimeChecks --refs <game+deps dir> --game <Assembly-CSharp.dll>");
        Console.Error.WriteLine("                    --plugin <WorldOfKungfuKoreanPatch.dll>");
        Console.Error.WriteLine("                    --fixture <WorldOfKungfuKoreanPatch.HookFixtures.dll>");
        Console.Error.WriteLine("                    [--glyphs <docs/trait-glyph-map.tsv>]");
        Console.Error.WriteLine("the first four arguments are required: the hook robustness checks run against the fixture assembly.");
        Console.Error.WriteLine("--glyphs adds the cross-check of the trait glyph table against the built plugin.");
        return 2;
    }

    private static Dictionary<string, string> ParseOptions(string[] args)
    {
        var options = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int i = 0; i < args.Length; i++)
        {
            if (!args[i].StartsWith("--", StringComparison.Ordinal)) continue;
            string name = args[i].Substring(2);
            if (i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
                options[name] = args[++i];
            else
                options[name] = "";
        }
        return options;
    }
}
