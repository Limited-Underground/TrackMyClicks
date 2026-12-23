# TrackMyClicks current handoff

## Current local development checkpoint — November 10, 2026

The local dev/20261110 branch integrates preserved tray/tab source baseline 36ebdde with public documentation main a325025 (merged PR #7). It is published as [pull request 14](https://github.com/Limited-Underground/TrackMyClicks/pull/14) (December 1, 2026) and is not a release. Owner P13 / D-017 permits host-only work; only the owner may run the native acceptance kit. No agent GUI/input-hook run is authorized here.

Current behavior: passive tray-first startup, explicit dashboard opening, aggregate-only local counters, default-off notices for new profiles, compact tabs and virtualized reward history. Native input/tray/focus, final geometry/DPI and visible/paused CPU acceptance remain open in #5/#4/#2. Sharing #3 is still planned. Current source identity is the local Git branch/commit; canonical dirty work remains preserved.

P13 adds a pure initial-window sizing policy: it bounds initial geometry to the available primary work area, retains configured geometry if display metrics are unavailable, and leaves input/privacy/persistence behavior unchanged. The original 80 host checks passed before the increment; eight new sizing checks make 88 (23 Core + 19 migration + 46 expansion), all passing. Debug and Release build with zero warnings/errors. These numeric DIP checks do not establish native geometry, multi-monitor or OS-DPI acceptance. TMC-0002 remains PARTIALLY IMPROVED for its prior hidden work; no foreground correction or CPU-budget pass is claimed.

Reading route: [Architecture](ARCHITECTURE.md), [Interfaces](INTERFACES.md), [Build](BUILD.md), [Status](PROJECT_STATUS.md), [Recovery](RECOVERY.md). Host test/build results are recorded with the P13 local commits and report. Historical statements below do not authorize execution or override this current checkpoint.

<details>
<summary>Preserved tray/source checkpoint (historical instructions)</summary>

# TrackMyClicks current handoff

<!-- portfolio-reconciliation-current:begin -->
## Current state and next existing task

Verified status reconciliation: 2026-11-04T19:05:51.131Z. Coordinator owns this local documentation edit; no implementation or publication.

- **Implemented / accepted evidence:** Aggregate tracker/rewards and local passive-tray/navigation/performance slices exist. Core-only declared-input recovery passed four Release builds/106 checks and synthetic schema backup/reopen.
- **Source:** Public main 60e0a7512033f3ce3af0d52e2545c46c409f8374; canonical fix/nonintrusive-tray with preserved local overlay; docs PR #7 at c145440c remains draft.
- **Integration:** Reviewed 13-file documentation draft is published; local tray/performance source is not. No current public binary release verified.
- **Task / execution:** [Project #17](https://github.com/orgs/Limited-Underground/projects/17) owns live task criteria/status. Foundation issue #6 Done only for its declared Core/synthetic scope; TMC-0005/#5 Todo/Ready for Review. Owner live execution unknown; implementation frozen.
- **Remaining:** Native input/focus/tray/visible CPU and owner-profile/full WPF acceptance remain; six semantic model findings retained.
- **Next existing task:** Existing TMC-0005 then TMC-0002/4 after applicable authority; no desktop/input activation now.
- **Documentation / recovery:** Official model/export/fresh-reader/Handbook accepted. No full desktop/hooks/new-machine/byte-equality or product restoration acceptance.

These corrections are local and unpublished. Earlier dated checkpoints below retain their evidence/requirements; their mutable source, scheduling and next-task statements are superseded here where they differ. Existing safety rules and historical evidence remain intact. Board state does not prove live execution.
<!-- portfolio-reconciliation-current:end -->

Updated November 1, 2026. Read this with README.md and CONTRIBUTING.md; no private chat or model memory is needed.

## Authority and current task

Current priority: [TMC-0005: P0 passive tray-first background operation](https://github.com/Limited-Underground/TrackMyClicks/issues/5). The primary worker owns App startup, MainWindow, hooks, notification defaults and focused diagnostics on fix/nonintrusive-tray, based on 60e0a7512033f3ce3af0d52e2545c46c409f8374 with preserved uncommitted TMC-0002/TMC-0004 work. Those roles handed off sequentially; no other live TrackMyClicks worker or overlapping source claim was found. No commit, push, PR, merge or release is authorized.

**Implemented locally; native acceptance remains open.** Normal startup constructs the tracker/tray without showing or activating a dashboard HWND. Only explicit tray Open dashboard/double-click calls Restore. Tracking, pause/resume, persistence and rewards continue while hidden. Hidden rendering returns before rebuilding presentation; tray text changes only when state changes. New profiles default to notifications off; saved 1/0 preferences are retained. Startup, tracking-failure and final-save errors use no modal UI. An observer exception is retained in memory, input still forwards, and the dispatcher quietly stops failed tracking; tray status exposes the error. Exit hides/disposes the icon and releases hooks, timer, store and mutex. Pause excludes observations while forwarding hooks retain repeat/pointer state for resume.

Confirmed intrusive paths before correction: the production StartupUri automatically opened MainWindow, and explicitly interactive diagnostics called Show/Activate and repeatedly resized their test window. The latter reproduce screen interference by design; they now require opt-in flags and default performance diagnostics stay hidden. Normal Tick/Render contains no Show/Activate/raise/resize. There is no topmost/desktop-overlay path. Native callbacks had no intentional suppression, but an observer exception previously could bypass CallNextHookEx; both callbacks now forward even after such an exception. These findings do not uniquely identify which process caused the owner's reported incident. High foreground CPU and global-input latency during that incident remain unproven.

Current verification: Debug/Release builds passed with zero warnings/errors; 140 core/migration/expansion/lifecycle/buffer checks and 43 passive real-startup/forwarding/cleanup checks passed. The startup suite installs actual native hooks without a dashboard, then tests callback routing without OS input injection. It verifies hidden counting, pause/resume, notifications off, both saved preferences, SQLite restart reads, observer failures and cleanup. A disposable invalid startup path exits 1 with stderr and no modal path. Visible diagnostic guards reject missing opt-in flags. Controlled CPU samples after 10-second warmup measured 1.17% hidden idle, 2.73% hidden callback activity and 1.04% hidden paused of one logical core; working set 116–121 MiB, zero dashboard HWND/layouts, accurate counts/rate. These are short instrumented samples, not a low-resource or human-input acceptance claim.

**Desktop validation stopped:** Computer Use reported physical Escape. No further desktop input was issued. Current native typing/clicks/scroll/shortcuts, actual tray Open/restore, no-focus-steal observation with another work surface, visible/paused CPU comparison and final compact-layout screenshots remain pending. No new native screenshot is claimed. The P0 task stays open; do not mark it resolved from callback tests alone. Next action is one bounded disposable-profile native tray/input/focus test when the owner resumes desktop validation, without automatic activation/resize loops, followed by a valid visible/hidden/paused CPU comparison. If intrusive behavior recurs, record the failure and process identity.

GitHub issue 5 is open. Project 17 membership/In Progress was established before edits. The closeout GraphQL readback failed with API rate limit already exceeded for user ID 32547040; REST issue access works. Do not claim a new Project state/readback until it succeeds. Private source snapshots, diffs, logs, synthetic profiles and the nonempty review export are retained locally and excluded from Git. No owner profile or earlier package was modified; no editor was opened.

[TMC-0004: compact tabbed dashboard](https://github.com/Limited-Underground/TrackMyClicks/issues/4) remains open/Todo. Its fixed shell has Dashboard, Achievements, Challenges, Records and Settings tabs; global pause/tray controls stay outside the TabControl. Earlier geometry passed 351 checks and inspected native 900x700/1280x720/1920x1080 captures at 100/125/150% WPF DPI. The final height/width cap and virtual reward history pass was interrupted. WM_DPICHANGED replay changes WPF content DPI while actual monitor settings remain unchanged; actual display-setting/multi-monitor acceptance is not claimed.

Performance [TMC-0002](https://github.com/Limited-Underground/TrackMyClicks/issues/2) remains open/Todo: PARTIALLY IMPROVED for hidden presentation only. Matched old-layout hidden callback CPU dropped 12.92->0.91% and 11.90->1.68% of one core, with count/rate accuracy and matching commits. Foreground runs lost native focus; WPF IsActive proved insufficient. UI Automation request bursts through MS.Internal.Automation.ElementUtil.Invoke are a measured cost, but the requesting client is unidentified. That evidence does not qualify the current visible layout.

[Optional Achievement and Statistics Sharing](https://github.com/Limited-Underground/TrackMyClicks/issues/3) is Todo/planned only. No sharing or platform integration implemented. Latest owner direction forbids automatically opening any editor; review exports are files only.

Product: TrackMyClicks. Publisher/brand: Limited Underground. Original-code copyright: 2026 Nenad Bjelanovic, confirmed directly by the owner. Apache License 2.0 and public visibility are approved. No corporate registration or trademark claim is made.

Repository: https://github.com/Limited-Underground/TrackMyClicks

Dedicated public Project: https://github.com/orgs/Limited-Underground/projects/17

Completed foundation: [TMC-0001: V0.4 open-source product foundation](https://github.com/Limited-Underground/TrackMyClicks/issues/1). Current task status is owned by the issues and their Project membership, not this dated handoff.

## Implemented foundation

Official Apache LICENSE copied without alteration; owner-confirmed NOTICE and source SPDX attribution; shared package metadata; contributor/security/build/release instructions; issue/PR templates and source-only ignore rules. Private vulnerability reporting was enabled and read back before advertising that route.

The public foundation preserves the V0.3 baseline, version 0.3.0; V0.4 denotes that completed foundation assignment. Current local P0 changes affect startup, presentation, failure handling, input forwarding and the new-profile notification default. No database format or reward-rule change is made. Source identity for pickup is the repository commit; inspect HEAD, dirty changes and task comments before edits. Do not assume the previous baseline or source hash remains current after later work.

## Validation and limits

Prior V0.3 validation recorded 183 functional checks plus Debug/Release builds and extracted portable-ZIP launch. Those are historical engineering results, not a new V0.4 full validation or owner acceptance. This update rechecks changed source/metadata builds, core regression, migration and expansion tests, publication content and preservation. Current results and commit identity are recorded in TMC-0001.

Known material limitation: foreground-active WPF CPU on the original test host was about 72% of one logical core, similar to preserved V0.2. Background samples were lower. Current hidden improvements are measured above; current foreground/native-input and low-resource acceptance remain open. Pointer travel is an estimate; calibration reinterprets raw historical pixels. Multi-session processes sharing a profile are unsupported; Windows may suppress notification balloons. See README for privacy and persistence limits.

## Preservation and next action

Earlier V0.2/V0.3 packages, their exact manifests, source baselines, migration fixtures and adverse performance evidence remain in private local custody and are excluded from public Git. The owner's profile is not a test fixture and has not been opened or migrated for this assignment. No public executable release has been published.

Before any new task, verify its Project scope and dependencies, current source/ref and edit ownership. Continue the open foreground-performance investigation only when separately assigned; do not call a functional test pass performance acceptance. Any binary release needs the distinct review and owner authorization in RELEASING.md.

Continuity closeout must state verified outcome, source identity, limits, blockers, next action and owner. Keep one maintained status entry and one owning task; preserve prior evidence. Housekeeping: no earlier artifacts removed; private source baselines and validation receipts retained; no unrelated workspace edits or recovery cleanup authorized.

</details>

<details>
<summary>Preserved published main documentation checkpoint (a325025)</summary>

# TrackMyClicks current handoff

Updated November 5, 2026. [Reading route](FOUNDATION.md) · [Architecture](ARCHITECTURE.md) · [Interfaces](INTERFACES.md) · [Testing](BUILD.md) · [Security](../SECURITY.md) · [Recovery](RECOVERY.md) · [Release](RELEASING.md).

## Authority, owner and source

**Development is active.** I froze it on November 2, 2026 and resumed it on December 1, 2026. On November 4, the bounded foundation task closed as completed and Project 17 recorded it as Done. Its acceptance covers the documented source and custody routes, model export, independent reading review and same-host Core recovery with generated data. [Issue 6](https://github.com/Limited-Underground/TrackMyClicks/issues/6) · [Project 17](https://github.com/orgs/Limited-Underground/projects/17)

The TrackMyClicks maintainer owns product documentation and local evidence. The Limited Underground Foundation coordinator owns shared integration and handbook selection. Adoption of the documentation has its own review and authorization.

The functional baseline is version 0.3.0 at `60e0a7512033f3ce3af0d52e2545c46c409f8374`. The reviewed documentation proposal is recorded at `c145440c60ac52c761926a54f7b21f202f6174e6`. The performance, compact-tab and tray-first changes from issues 2, 4 and 5 are published in [pull request 14](https://github.com/Limited-Underground/TrackMyClicks/pull/14). It merges after a desktop check. [Documentation proposal](https://github.com/Limited-Underground/TrackMyClicks/pull/7)

Personal copyright is2026 Nenad Bjelanovic; Limited Underground is brand/publisher, not an invented registered company. Public visibility and Apache 2.0 were owner-approved. No visibility/license/ownership change follows from documentation maintenance.

## Local day keys

Daily totals and insights now use the same Gregorian date at local midnight, regardless of the Windows calendar. Older keys carry no calendar identifier and stay in place. See [recovering a known local date](RECOVERY.md#recovering-a-known-local-date) before working with an older profile.

## Accepted evidence and limits

- **Custody:** November 2 declared-source/raw-Git/all-ref checkpoint, original V0.1/V0.2/V0.3 ZIP hashes and selected receipts verified at their recorded scope. Profiles, caches and other ignored historical trees remain excluded at origin. Separate internal-disk custody is not off-laptop protection; no recopy/audit was performed today.
- The first independent reader closed three wording findings about omitted Version 1 collections, the need for a separate restored-profile executor and the absence of a strict five-second save bound. The November 3 scoped review recorded a qualified pass for the 13-file documentation proposal. [PR 7](https://github.com/Limited-Underground/TrackMyClicks/pull/7)
- **Core recovery:** the November 2 same-host isolated run was independently accepted by `host-recovery-acceptance-001`: fresh HTTPS 60e0a751 source, 49 input files unchanged, SDK 10.0.303/targeting pack 10.0.11, fresh cleared caches/feeds; four Release builds and 106 actual assertions (15+19+46+26) passed. Generated schema 0 coherent backup -> second empty fixture and closed schema 1 JSON restore/reopen passed. External seed has zero rewards; nonzero 25-point reward/restart duplicate prevention belongs to expansion checks. Host inventory 10.0.14 was recorded, but executed CLR was not separately traced. Not a complete SDK archive, hermetic/new-machine or desktop/native/real-data recovery result.
- **Model:** unchanged DSL syntax/JSON/static export PASS using official Structurizr2026.09.19/JBR25.0.4. Six exact inspection errors remain [listed](architecture/README.md#retained-inspection-findings). This is not architecture/semantic acceptance or ISO conformance.
- The November 4 foundation closure cites Handbook 020. Foundation owns each handbook projection and its exact document pins. [Issue 6](https://github.com/Limited-Underground/TrackMyClicks/issues/6)

Exact private manifests/receipts and frozen outputs are retained by the existing foundation task owner, excluded from the public source and handbook input. The external executor is compiled/tested but not supplied in this repository; see [Recovery](RECOVERY.md). These limitations are explicit dependencies, not a public-download claim.

## Diagnostic capture

The [dashboard capture](BUILD.md#historical-launch-and-packaging-recipes) now stages and flushes the PNG before publishing it. Existing files require explicit replacement, and the activity profile is excluded. Core tests exercise file handling with generated data. They do not run the desktop encoder or input hooks.

## Historical engineering scope

[TMC-0001](https://github.com/Limited-Underground/TrackMyClicks/issues/1) remains completed at its original source-only open-source foundation scope. [Original handoff](https://github.com/Limited-Underground/TrackMyClicks/blob/60e0a7512033f3ce3af0d52e2545c46c409f8374/docs/PROJECT_STATUS.md) retains that history. V0.4 names the foundation assignment, not a published 0.4 binary.

[TMC-0002](https://github.com/Limited-Underground/TrackMyClicks/issues/2) preserves hidden-only partial performance work; requesting UI Automation client and visible acceptance remain unresolved. [TMC-0004](https://github.com/Limited-Underground/TrackMyClicks/issues/4) preserves compact-tab code; final native geometry/DPI acceptance is open. [TMC-0005](https://github.com/Limited-Underground/TrackMyClicks/issues/5) preserves tray-first/default-off-new-profile notices and exception-safe hook forwarding; actual screen-hijacking cause and native tray/input/focus acceptance remain unproven. [Sharing issue 3](https://github.com/Limited-Underground/TrackMyClicks/issues/3) remains planned. Documentation does not finish these tasks.

November 1 overlay records retain Debug/Release success and 140 core/migration/expansion/lifecycle/buffer checks plus 43 passive-background checks. Short controlled hidden samples were 1.17% idle,2.73% callback activity,1.04% paused of one logical core,116–121MiB. Historical foreground cost around 72% of one core remains material. These are not new documentation tests or native/visible resource acceptance.

## Remaining V1 readiness gaps

1. The tray-first, compact-tab and performance changes in pull request 14 need a desktop check before they merge.
2. P0 incident reproduction/root cause, normal input forwarding/latency, tray/focus/pause/exit and complete dashboard geometry at requested sizes/DPI need actual authorized native acceptance. No synthetic Core result closes them.
3. A matched visible/hidden/paused CPU qualification and foreground cost explanation remain open. Short hidden readings are insufficient.
4. Complete semantic validation of supported expansion JSON is unresolved; omitted collections can be admitted as defaults. Preserve/quarantine uncertain state; no repair is authorized.
5. Full desktop declared-input reconstruction, authentic legacy-binary fixture availability, independently retrievable complete tool closure, accepted-package byte equality and real-profile restoration are not demonstrated by Core recovery. Original package custody is not a supported public release.
6. Six model inspection findings remain open. Architecture acceptance and ISO conformance require separate evidence.

## Next safe action

Run the desktop check for [issue 9](https://github.com/Limited-Underground/TrackMyClicks/issues/9), then merge pull request 14. Carry forward the native tray, focus, input, geometry, DPI and CPU gates in issues 2, 4 and 5. Foundation owns adoption of the documentation and any new handbook pin. [Project 17](https://github.com/orgs/Limited-Underground/projects/17)

Foundation retains the original source and package custody records, frozen documentation bytes and review evidence.

</details>
