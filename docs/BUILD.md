# Build and validate

Use Windows 11 x64 with the .NET 10 SDK, including its Windows Desktop targeting pack. No proprietary SDK, external NuGet package or database server is required. Build restore can contact the SDK's configured package sources; the running application has no network functionality.

From the repository root in PowerShell:

```powershell
dotnet build App/TrackMyClicks.csproj -c Debug
dotnet build App/TrackMyClicks.csproj -c Release
dotnet run --project Tests/TrackMyClicks.Tests.csproj -c Release
dotnet run --project Tests.Migrations/TrackMyClicks.Migrations.Tests.csproj -c Release
dotnet run --project Tests.Expansion/TrackMyClicks.ExpansionTests.csproj -c Release
```

Run desktop suites only in an unlocked interactive test session, after closing other TrackMyClicks instances:

```powershell
dotnet run --project Tests.V03Buffer/TrackMyClicks.V03Buffer.csproj -c Release
dotnet run --project Tests.Background/TrackMyClicks.BackgroundTests.csproj -c Release
dotnet run --project Tests.Visual/TrackMyClicks.VisualTests.csproj -c Release -- artifacts/layout/run1 --interactive-layout
dotnet run --project Tests.Performance/TrackMyClicks.PerformanceTests.csproj -c Release
```

These suites create disposable profiles/output. Inspect their arguments and default output paths before use. They briefly install input hooks. Tests.Background and the default performance run never show, activate or resize a window. The explicitly opted-in visual/visible diagnostics show and may resize their own windows; run them only when that interaction is intended. They do not represent human acceptance or a CPU-budget pass.

For passive CPU measurement, use a unique output directory, warmup and measured duration:

```powershell
dotnet run --project Tests.Performance/TrackMyClicks.PerformanceTests.csproj -c Release -- artifacts/performance/run1 --seconds=12 --warmup=10
```

The matrix reports process CPU as a percentage of one logical core, thread CPU, working set, allocations, dispatcher work, SQLite statements/commits, callback-count/rate accuracy and dispatcher heartbeat latency. It uses disposable profiles and existing input callback delegates for its controlled workload; this is not human or native input acceptance. Keep the desktop undisturbed and require at least 95% active samples for foreground comparisons. Discard contaminated intervals rather than comparing foreground with background. No continuous Rendering event observer is attached. Sampling traces can add overhead and include blocked time; use untraced process CPU for numerical comparisons.

The default matrix contains hidden idle, hidden callback input and hidden paused callback input. `--interactive-visible` explicitly opts into window activation. Only with that flag, `--foreground-only` selects visible phases, `--isolate` adds timer/hook/content isolation, and `--probe` compares foreground, timer/hooks stopped and detached content. `--hidden-only` remains available for hidden phases. Never run visible diagnostics while someone is using the desktop. Isolation is diagnostic only and runs in disposable processes. A `TrackMyClicksAppProject` MSBuild property can point the same harness to a preserved source baseline; retain source and assembly hashes for both runs. Instrumentation is not included in the application and adds no application dependency.

Tests.V03Integration additionally requires the preserved V0.2 Core binary for its authentic upgrade fixture. It is intentionally not distributed with this source. Its first argument is a fixture root containing output/TrackMyClicks-v0.2-win-x64/TrackMyClicks.Core.dll; without it the authentic-binary upgrade test cannot run. The core regression, migration and expansion suites do not require this private artifact.

The App project expects an app-local runtime when launched by its executable. For development with the installed runtime, launch the built assembly:

```powershell
$env:TRACKMYCLICKS_DATA_DIR = Join-Path $PWD 'artifacts/dev-profile'
dotnet App/bin/Debug/net10.0-windows/TrackMyClicks.dll
Remove-Item Env:TRACKMYCLICKS_DATA_DIR
```

TRACKMYCLICKS_DATA_DIR overrides the normal local profile directory. Always set a disposable directory while testing. Do not launch another version against the owner's profile. The candidate starts hidden in the tray; use its Open dashboard command to display it. Duplicate instances exit quietly. Startup failures exit with code 1 and a stderr message rather than a modal dialog; runtime tracking failures stop input observation and expose a stopped state through the tray/dashboard. The optional --capture=PATH switch saves only the application's own UI on explicit request; normal tracking does not capture screenshots.

For a portable x64 candidate with bundled runtime:

```powershell
dotnet publish App/TrackMyClicks.csproj -c Release -r win-x64 --self-contained true -o artifacts/win-x64
```

This requires matching runtime packs at restore. If unavailable, use framework-dependent publish with a complete matching Microsoft runtime distribution in host/ and shared/, retaining its LICENSE.txt and ThirdPartyNotices.txt; verify app-local discovery on a clean extraction. Do not silently copy arbitrary SDK/runtime versions. Include project LICENSE, NOTICE and THIRD-PARTY-NOTICES.md in every distribution. Follow RELEASING.md before sharing a binary.
