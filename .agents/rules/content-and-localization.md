Store content in the resource root declared by its owner. Base resources belong in root `Resources`. Ratgore resources use the matching `_Rat` subtree.

## Player-visible text

Player-facing prose MUST use localization; do not substitute raw enum names, prototype IDs, component names, exception messages, or internal validation details for user-facing wording. A permission-checked diagnostic/admin interface may display technical IDs as data when its intended contract requires them; this does not permit exposing secrets, unauthorized state, or internal exceptions to players.

## Discover before placement

Before editing localization:

1. inspect only the affected owner-local `en-US` file
2. search exact, old, alternative, and proposed keys
3. identify the existing file for the same UI, system, prototype family, or feature
4. inspect `ru-RU` only when Russian is explicitly requested, or the issue is Russian-specific
5. create a file only when no existing file is a valid owner

Preserve exact directories, leading underscores, casing, grouping, and relative paths. Never derive a path from a module name without inspecting the repository.

## English is structurally canonical

`en-US` defines:

- the key set
- key names
- message order
- section order
- required attributes
- variable names
- selector structure
- relative file paths

Use `Resources/Locale/en-US/_Rat/` for local English entries. The Russian locale is currently absent. Missing `ru-RU` files alone are not defects. When Russian localization is requested, check the loaded cultures and place local translations under `Resources/Locale/ru-RU/_Rat/`. For a concrete entity, cover each available name and description with a nonblank translation. Verify runtime loading separately from file placement.

When Russian is in scope, preserve the existing English Fluent contract.
For plain entity names, descriptions and suffixes already sourced from prototype
YAML, keep English in YAML and add only the Russian Fluent override. Do not copy
the YAML text into `en-US`. Name the Russian FTL after the source YAML and place it with the same prototype family and module (do not dump bulk `ru-RU` overrides into a single catch-all `names.ftl`); preserve established repository terminology. When a key already has an English FTL file, mirror that file's relative path instead.



Removing, renaming, moving, or reordering English localization does not require an automatic Russian edit. Search code, XAML, prototypes, maps, and the affected English file for stale references after renames or removals.

A Russian-only wording fix is in scope when requested or when it addresses the reported Russian-specific defect.

Do not treat missing or stale Russian entries as defects during English-only work unless they cause the reported issue.

## Translation quality

When Russian is in scope, write natural Russian for the actual context. Preserve meaning, variables, markup, and control hints rather than English word order; pass limits/timers/keybinds via Fluent variables instead of hardcoding them in strings, avoid spaces in `LocId` fields (e.g. `FoodRecipePrototype.name`), and provide `marking-<Id>-<state>` keys for marking palette channels.

When Russian is in scope, do not add `THE(...)`, article wrappers, or equivalent English grammar markers to Russian strings.

Check long Russian text in constrained UI controls when Russian is in scope. Fix layout rather than silently removing meaning.

## Module paths and duplicates

Before creating a module FTL file, check the candidate path against the root locale path and directly relevant module paths. A module MUST NOT depend on shadowing a core or foreign-module file.

When a duplicate-key check is needed, search the exact key in the resource roots that can load it. Do not enumerate or search unrelated locale trees.

## Runtime culture behavior

Do not store localized output in persistent, network, or authoritative state. Resolve text at the presentation boundary. Long-lived controls must refresh on `DynamicLocalizationManager.CultureChanged` (`EnteredTree`/`ExitedTree`; `ILocalizationManager` exposes no event) and clean up subscriptions.

## Verification

Inspect the affected FTL file, exact key references, and FTL diff. Run a targeted localization validator only if the repository provides one. Do not run full builds, YAML linting, or dependency restore for an FTL-only change by default. Run `git diff --check`.
