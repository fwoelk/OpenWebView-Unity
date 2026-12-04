# Issue tracker: GitLab

Issues and specs for this repo live as GitLab issues. Use the [`glab`](https://gitlab.com/gitlab-org/cli) CLI for all operations.

## Conventions

- **Create an issue**: `glab issue create --title "..." --description "..."`. For a multi-line body, write it to a file and pass it as an argument: `--description "$(cat body.md)"`. Always pass the body directly — `--description -` and any editor prompt block forever without a TTY.
- **Read an issue**: `glab issue view <number> --comments`. Use `-F json` for machine-readable output.
- **List issues**: `glab issue list -O json` with appropriate `--label` filters.
- **Comment on an issue**: `glab issue note <number> --message "..."`. GitLab calls comments "notes".
- **Apply / remove labels**: `glab issue update <number> --label "..."` / `--unlabel "..."`. Multiple labels can be comma-separated or by repeating the flag.
- **Close**: `glab issue close <number>`. `glab issue close` does not accept a closing comment, so post the explanation first with `glab issue note <number> --message "..."`, then close.
- **Merge requests**: GitLab calls PRs "merge requests". Use `glab mr create`, `glab mr view`, `glab mr note`, etc., the same shape as `gh pr ...` with `mr` in place of `pr` and `note`/`--message` in place of `comment`/`--body`.

Infer the repo from `git remote -v`; `glab` does this automatically when run inside a clone.

## When `glab` is slow or silent

- **~5–6 s per call** (everything else against the same host is ~1 s) is a TLS path problem, not auth, DNS or the token. Go ≥1.24 leads the ClientHello with the post-quantum `X25519MLKEM768` key share, and the proxy in front of GitLab stalls the larger ClientHello for ~4 s. Prefix `GODEBUG=tlsmlkem=0` to skip it.
- **No output for minutes** means hung, not slow. Check for a prompt or a `-` stdin argument, kill it, and re-run with the input passed as an argument.

## Merge requests & worktrees (required)

**Every change lands through a merge request opened with `glab`.** Never commit feature work straight to `main`, and never edit in the main checkout — each branch gets its own worktree beside it:

```bash
git worktree add ../OpenWebView-Unity-worktrees/<slug> -b <type>/<slug> main
cd ../OpenWebView-Unity-worktrees/<slug>
git commit …
git push -u origin <branch>
glab mr create --title "…" --description "…" --target-branch main
```

- Branch from `main`, or from the branch you are stacking on when the work depends on an unmerged MR.
- The main worktree stays on `main`: use it to read history, run `glab`, and manage worktrees — not to edit.
- Write the MR body with the `/pr` skill's template (Summary, Evidence, Merge Danger).
- Reference the issue in the description (`Closes #<n>`) so GitLab links and closes it on merge.
- Review and merge in GitLab; do not merge locally and push `main` afterwards.
- Remove a worktree once its MR has merged: `git worktree remove ../OpenWebView-Unity-worktrees/<slug>`.
- A worktree has no `Library/`, so its first Unity run pays a full import (minutes) before anything executes — including `scripts/run-editmode-tests.sh`, which targets the project inside whichever checkout it lives in. Doc-only and review work needs nothing more.



## Merge requests as a triage surface

**MRs as a request surface: no.** _(Set to `yes` if this repo treats external merge requests as feature requests; `/triage` reads this flag.)_

When set to `yes`, MRs run through the same labels and states as issues, using the `glab mr` equivalents:

- **Read an MR**: `glab mr view <number> --comments` and `glab mr diff <number>` for the diff.
- **List external MRs for triage**: `glab mr list -O json`, then keep only MRs whose author is not a project member/owner (a contributor's MR, not a maintainer's in-flight work).
- **Comment / label / close**: `glab mr note`, `glab mr update --label`/`--unlabel`, `glab mr close`.

Unlike GitHub, GitLab numbers issues and MRs separately, so `#42` is unambiguous once you know which surface the maintainer means.

## When a skill says "publish to the issue tracker"

Create a GitLab issue.

## When a skill says "fetch the relevant ticket"

Run `glab issue view <number> --comments`.

## Wayfinding operations

Used by `/wayfinder`. The **map** is a single issue with **child** issues as tickets.

- **Map**: a single issue labelled `wayfinder:map`, holding the Notes / Decisions-so-far / Fog body. `glab issue create --label wayfinder:map`. (On GitLab tiers with native epics, an epic may hold the map instead; a labelled issue works everywhere.)
- **Child ticket**: an issue carrying `Part of #<map>` at the top of its description, linked to the map (`glab issue create --linked-issues <map> --link-type relates_to`), and labels `wayfinder:<type>` (`research`/`prototype`/`grilling`/`task`). Once claimed, the ticket is assigned to the driving dev.
- **Blocking**: GitLab's **native blocking link**, the canonical, UI-visible representation. Add it with the `/blocked_by #<n>` quick action, posted as a note (`glab issue note <child> --message "/blocked_by #<blocker>"`). Native blocking links are a Premium/Ultimate feature; on the free tier (or where unavailable) fall back to a `Blocked by: #<n>, #<n>` line at the top of the description. A ticket is unblocked when every blocker is closed.
- **Frontier query**: list the map's children with `glab api projects/:id/issues/<map>/links`, keeping open issues that carry a `wayfinder:<type>` label; drop any with an open blocker: a native `blocked_by` link to an open issue (`glab api projects/:id/issues/<child-iid>/links`), or an open issue in the `Blocked by` line, or an assignee; first in map order wins.
- **Claim**: `glab issue update <n> --assignee @me`, the session's first write.
- **Resolve**: `glab issue note <n> --message "<answer>"`, then `glab issue close <n>`, then append a context pointer (gist + link) to the map's Decisions-so-far.
