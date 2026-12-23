# TrackMyClicks build and testing

## Current local development checkpoint — November 10, 2026

The local dev/20261110 branch integrates preserved tray/tab source baseline 36ebdde with public documentation main a325025 (merged PR #7). It is not published and is not a release. Owner P13 / D-017 permits host-only work; only the owner may run the native acceptance kit. No agent GUI/input-hook run is authorized here.

Current behavior: passive tray-first startup, explicit dashboard opening, aggregate-only local counters, default-off notices for new profiles, compact tabs and virtualized reward history. Native input/tray/focus, final geometry/DPI and visible/paused CPU acceptance remain open in #5/#4/#2. Sharing #3 is still planned. Current source identity is the local Git branch/commit; canonical dirty work remains preserved.

Reading route: [Architecture](ARCHITECTURE.md), [Interfaces](INTERFACES.md), [Build](BUILD.md), [Status](PROJECT_STATUS.md), [Recovery](RECOVERY.md). Host test/build results are recorded with the P13 local commits and report. Historical statements below do not authorize execution or override this current checkpoint.

The permitted host suites are Tests, Tests.Migrations and Tests.Expansion. Set TRACKMYCLICKS_DATA_DIR to a unique disposable profile if the owner deliberately launches the app; never target the normal profile. Tests.Visual, Tests.Background and Tests.Performance remain prohibited to the agent under P13, even when an old recipe says hidden.

<details>
<summary>Preserved tray/source checkpoint (historical instructions)</summary>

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

</details>

<details>
<summary>Preserved published main documentation checkpoint (a325025)</summary>

# Build and testing

[Status](PROJECT_STATUS.md) · [Requirements](ARCHITECTURE.md#10-quality-requirements) · [Interfaces](INTERFACES.md) · [Recovery](RECOVERY.md) · [Security](../SECURITY.md) · [Release](RELEASING.md).

Development is active. Every pull request builds the app and runs the Core checks in CI. The accepted November 2 Core recovery result below applies to the earlier baseline `60e0a751`. Tests.Background and the performance, tab and tray changes are in [pull request 14](https://github.com/Limited-Underground/TrackMyClicks/pull/14). Run the desktop and hook suites only on a test machine with a throwaway profile. [Current status](PROJECT_STATUS.md)

## Declared prerequisites

Use Windows 11 x64 and a declared .NET10 SDK. Core/test projects require the .NET reference pack and Windows-supplied winsqlite3.dll; App/WPF projects additionally require the Windows Desktop targeting/runtime packs. No third-party NuGet package or database server is declared. Restore may contact configured sources unless explicitly cleared; application runtime network behavior is separate.

The accepted same-host Core run pinned SDK 10.0.303 with rollForward disabled, installed Microsoft.NETCore.App.Ref 10.0.11, fresh CLI/NuGet/TEMP directories and cleared feeds/fallbacks. Host inventory was 10.0.14; actual executed CLR was not separately traced. Source repository has no global.json or lock file. Do not infer a complete SDK archive, new-machine proof or historical package equality from these installed-host inputs.

## Core-only tests and accepted result

These public executables create generated disposable files beneath their own output directories and do not reference the App project. A future separately granted run can use:

~~~powershell
dotnet run --project Tests/TrackMyClicks.Tests.csproj -c Release
dotnet run --project Tests.Migrations/TrackMyClicks.Migrations.Tests.csproj -c Release
dotnet run --project Tests.Expansion/TrackMyClicks.ExpansionTests.csproj -c Release
~~~

November 2 accepted evidence:15 aggregate, 19 migration and 46 expansion assertions, plus 26 checks in an external Core-only restore executor; four Release build invocations, zero compiler warnings/errors. The external executor is not in this public source set. [Recovery](RECOVERY.md) describes its identity, supply gap, schema 0 backup-to-second-fixture and closed schema 1 JSON restoration. Only that generated-data scope is demonstrated.

The first diagnostic `dotnet --info` failed while querying the Windows Service Control Manager. The retained continuation used `dotnet --version`, `MSBuildEnableWorkloadResolver=false` and `DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=true` for Core-only builds; it did not elevate, modify services or install/update workloads. The first build's nonfatal PATH/workload-verification messages remain in the evidence.

## Desktop and hook suites — separate authorization

The following historical recipes can build or run WPF/native-hook code. They were not executed by the Core-only recovery or this documentation task:

~~~powershell
dotnet build App/TrackMyClicks.csproj -c Debug
dotnet build App/TrackMyClicks.csproj -c Release
dotnet run --project Tests.V03Buffer/TrackMyClicks.V03Buffer.csproj -c Release
dotnet run --project Tests.Visual/TrackMyClicks.VisualTests.csproj -c Release
dotnet run --project Tests.Performance/TrackMyClicks.PerformanceTests.csproj -c Release
~~~

A future authorized desktop run needs an unlocked interactive test session, an explicit disposable profile, declared screenshot/output locations and no conflicting tracker instance. These suites may install real hooks and show windows even if a harness offers hidden operation. They do not establish human/native acceptance or a CPU-budget pass.

Tests.V03Integration needs the actual preserved V0.2 Core DLL as an additional private fixture; it is not distributed here. Its first argument is a fixture root containing `output/TrackMyClicks-v0.2-win-x64/TrackMyClicks.Core.dll`. This dependency is unnecessary for the accepted public Core/migration/expansion suites. Never substitute the owner's activity data.

## Historical launch and packaging recipes

The apphost expects an app-relative runtime. When separately authorized to use the installed runtime, the development route is the built DLL with a new disposable profile:

~~~powershell
$env:TRACKMYCLICKS_DATA_DIR = Join-Path $PWD 'artifacts/dev-profile'
dotnet App/bin/Debug/net10.0-windows/TrackMyClicks.dll
Remove-Item Env:TRACKMYCLICKS_DATA_DIR
~~~

The explicit `--capture=PATH` diagnostic exports this app's UI. Choose a `.png` file outside the activity profile. If the file already exists, the app saves a new PNG beside it and shows the saved path on the dashboard. Add `--overwrite-capture` to explicitly replace the selected PNG after encoding succeeds. Normal tracking does not take screenshots. Never launch a test against the normal local profile.

A future portable x64 candidate can use `dotnet publish App/TrackMyClicks.csproj -c Release -r win-x64 --self-contained true -o artifacts/win-x64`. Matching runtime packs must be available. Historical evaluation ZIPs instead used framework-dependent publishing plus complete matching host/shared runtime distributions after pack access failed. Preserve exact runtime LICENSE.txt/ThirdPartyNotices.txt and project LICENSE/NOTICE/THIRD-PARTY-NOTICES.md; do not copy arbitrary SDK versions. Verify a fresh extraction and follow [Release](RELEASING.md). No publication or installer is authorized here.

</details>
