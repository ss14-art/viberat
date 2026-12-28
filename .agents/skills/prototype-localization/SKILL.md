---
name: prototype-localization
description: Maintain English prototype localization and requested Russian overrides.
---
# prototype-localization

## Когда применять

Use for player-visible prototype text, including prototype-driven UI labels; use localization-in-code as well when code/UI resolves the key.

## До изменения

Trace prototype field to its English source (FTL or YAML), including inherited fields, overrides and nearby family keys.
Search prototype IDs, current and alternative keys, and nearby family keys; use the existing English owner file.

## Правила и границы

English is the structural source. Preserve key variables, attributes, selectors and semantic literals.

Use `en-US` as the structural source. Update other locales only when requested or directly affected by a reported localization issue.

Keep English text sourced from YAML in YAML. Put its Russian override in a same-named FTL file for that prototype family and module. If the English key is already in FTL, mirror its relative path and ordering. Use natural Russian without THE wrappers.

### Source ledger

Claim: Keep existing English Fluent contracts. Do not duplicate literal English entity text from YAML when adding a Russian translation.
Source: Root `AGENTS.md` and `.agents/rules/content-and-localization.md`.
Source type: Ratgore
Source snapshot reference (verify against the current checkout): `66cf1fb0a7`
Volatility: branch-bound
Recheck trigger: Changing localization policy, FTL ownership, or prototype-resource layout.

### Minimal examples

Correct: resolve the prototype field to its English source before translating. Prohibited: add unrelated Russian entries without a request. Stop: report unknown field/key inheritance contract.

## Выбор подхода

Keep prototype text in the owner locale contract; route direct presentation text to localization-in-code.

## Антипаттерны

Do not expose prototype IDs, break inherited overrides, or leave stale locale keys after a field/key change.

## Проверка

Check field/key/English source chain, inherited text, stale references and final contract; run targeted validation only when available.
Do not require restore, Release build or global YAML lint for FTL-only work.

## References

- [Prototype localization checklist](references/prototype-locale-checklist.md): Read this when adding or changing player-visible prototype text, inherited prototype text, or prototype-driven UI labels.
