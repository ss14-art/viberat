# Ratgore and upstream SS14

Ratgore lives at [ss14-art/viberat](https://github.com/ss14-art/viberat). Its base is [Space Station 14](https://github.com/space-wizards/space-station-14). Verify remote URLs, branches and revisions before a sync. A remote name alone does not identify a repository.

Ratgore code belongs in `Content.Shared/_Rat/`, `Content.Server/_Rat/` or `Content.Client/_Rat/` according to its runtime layer. Put resources under `Resources/Prototypes/_Rat/`, `Resources/Textures/_Rat/`, `Resources/Audio/_Rat/`, `Resources/Maps/_Rat/` or `Resources/Locale/<culture>/_Rat/` as appropriate. Create the relevant directory on first use.

Use an existing extension point when it preserves the intended behavior. Keep necessary inherited edits small, avoid unrelated formatting, and follow [edit markers](rat-edit-markers.md). Preserve incoming code unchanged during a sync unless a local adaptation is needed. Resolve conflicts using [base, current and incoming behavior](merge-conflict-resolution.md).

## Choose ownership before a partial

Keep a coupled C# partial in the declaring assembly and namespace under `_Rat`. Check accessibility and project references. Prefer a separate system for independent behavior.

## Prototype edit placement

Edit an existing inherited prototype in place with minimal markers. Avoid duplicate IDs and partial prototypes. New Ratgore prototypes belong under `Resources/Prototypes/_Rat/`.
