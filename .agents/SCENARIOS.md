# Scenario routing

Use this file to identify the workflow for a task. The root `AGENTS.md` defines common constraints; `.agents/CATALOG.md` routes skills; `.agents/rules` contains focused policies. Read only the rule files and skills that apply to the actual changed paths.

## Routine owner-local change

1. Read root guidance and the nearest scoped `AGENTS.md` files.
2. Identify the exact owner from the path and project/resource metadata.
3. Search the narrowest relevant directory for existing behavior and patterns.
4. Select the relevant skills in `.agents/CATALOG.md`.
5. Verify with the smallest check covering the changed files.

Ratgore code belongs in `Content.Shared/_Rat/`, `Content.Server/_Rat/` or `Content.Client/_Rat/` according to its runtime layer. Put resources under `Resources/Prototypes/_Rat/`, `Resources/Textures/_Rat/`, `Resources/Audio/_Rat/`, `Resources/Maps/_Rat/` or `Resources/Locale/<culture>/_Rat/` as appropriate. Create the relevant directory on first use.

## Inherited or sync-sensitive change

Use this workflow only when a changed path is inherited or lies on the Space Station 14 sync surface. Read `architecture-and-ownership.md`, `fork-trajectory-priority.md`, and `rat-edit-markers.md`; read `merge-conflict-resolution.md` only when resolving an actual conflict. Use `module-architecture`, `upstream-maintenance`, or `git-workflow` when the change also affects their concerns.

- Use either `// stopco-edit` or `// rat-edit` for local edits to existing inherited files. Both spellings are valid. Follow nearby usage and keep the same spelling within a pair. Leave new files and local `_Rat` paths unmarked.
- Match marker comment syntax to the file format. If comments are unsafe or unsupported, do not force a marker into the file; follow the focused marker rule and report the limitation.

- Replace an upstream marker only on a line we actually change; preserve markers on untouched lines.
- Keep inherited diffs small and avoid unrelated formatting or neighboring-line edits.

## Revert, restoration, port, or unexplained removal

Read `.agents/rules/change-history-analysis.md` before deciding what behavior to restore, omit, or port. Trace the introduction, follow-up fixes, reverts, and current source/destination state by exact commit and affected paths; do not rely on commit titles alone. For a port, also read `port-destination.md`, `fork-trajectory-priority.md`, and `third-party-materials.md` when external material is involved, then route skills for the affected layers. Keep the history search path-scoped and report unavailable or conflicting evidence.

## Localization or player-visible text

Read `.agents/rules/content-and-localization.md` and use `localization`. Add `localization-in-code` when code resolves text. Use `en-US` as the structural source. Update other locales only when requested or directly affected by a reported localization issue.

## Cross-assembly or networked feature

Read the applicable scoped project guidance and `architecture-and-ownership.md`. Route client/server/shared, networking, prediction, actions, UI, or security skills according to the actual affected behavior. Verify declarations and project references before implementation; use the existing owner test project when behavior needs coverage.

## Prototype, map, asset, or structured resource

Read `yaml-prototype-conventions.md` for prototype formatting. Route the corresponding prototype, mapping, resource, localization, and YAML skills by the resources changed. Validate only the affected resource roots and references.

## Build, project, CI, or packaging change

Read `architecture-and-ownership.md` and route `module-architecture` and `build-and-packaging`. Confirm the current project graph and workflow before changing references or adding infrastructure.

## Broad review or feature port

For a user-requested broad review, read `code-review` plus rules and skills for changed surfaces. For a port, follow the history scenario above in addition to `port-destination.md`, `fork-trajectory-priority.md`, and `third-party-materials.md` when external material is involved; route the domain skills for the ported behavior. Do not turn a local task into a repository-wide audit.

## Unsupported access boundary

Verify the concrete declaration, access modifier, and assemblies. Do not use cross-assembly partial classes, reflection, or copied private logic. Stop and report the smallest supported extension point needed.
