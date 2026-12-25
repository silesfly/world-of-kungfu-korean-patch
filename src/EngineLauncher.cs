using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using BepInEx.Logging;

namespace HyupPatch
{
    // Shared between game patches: starts the common installer/updater engine
    // that lives in <game root>\HyupPatch\hyup-patcher.exe once, in the
    // background, and never waits for it. A missing executable is a no-op and
    // any startup failure logs one line without affecting the patch itself.
    internal static class EngineLauncher
    {
        internal const string EngineDirectoryName = "HyupPatch";
        internal const string EngineExecutableName = "hyup-patcher.exe";

        internal static string EnginePath(string gameRoot)
        {
            if (string.IsNullOrEmpty(gameRoot)) return null;
            return Path.Combine(gameRoot, EngineDirectoryName, EngineExecutableName);
        }

        internal static string BuildArguments(string gameRoot)
        {
            return "-mode auto -quiet -game-dir " + QuoteArgument(gameRoot ?? string.Empty);
        }

        // Windows command-line quoting (CommandLineToArgvW rules): backslashes
        // that precede a quote are doubled, and a trailing backslash is doubled
        // before the closing quote so a root such as C:\Games\TWOKF\ cannot escape it.
        internal static string QuoteArgument(string value)
        {
            if (value == null) value = string.Empty;
            var sb = new StringBuilder(value.Length + 4);
            sb.Append('"');
            int backslashes = 0;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c == '\\')
                {
                    backslashes++;
                    continue;
                }
                if (c == '"')
                {
                    sb.Append('\\', backslashes * 2 + 1);
                    backslashes = 0;
                    sb.Append('"');
                    continue;
                }
                if (backslashes > 0)
                {
                    sb.Append('\\', backslashes);
                    backslashes = 0;
                }
                sb.Append(c);
            }
            if (backslashes > 0)
                sb.Append('\\', backslashes * 2);
            sb.Append('"');
            return sb.ToString();
        }

        internal static ProcessStartInfo CreateStartInfo(string executablePath, string arguments)
        {
            return new ProcessStartInfo
            {
                FileName = executablePath,
                Arguments = arguments,
                UseShellExecute = false,
                CreateNoWindow = true
            };
        }

        // A power loss can interrupt the two renames during engine replacement.
        internal static bool EnsureEngine(string executablePath)
        {
            if (string.IsNullOrEmpty(executablePath)) return false;
            if (File.Exists(executablePath)) return true;
            string previous = Path.ChangeExtension(executablePath, ".old.exe");
            if (!File.Exists(previous)) return false;
            File.Move(previous, executablePath);
            return true;
        }

        internal static bool Launch(string gameRoot, ManualLogSource log)
        {
            try
            {
                string executablePath = EnginePath(gameRoot);
                if (!EnsureEngine(executablePath))
                    return false;
                string arguments = BuildArguments(gameRoot);
                var thread = new Thread(() => Start(executablePath, arguments, log))
                {
                    IsBackground = true,
                    Name = "HyupPatch engine launcher"
                };
                thread.Start();
                return true;
            }
            catch (Exception ex)
            {
                LogFailure(log, ex);
                return false;
            }
        }

        private static void Start(string executablePath, string arguments, ManualLogSource log)
        {
            try
            {
                var startInfo = CreateStartInfo(executablePath, arguments);
                using (Process.Start(startInfo))
                {
                    // Do not wait for the engine; it outlives this plugin call.
                }
            }
            catch (Exception ex)
            {
                LogFailure(log, ex);
            }
        }

        private static void LogFailure(ManualLogSource log, Exception ex)
        {
            try
            {
                log?.LogWarning($"HyupPatch launcher failed: {ex.GetType().Name}: {ex.Message}");
            }
            catch
            {
                // Logging must never affect the patch either.
            }
        }
    }
}
