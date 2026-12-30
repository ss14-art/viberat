A completed agent task must leave an evidence-based handoff.

Report:

- what behavior changed and which owner contains it;
- important authority, networking, prediction, persistence, or resource decisions;
- files changed by category;
- exact validation commands and results;
- checks not run and why;
- migration or compatibility risks;
- follow-up work intentionally excluded.

Do not hide uncertainty behind confident wording. Distinguish verified behavior, code inspection, and inference. Avoid style-only review comments unless style obscures a correctness or maintenance problem.

## PR media evidence

Screenshots, clips, benchmark graphs, and other generated files used only as PR evidence must not be added to the task/PR branch or mixed into its code commits. This does not exclude application assets that are themselves part of the requested feature.

Embed an image or link to a video or report in the PR body using an approved external host or the existing separate orphan `media` branch of `ss14-art/viberat`, where authorized. The branch name is `media`; within that branch, store evidence under `<PR number>/<full tested commit SHA>/<files>`. Create the PR first if its number is not yet available. The directory SHA identifies the code version actually tested, not the commit that uploads the evidence.

Verify the existing media ref and write access before using it. In a separate worktree or checkout, append only the requested evidence files, preserving the existing branch history and all other PRs' assets. Stage and publish evidence separately from the task PR; do not merge `media` into the task branch or default branch. Never overwrite unrelated files or force-push. Do not initialize a new orphan branch/commit or recreate `media` without the user's explicit authorization. If no approved destination is writable, report the limitation instead of adding evidence to the task branch.

Use a working media URL in the PR body, preferably pinned to the media upload commit for reproducibility. Identify the tested revision and caption the evidence. Verify destination visibility and remove secrets, tokens, private data, and unrelated sensitive content before any upload.

Before committing, inspect `git diff --check`, `git status`, unexpected generated files, and unrelated local changes.
