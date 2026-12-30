# Repository Agent Guidance

## Default scope

Work only within the smallest scope required by the current task.

Use paths, symbols, projects, modules, prototypes, locale keys, resources, and errors explicitly named by the user as the initial scope.

Do not inspect, inventory, summarize, or recursively enumerate the whole repository before starting work.

Do not read every `AGENTS.md`, `.agents/rules` file, skill, catalog, or scenario file for routine work. If the user explicitly requests an audit of agent instructions, inspect the instruction set needed to complete that audit.

Do not read every entry in `.agents/CATALOG.md` or `.agents/SCENARIOS.md` for routine work. Consult relevant entries for task routing; inspect the wider index only when the user explicitly requests an audit of agent instructions.

Do not inspect unrelated modules, forks, upstream repositories, projects, resources, localization trees, tests, or workflows.

## Instruction selection

Use instructions in this order:

1. System and developer instructions, then the user's current request.
2. This root `AGENTS.md` and the nearest `AGENTS.md` files applying to the paths being changed.
3. The applicable repository rules in `.agents/rules` and `README.md`.
4. Only the skills routed by `.agents/CATALOG.md` for the changed surfaces.

More specific instructions add detail to general instructions. Keep explicit task exclusions and access boundaries. Start with targeted discovery and the smallest meaningful verification; expand only for a concrete missing dependency, uncovered risk, or required gate, and explain why the additional scope is necessary. For equal-priority instructions, apply the one specific to the requested paths and task. If equally applicable instructions remain incompatible, report the conflict and ask for a decision before the affected action; continue independent authorized work rather than silently overriding a boundary.

Read the matching scenario when a task crosses layers, changes ownership or build structure, or needs a workflow beyond a routine owner-local change. For routine work, select the smallest set of directly applicable rules and skills. Cross-layer work can require several skills; do not omit a required one just to meet a fixed count.

When expanding the instruction scope, state which concrete changed surface requires it.

## Skill routing

Select skills from the actual requested change, not from hypothetical side effects. `.agents/CATALOG.md` is the canonical skill-routing index; consult only the entries relevant to changed surfaces, then read only those skills. A task spanning layers may require multiple skills.

Use the [repository map](.agents/skills/module-architecture/references/repository-map.md) and actual project references to locate the owning layer.

## Targeted discovery

Search for exact symbols, paths, prototype IDs, locale keys, resource paths, errors, or directly related types.

Search commands must use the narrowest practical directory or pathspec.

Preferred examples:

```sh
git grep -n "ExactSymbol" -- Content.Server
git grep -n "exact-locale-key" -- Resources/Locale
git grep -n "PrototypeId" -- Resources/Prototypes
find Content.Server/Feature -maxdepth 1 -type f
dotnet build Content.Server/Content.Server.csproj --no-restore
```

Do not begin with unrestricted commands such as:

```sh
find . -type f
git grep -n "generic-term"
rg "generic-term" .
dotnet build SpaceStation14.slnx
dotnet test
```

An unrestricted repository-wide search is allowed only when:

* the user explicitly requests repository-wide analysis
* the exact owner cannot be found through targeted searches
* a public compatibility surface is being renamed
* the task explicitly requires finding every reference

Stop expanding once enough evidence exists to implement the requested change.

## Repository identity

Do not perform a full repository identity audit for every task.

[Ratgore](https://github.com/ss14-art/viberat) is based on Space Station 14. Ratgore code belongs in `Content.Shared/_Rat/`, `Content.Server/_Rat/` or `Content.Client/_Rat/` according to its runtime layer. Put resources under `Resources/Prototypes/_Rat/`, `Resources/Textures/_Rat/`, `Resources/Audio/_Rat/`, `Resources/Maps/_Rat/` or `Resources/Locale/<culture>/_Rat/` as appropriate. Create the relevant directory on first use.

Run repository, remote, upstream, owner-tag, and edit-marker discovery only when the task changes:

* an inherited file outside owner-local paths
* module or project ownership
* project references
* upstream synchronization
* edit markers
* repository automation

For PR delivery, including tasks limited to owner-local `_Rat/` files, perform only the repository, remote, base, fork, and permission checks needed to deliver the requested PR and its authorized media. Follow [PR branch and fork selection](.agents/rules/git-safety.md#pr-branch-and-fork-selection) and [PR media evidence](.agents/rules/review-and-handoff.md#pr-media-evidence). This exception does not authorize a full repository or owner-tag audit.

When required, use targeted identity checks:

```powershell
git rev-parse --show-toplevel
git branch --show-current
git remote -v
git log -1 --oneline
```

Do not scan every source file for edit markers unless an inherited file is actually being changed.

## Evidence before changes

Do not invent APIs, symbols, events, types, paths, prototype IDs, locale keys, resources, projects, or framework behavior.

Verify declarations only for symbols that the implementation will actually call or modify.

For a non-local symbol, verify the declaration, accessibility, namespace, owning project, caller project, and required project reference.

Do not inspect unrelated assemblies or dependency graphs after the required access has already been proven.

If required state is inaccessible and no supported extension point exists, stop and report the concrete declaration and access boundary. Do not use reflection or copy private implementation logic.

## Engine access

Do not modify anything inside `RobustToolbox/`, run commands inside the engine, move the submodule pointer, or treat engine internals as an implementation option unless the user explicitly asked for an engine change in their current request.

When content cannot reach something the engine owns, implement the smallest legitimate content-side extension point, or STOP and report the declaration, its access modifier, the involved assemblies, and the engine boundary that would need crossing. Then wait for the user. Propose the engine change; do not begin it.

Reading the engine to verify a signature is allowed and is not an engine change. Read-only validators that CI runs against content are allowed as well. Full rules: `.agents/rules/engine-boundaries.md`.

## Ownership and edit markers

Use either `// stopco-edit` or `// rat-edit` for local edits to existing inherited files. Both spellings are valid. Follow nearby usage and keep the same spelling within a pair. Leave new files and local `_Rat` paths unmarked. See [placement](.agents/rules/architecture-and-ownership.md#owner-local-paths) and [marker examples](.agents/rules/rat-edit-markers.md).

When a sync conflict must be resolved, compare base, current, incoming, and both sides' confirmed intent before merging semantically. A Ratgore marker records provenance, not an automatic winner: place it only on a line Ratgore wrote in the resolution, and preserve an unchanged incoming line's own marker. Escalate an ambiguous map, sprite, or other owner-sensitive conflict. Never blanket-resolve with `git checkout --ours/--theirs`, `-X ours`, or `-X theirs`, and never `git add -u` a path you did not read.

Never add, edit, remove, reorder, normalize, copy, or generate a line containing `SPDX-` in game code, resources, or configuration unless the user's current request provides the exact SPDX change. Agent instruction files under `.agents/`, `.claude/`, `.cursor/`, and `.codex/` carry no SPDX headers.

Determine marker requirements only for files that will actually be modified.

Do not scan or classify unrelated files.

## Localization

For changed localization entries, `en-US` is the structural source of truth.

Use `en-US` as the structural source. Update other locales only when requested or directly affected by a reported localization issue.

When Russian localization is in scope, use natural wording and do not use `THE(...)` or equivalent English grammar wrappers. Preserve existing Russian entries during English-only work.

Compare only the affected locale files and directly referenced keys. Do not enumerate the complete locale tree for a local correction.

## Implementation

Inspect the current implementation and nearby files before introducing a new abstraction.

Prefer the existing owner, system, component, prototype file, resource directory, locale file, test project, and extension point.

Do not create parallel managers, helpers, projects, fixtures, CI steps, resource hierarchies, or locale files when an existing owner already covers the requested behavior.

Validate client-originated requests on the server when the task crosses a trust boundary.

Keep compatibility-sensitive identifiers stable unless the user explicitly requests their migration.

## Verification

Use the smallest verification set covering the files actually changed.

Do not automatically run:

* `git submodule update --init --recursive`
* `dotnet restore`
* a full solution build
* all unit tests
* all integration tests
* both Debug and Release builds
* every linter
* every packaging check

For a local C# change, build the directly affected project.

For a test change, run the directly affected test project or filtered test.

For localization or prototype changes, run only the relevant validation when such a targeted command exists.

For documentation or agent-instruction changes, use `git diff --check`, `git diff --stat`, and final diff only unless executable behavior changed. When routing, links, or paths change, also validate the affected links and paths.

Always run:

```powershell
git diff --check
git diff --stat
```

Inspect the final diff for the files changed by the task.

Run full repository verification when explicitly requested, required by the applicable delivery gate, or needed to cover a concrete risk that targeted checks cannot address. Explain that risk before broadening; full verification is not the default for a local change and must not override an explicit task exclusion.

Do not include large successful build or test logs in model context. Preserve the command result and inspect only relevant warnings or failures.

When a command fails, narrow the output to the first actionable errors before further analysis.

## Delivery

For a requested PR, follow [PR branch and fork selection](.agents/rules/git-safety.md#pr-branch-and-fork-selection) and [PR media evidence](.agents/rules/review-and-handoff.md#pr-media-evidence). Do not commit review-only screenshots or generated evidence to the task branch.

Before reporting completion, verify only the surfaces touched by the task:

* changed files belong to the requested scope
* used symbols exist and are accessible
* requested localization files were updated
* no unrelated files were modified
* claimed verification commands actually ran
* the final diff matches the requested outcome

Do not claim checks that were not run.

Do not rewrite published history, discard user changes, remove untracked files, or perform destructive cleanup without explicit approval.
