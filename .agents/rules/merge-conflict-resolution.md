# Merge conflict resolution

A conflict is a decision about which future is real. Resolve it deliberately, never by picking a side.

## Inspect available versions

Run `git ls-files -u -- <path>` before staging. Inspect each listed stage with `git show :<stage>:<path>`. Stage 1 is the base, 2 is ours and 3 is theirs. In a merge, ours is the checked-out branch. During rebase, ours is the history built so far and theirs is the commit being replayed.

An add/add conflict has no base entry. A modify/delete conflict lacks the deleted side. Treat the absence as part of the change and check history for intent. For renames, inspect both paths.

## Decision process

When versions disagree, establish the behavior and intent each version represents before choosing a result. A Ratgore marker is provenance evidence, not a mechanical winner: it identifies a deliberate divergence that must be understood and either preserved, superseded by a fully equivalent incoming implementation, or escalated.

Choose [owner-local paths](architecture-and-ownership.md#owner-local-paths) before marking the resolution. For inherited files use the [canonical marker forms and contiguous-run boundaries](rat-edit-markers.md#marker-syntax-as-it-exists); do not enlarge a block merely because the conflict hunk is larger.

When a Ratgore change conflicts with an incoming change to the same line, compare their confirmed behavior. If incoming completely implements the Ratgore intent, it may replace the older Ratgore implementation; preserve or adapt the marker only when the resolved line remains Ratgore-authored. If both sides are only partly equivalent, are behaviorally incompatible, or their intent cannot be proven, stop and ask for a decision.

A note about a previous value records provenance; it does not settle a later behavioral change by itself. An incoming reintroduction of `old` is evidence to investigate, not permission to restore `new` without reading the current contract.

Use either `// stopco-edit` or `// rat-edit` for local edits to existing inherited files. Both spellings are valid. Follow nearby usage and keep the same spelling within a pair. Leave new files and local `_Rat` paths unmarked. Preserve unchanged incoming markers.

### Semantic merge when both carry meaning

When both sides changed the same thing for a reason, produce the third version that keeps both intents. Do not concatenate hunks and do not average conflicting values.

- full equivalence: keep the implementation that is current, supported, and preserves the confirmed intent; remove superseded Ratgore code when it adds no behavior
- additive changes on both sides: keep both in the order the file establishes
- different hunks, same intent: keep one simplest verified form
- same key, different value: choose by confirmed behavior and record why
- structural move plus content change: apply the content change at the new location, preserving both confirmed intents
- enum/flag extensions: compare numeric identities, intentional aliases/composite masks and serialized consumers; distinct names can collide. Preserve established values unless an agreed compatibility change requires otherwise.

A merge that resolves without a single thought is a merge resolved wrong.

## What must survive

Independent of which side wins:

- `SPDX` lines. Never add, remove, reorder, normalize, or generate one during conflict resolution unless the user provides that exact change. Resolve the surrounding lines and leave the header alone.
- surrounding formatting and indentation. Take the merged content in the style of the file, not of the winning side.
- existing foreign edit markers and their pairs.
- comment intent. If both sides rewrote a comment, keep the one that explains the current code.
- both marker pairs intact. A conflict inside a `start`/`end` region must resolve inside it.

## Never do this

- `git checkout --ours -- <path>` or `--theirs` across a whole file, to clear markers fast
- `-X ours` or `-X theirs` on the merge command, for the same reason
- resolving without reading the base
- deleting a marker pair because the block it wrapped is gone upstream
- reformatting an unrelated line while already in the file
- picking a winner because one side is shorter
- leaving a conflict marker in a committed file

Whole-file side selection is defensible only for a purely mechanical rename that both sides already agree on, and even then only after reading the diff.

## Verification

```powershell
git diff --check
git grep -n "^<<<<<<<\|^=======$\|^>>>>>>>" -- <resolved paths>
git status --short
git diff -- <path>
```

Confirm no conflict markers survive, that unrelated files are untouched, and that every resolved hunk is one you can justify in one sentence. Then re-run the smallest verification covering the resolved files.

Report every conflict you resolved as: file, what each side wanted, which rule decided it, and anything you escalated.

## Do not choose the policy

Whether to merge, rebase, or pull with a strategy is the user's decision. When a push fails because the remote moved, report it and stop. Do not run `git rebase`, `git merge`, or `git pull` with strategy flags to resolve a moving branch.

Read-only conflict inspection is always safe. `git diff`, `git show :1:`, `git log`, `git merge-base`, and `git status` are the tools for this rule.
