---
name: module-architecture
description: Prove repository ownership, module ownership, assembly boundaries, edit-marker rules, extension points, and test placement.
---

# module-architecture

## Когда применять

Use when a change crosses ownership, inherited paths, assemblies, project references, resource roots, modules, tests, or engine boundaries.

## До изменения

Verify repository identity/remotes/branch only for ownership, inherited-path, synchronization, automation, project-reference, or module-boundary changes. Determine the owner from the target project/resource path, `SpaceStation14.slnx`, applicable owner guide, and actual declarations. Identify caller/target assemblies, accessibility, reference direction, existing infrastructure, and applicable marker boundary.

## Правила и границы

- Choose the destination through the [owner-local placement table](../../rules/architecture-and-ownership.md#owner-local-paths), including same-assembly partials and infrastructure exceptions; choose markers afterwards.
- Use either `// stopco-edit` or `// rat-edit` for local edits to existing inherited files. Both spellings are valid. Follow nearby usage and keep the same spelling within a pair. Leave new files and local `_Rat` paths unmarked.
- Check `.agents/rules/fork-trajectory-priority.md` before editing inherited files.
- Choose Shared for replicated/prediction-safe contracts, Server for authority/hidden state, Client for presentation/UI, and Resources for data. Do not choose a layer to bypass access.
- Verify target/caller assemblies, access modifiers, and reference direction. Never add base-to-module or Shared-to-Client/Server references, or a module-to-module reference merely to compile.
- When a member is inaccessible, find the smallest public extension point or stop with the boundary. Do not use reflection or copy private implementation.
- Reuse existing projects, owner tests, fixtures, CI steps, manifests where applicable, managers, systems, events, services, and resource roots before creating infrastructure.

### Source ledger

Claim: Ratgore code belongs in `Content.Shared/_Rat/`, `Content.Server/_Rat/` or `Content.Client/_Rat/` according to its runtime layer. Put resources under `Resources/Prototypes/_Rat/`, `Resources/Textures/_Rat/`, `Resources/Audio/_Rat/`, `Resources/Maps/_Rat/` or `Resources/Locale/<culture>/_Rat/` as appropriate. Create the relevant directory on first use.
Source: Root `AGENTS.md`, `SpaceStation14.slnx`, current project/resource tree, and current test project files.
Source type: Ratgore
Source snapshot reference (verify against the current checkout): `66cf1fb0a7`
Volatility: branch-bound
Recheck trigger: Changing project layout, module catalog, resource roots, or test project ownership.

### Minimal examples

Correct: choose Server for hidden authority and Client for presentation. Prohibited: add a reference to bypass access. Stop: report an inaccessible member and required public extension point.

## Выбор подхода

Prefer an owner-local Ratgore path for Ratgore-only behavior. For a sync-trajectory change, use the smallest inherited path and marker-correct block. Build/test only the existing owner project (`Content.Tests` or `Content.IntegrationTests` when it owns coverage), never assume a separate Ratgore integration project exists.

## Антипаттерны

- Do not inspect repository identity for a routine owner-local edit, or create a reference solely to reach inaccessible code.
- Do not add redundant markers to owner-local paths, foreign markers to Ratgore work, or broad formatting cleanup to inherited files.
- Do not create a parallel project/service/test fixture when the owner already covers it.

## Проверка

Confirm owner path, marker placement where applicable, assembly direction/access, existing test owner, and final changed paths. Use the [testing matrix](../testing/references/testing-matrix.md) for changed assembly/load boundaries; a successful compile alone does not establish sandbox compatibility.

## References

- [Dependency direction](references/dependency-direction.md): Read this when selecting an assembly, adding a project reference, or evaluating a cross-layer dependency.
- [Repository map](references/repository-map.md): Read this when locating an owner, runtime project, resource root, test project, or engine boundary.
