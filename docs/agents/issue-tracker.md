# Issue tracker: GitHub

Issues and specs for this repo live as GitHub issues on `fwoelk/OpenWebView-Unity`. Use the [`gh`](https://cli.github.com) CLI for all operations.

## Setup (once per clone)

This repo is a fork of `rwpersson/OpenWebView-Unity`. **`gh` defaults to the upstream parent of a fork**, so without this step `gh issue` and `gh pr` act on the wrong repo:

```bash
gh repo set-default fwoelk/OpenWebView-Unity
```

Authenticate with `gh auth login` (HTTPS, browser flow, so 2FA is handled in the browser). Pushing workflow files needs the `workflow` scope: `gh auth refresh -s workflow`.

## Conventions

- **Create an issue**: `gh issue create --title "..." --body "..."`. For a multi-line body, write it to a file and pass `--body-file <path>`. Never use `--body-file -` or omit the body: stdin and the editor prompt block forever without a TTY.
- **Read an issue**: `gh issue view <number> --comments`. Use `--json <fields>` for machine-readable output.
- **List issues**: `gh issue list --json number,title,labels,state` with appropriate `--label` filters; add `--state all` to include closed ones.
- **Comment on an issue**: `gh issue comment <number> --body "..."`.
- **Apply / remove labels**: `gh issue edit <number> --add-label "..."` / `--remove-label "..."`. Multiple labels can be comma-separated or by repeating the flag.
- **Close**: `gh issue close <number> --comment "..."` posts the explanation and closes in one call.
- **Pull requests**: `gh pr create`, `gh pr view`, `gh pr comment`, etc.

## Pull requests & worktrees (required)

**Every change lands through a pull request opened with `gh`.** Never commit feature work straight to `main`, and never edit in the main checkout — each branch gets its own worktree beside it:

```bash
git worktree add ../OpenWebView-Unity-worktrees/<slug> -b <type>/<slug> main
cd ../OpenWebView-Unity-worktrees/<slug>
git commit …
git push -u origin <branch>
gh pr create --repo fwoelk/OpenWebView-Unity --title "…" --body "…" --base main
```

- Branch from `main`, or from the branch you are stacking on when the work depends on an unmerged PR.
- The main worktree stays on `main`: use it to read history, run `gh`, and manage worktrees — not to edit.
- Always pass `--repo fwoelk/OpenWebView-Unity` to `gh pr create` (or run `gh repo set-default` first); otherwise it targets the upstream parent.
- Write the PR body with the `/pr` skill's template (Summary, Evidence, Merge Danger).
- Reference the issue in the description (`Closes #<n>`) so GitHub links and closes it on merge.
- Review and merge in GitHub; do not merge locally and push `main` afterwards.
- Remove a worktree once its PR has merged: `git worktree remove ../OpenWebView-Unity-worktrees/<slug>`.
- A worktree has no `Library/`, so its first Unity run pays a full import (minutes) before anything executes — including `scripts/run-editmode-tests.sh`, which targets the project inside whichever checkout it lives in. Doc-only and review work needs nothing more.

## When `gh` is silent

No output for minutes means hung, not slow. Check for a prompt or a `-` stdin argument, kill it, and re-run with the input passed as an argument.

## Pull requests as a triage surface

**PRs as a request surface: no.** _(Set to `yes` if this repo treats external pull requests as feature requests; `/triage` reads this flag.)_

When set to `yes`, PRs run through the same labels and states as issues, using the `gh pr` equivalents:

- **Read a PR**: `gh pr view <number> --comments` and `gh pr diff <number>` for the diff.
- **List external PRs for triage**: `gh pr list --json number,title,author,authorAssociation`, then keep only PRs whose `authorAssociation` is not `OWNER`/`MEMBER`/`COLLABORATOR` (a contributor's PR, not a maintainer's in-flight work).
- **Comment / label / close**: `gh pr comment`, `gh pr edit --add-label`/`--remove-label`, `gh pr close`.

GitHub numbers issues and PRs from one shared sequence, so `#42` is either an issue or a PR; `gh issue view 42` and `gh pr view 42` tell which.

## When a skill says "publish to the issue tracker"

Create a GitHub issue.

## When a skill says "fetch the relevant ticket"

Run `gh issue view <number> --comments`.

## Wayfinding operations

Used by `/wayfinder`. The **map** is a single issue with **child** issues as tickets.

- **Map**: a single issue labelled `wayfinder:map`, holding the Notes / Decisions-so-far / Fog body. `gh issue create --label wayfinder:map`.
- **Child ticket**: an issue carrying `Part of #<map>` at the top of its body, attached to the map as a native **sub-issue**, and labelled `wayfinder:<type>` (`research`/`prototype`/`grilling`/`task`). Attach it with `gh api -X POST repos/:owner/:repo/issues/<map>/sub_issues -F sub_issue_id=<child-database-id>` (the database id is `gh api repos/:owner/:repo/issues/<child> --jq .id`, not the issue number). Once claimed, the ticket is assigned to the driving dev.
- **Blocking**: GitHub's **native "blocked by" dependency**, the canonical, UI-visible representation. Add it with `gh api -X POST repos/:owner/:repo/issues/<child>/dependencies/blocked_by -F issue_id=<blocker-database-id>`. If the API is unavailable, fall back to a `Blocked by: #<n>, #<n>` line at the top of the body. A ticket is unblocked when every blocker is closed.
- **Frontier query**: list the map's children with `gh api repos/:owner/:repo/issues/<map>/sub_issues`, keeping open issues that carry a `wayfinder:<type>` label; drop any with an open blocker: a native dependency to an open issue (`gh api repos/:owner/:repo/issues/<child>/dependencies/blocked_by`), or an open issue in the `Blocked by` line, or an assignee; first in map order wins.
- **Claim**: `gh issue edit <n> --add-assignee @me`, the session's first write.
- **Resolve**: `gh issue close <n> --comment "<answer>"`, then append a context pointer (gist + link) to the map's Decisions-so-far.
