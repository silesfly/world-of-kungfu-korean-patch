using System.Runtime.CompilerServices;

// The robustness fixtures in tools/HookFixtures must drive the same
// HookGuard/Diagnostics code the plugin ships, so they are granted access to the
// plugin's internals. Nothing public is exposed and no shipping artefact
// references the fixture assembly.
[assembly: InternalsVisibleTo("WorldOfKungfuKoreanPatch.HookFixtures")]
