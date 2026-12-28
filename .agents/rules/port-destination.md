# Port destination

Ratgore code belongs in `Content.Shared/_Rat/`, `Content.Server/_Rat/` or `Content.Client/_Rat/` according to its runtime layer. Put resources under `Resources/Prototypes/_Rat/`, `Resources/Textures/_Rat/`, `Resources/Audio/_Rat/`, `Resources/Maps/_Rat/` or `Resources/Locale/<culture>/_Rat/` as appropriate. Create the relevant directory on first use.

Trace the source PR, commits, fixes, removals and final state using [change history](change-history-analysis.md). Check for an equivalent implementation first. Keep a direct upstream sync in its original paths. For a local port or restoration isolate the new behavior under `_Rat` and use [Ratgore markers](rat-edit-markers.md) for any necessary inherited integration. Preserve source credits and notices.

Keep authoritative behavior on the server and presentation on the client. Share only contracts and deterministic behavior needed on both sides. Check [project boundaries](architecture-and-ownership.md) before introducing dependencies.

Use `en-US` as the structural source. Update other locales only when requested or directly affected by a reported localization issue.

Verify the affected projects and resources. Describe the source revision, adaptations, omissions and reasons for inherited edits in the PR.
