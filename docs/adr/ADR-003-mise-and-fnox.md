# ADR-003: mise for tools and tasks; fnox with age for settings and secrets

Status: Accepted
Date: 2026-12-11
Author: Claude (drafted)
Deciders: project owner

## Context

- Tool versions (.NET SDK) were whatever the machine had; builds depended on the host.
- Local settings lived in `.env` files and an API key in .NET user secrets: two mechanisms, and
  plain-text secrets on disk.

## Decision

- **mise** (`mise.toml`) pins the toolchain (.NET 10 SDK, fnox, age, Python) and defines the tasks
  (`build`, `run`, `up`, `down`, `data`, `reference`, `secrets-check`, …). mise is not activated in
  the owner's shell, so commands run as `mise run <task>` or `mise x -- <command>`.
- **fnox** (`fnox.toml`) supplies environment values and secrets as environment variables through
  `fnox exec` (the mise tasks do this). Plain values are committed in clear text.
- Secrets use fnox's **age** provider: committed encrypted in `fnox.toml`, decrypted with a personal
  key (`~/.config/fnox/age.txt`, never committed). Recipients are public keys listed in `fnox.toml`.
- .NET user secrets and `.env.example` were removed.

## Alternatives considered

- **macOS Keychain** (nothing in the repo, but tied to one machine).
- **A password manager** (1Password / Bitwarden: references only in the repo, needs an account and CLI).
- **Plain `.env` files and .NET user secrets** (the previous state).
- **GitHub secrets as the store:** not possible; they are write-only. GitHub can hold a CI age key
  (`FNOX_AGE_KEY`) or receive values via `fnox push`.

## Consequences

- ✅ One reproducible toolchain; one mechanism for settings and secrets; secrets can be versioned.
- ❌ The age key must be backed up; losing it means setting every secret again.
- ❌ Removing someone's access requires rotating the secrets themselves (old ciphertext stays in git
  history).
- ❌ A plain `dotnet` in the owner's terminal may resolve to a different SDK than mise's.
