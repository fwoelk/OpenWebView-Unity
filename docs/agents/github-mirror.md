# GitHub mirror

GitLab (`origin`) is the source of truth: issues, merge requests, CI and releases all live there. The GitHub fork
`fwoelk/OpenWebView-Unity` (a fork of `rwpersson/OpenWebView-Unity`) is a **push-only mirror** that gets `main` and tags
occasionally. It has no issues (disabled), no pull requests, no Actions and no CI.

## Remotes

| Remote   | URL                                                  | Role                |
| -------- | ---------------------------------------------------- | ------------------- |
| `origin` | `https://gitlab.iue.haw-kiel.de/ai/openwebview-unity.git` | source of truth |
| `github` | `https://github.com/fwoelk/OpenWebView-Unity.git`    | mirror              |

Add the mirror remote once per clone: `git remote add github https://github.com/fwoelk/OpenWebView-Unity.git`.
The upstream (`rwpersson/OpenWebView-Unity`) is not a configured remote; add it only to compare or pull from it.

## Authentication (once per machine)

HTTPS through the GitHub CLI. It handles 2FA in the browser, so no password or token is typed in a terminal.

```bash
brew install gh
gh auth login -h github.com    # GitHub.com → HTTPS → browser
gh auth setup-git              # registers gh as the git credential helper for github.com
```

`gh auth login` alone does not register the helper; without `gh auth setup-git`, `git push github` fails with
`could not read Username`. Run `gh auth refresh -h github.com -s <scope>` to add scopes; `-h github.com` is required when
the command has no TTY (for example from a `!` prompt).

## Sync workflow

After merging on GitLab, mirror `main` and tags. Both pushes must be **fast-forwards**: never force-push the fork, it is
public.

```bash
git switch main && git pull --ff-only origin main
git push github main
git push github --tags
git ls-remote github refs/heads/main   # should equal: git ls-remote origin refs/heads/main
```

If `git push github main` is rejected as non-fast-forward, the fork's `main` has commits GitLab lacks. Stop and
investigate instead of forcing.

## Releases

Releases are **not mirrored**. The `v0.1.0` release on the fork is a one-off copy of the GitLab release. For a later
release, create the GitLab release first, push the tag with the sync above, then recreate it on the fork:

```bash
glab release view <tag>                       # copy title and notes into a file
gh release create <tag> --repo fwoelk/OpenWebView-Unity --verify-tag \
  --title "<title>" --notes-file <notes.md>
```

Always pass `--repo`: in a fork, `gh` otherwise targets the upstream parent (`rwpersson`). Replace internal GitLab
URLs in the notes before publishing, since the fork is public.

## Gotchas

- GitLab-only content (issue links, `gitlab.iue.haw-kiel.de` URLs in docs) is visible on the public fork. `AGENTS.md`
  and `docs/agents/*` reference the GitLab host; keep secrets and internal data out of the history.
- Do not run `gh issue` or `gh pr` here. Issues and MRs belong on GitLab.
- The fork's `main` is meant to equal GitLab's `main` after each sync, not to receive its own commits.
