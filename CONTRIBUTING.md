# Contributing to TrackMyClicks

Thanks for helping. Contributions are welcome under the [Apache License 2.0](LICENSE); no separate contributor agreement is needed. Keep existing copyright and third-party notices, and describe what you changed in the pull request.

## Before you start

- Read [README](README.md) and [Current status](docs/PROJECT_STATUS.md).
- Look for an existing issue in the [TrackMyClicks Project](https://github.com/orgs/Limited-Underground/projects/17). If there is none, open one with what should change and how we will know it works.
- For anything that touches privacy, stored data or input handling, describe the plan in the issue first so I can review it before you build it.

## Making the change

- C# on .NET 10 with nullable checking turned on.
- Keep input callbacks small and memory-only. Do saving and screen updates outside the hooks.
- Keep what users rely on: local-only totals, a visible pause, backups before database migrations, and rewards that are given exactly once.
- No network activity. Never store key identities, typed text, application names or window titles.
- Ask before adding a dependency; its license has to fit Apache 2.0.

## Testing

Build the app and run the Core checks described in [Build](docs/BUILD.md). They use generated test data only. Use a throwaway profile for anything that starts the app; never test against a real activity database.

## Pull requests

One topic per pull request, branched from `main`. Name the issue (`Closes #n` or `Part of #n`), say what you ran and what passed, and note anything you could not check. Report security problems privately as described in [SECURITY.md](SECURITY.md), not in a public issue.

Releases follow [docs/RELEASING.md](docs/RELEASING.md).
