## Agent skills

### Issue tracker

Issues live in GitHub Issues on `fwoelk/OpenWebView-Unity` (a fork of `rwpersson/OpenWebView-Unity`), driven by the `gh` CLI. Run `gh repo set-default fwoelk/OpenWebView-Unity` once per clone, or `gh` targets the upstream parent. See `docs/agents/issue-tracker.md`.

### Pull requests

Always open pull requests with `gh` on GitHub — branch, push, `gh pr create --repo fwoelk/OpenWebView-Unity`. Never push feature work straight to `main`. See `docs/agents/issue-tracker.md`.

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

The five canonical triage roles map 1:1 to default GitHub label strings. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: `GLOSSARY.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.
