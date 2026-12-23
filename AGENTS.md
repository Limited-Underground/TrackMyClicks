# TrackMyClicks: rules for anyone working here

These rules apply to people and AI assistants alike. Read [README](README.md), [Contributing](CONTRIBUTING.md) and [Current status](docs/PROJECT_STATUS.md) first.

On the maintainer's PC this repository sits in the Limited Underground workspace. The workspace's own `AGENTS.md`, in the folder above this repository, comes first, including the device register; where this file disagrees, the workspace file wins and this file should be corrected.

## How work happens

- Development is active. Work is tracked in the issues and the [TrackMyClicks Project](https://github.com/orgs/Limited-Underground/projects/17). Pick up an existing issue before opening a new one.
- Work on a topic branch from `main` and open a focused pull request that names its issue (`Closes #n` or `Part of #n`). Never push to `main` directly. Merges and releases are my decision as the maintainer.
- Before opening a pull request, build the app and run the Core checks in [Build](docs/BUILD.md). Say in the pull request what you ran and the result.
- The desktop and hook suites (`Tests.Visual`, `Tests.Performance`, `Tests.Background`, `Tests.V03Buffer`) start windows or install input hooks. Run them only on a test machine with a throwaway profile, never during someone's normal work.
- Automated tests do not replace a person using the app. Do not call a desktop behavior accepted until someone has checked it on a real desktop.

## Privacy rules (never change these without a reviewed design)

- Only anonymous totals are stored, on the user's own PC. No typed text, key identities, application names, window titles, screenshots during normal tracking, telemetry or network communication.
- Input hooks stay small, keep data in memory and always pass input on to Windows.
- Never use or open a real person's activity profile for testing. Use a throwaway profile (`TRACKMYCLICKS_DATA_DIR`).

## Keeping the repository clean

- No databases, logs, credentials, private evidence or machine-specific paths in Git.
- No force pushes or history rewrites.
- Update [Current status](docs/PROJECT_STATUS.md) when work changes what the app does or what is known about it.
