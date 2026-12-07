# Workflow

## Branches

- Name work branches `fix/...` or `feature/...` (e.g. `fix/version-prefix`,
  `feature/inline-image-data`). This includes release-prep chores like version bumps.
- The `release/*` prefix is **reserved for long-lived release branches** that receive
  backports (e.g. `release/2.2`). Branch protection rulesets and the `push` triggers of
  the CI workflows match it. An ordinary work branch named `release/...` would get
  release-branch protections and run its checks twice (`push` and `pull_request`).
- Branch work branches off `origin/main` unless told otherwise.
- Work in the project folder. Don't create git worktrees. When a new task needs another
  branch while the current one has changes, commit them locally on their branch (or
  stash them) first, then switch. The user reviews in the project folder, so changes
  anywhere else are invisible to them.

## Commits and review

- Pull requests are squash-merged, so commits on a work branch are not kept.
- After review feedback, leave the changes uncommitted in the working tree and wait for
  the next review. Don't fold them into earlier commits (`--fixup`, autosquash).

## Public text

Issues, pull requests, commit messages and release notes are public. Don't name private
downstream projects or their internals. Describe the motivation in general terms, for
example "a renderer that skips invalid operators".

## Release notes

- Pre-releases (alpha, beta, rc) get **incremental** notes: only what changed since the
  previous pre-release (e.g. `v2.3.0-beta.1...v2.3.0-rc.1`).
- A stable release gets **full** notes since the previous stable release (e.g.
  `v2.2.1...v2.3.0`), starting with breaking changes.
- Behaviour changes inherited from a native bump count as breaking changes when callers
  can observe them.
