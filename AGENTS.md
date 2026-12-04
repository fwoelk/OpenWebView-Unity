## Agent skills

### Issue tracker

Issues live in GitLab Issues on `gitlab.iue.haw-kiel.de/ai/openwebview-unity`, driven by the `glab` CLI. See `docs/agents/issue-tracker.md`.

### Merge requests

Always open merge requests with `glab` on GitLab — branch, push, `glab mr create`. Never push feature work straight to `main`. See `docs/agents/issue-tracker.md`.

### Worktrees

Do all work on a feature branch in a git worktree **outside** the main checkout (`../OpenWebView-Unity-worktrees/<slug>`); never edit in the main worktree. See `docs/agents/issue-tracker.md`.

### Checks

EditMode tests: `scripts/run-editmode-tests.sh` — headless, exits non-zero. See README → Testing.

Install the pre-commit guardrail once per clone: `git config core.hooksPath .githooks`. It runs those
tests when code is staged and blocks a commit that drops the XR preloaded assets. `SKIP_EDITMODE_TESTS=1`
bypasses the test run.

### Coding standards

Reviewers read `CODING_STANDARDS.md`. Consumers' domain vocabulary is `GLOSSARY.md`.

### Triage labels

The five canonical triage roles map 1:1 to default GitLab label strings. See `docs/agents/triage-labels.md`.

### GitHub mirror

GitLab is the source of truth; the GitHub fork is a push-only mirror of `main` and tags. Sync steps, release copy and the credential setup are in `docs/agents/github-mirror.md`.

### Domain docs

Single-context: `GLOSSARY.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.
