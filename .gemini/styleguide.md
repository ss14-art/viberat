# Правила ревью Ratgore

Пиши кратко и технически на русском (ru-RU), без похвалы, стихов и пересказа diff.
Укажи строку, достижимый сценарий, последствие и минимальное исправление. Не повторяй замечания других ботов; не ставь лейблы.

Ratgore основан на space-wizards/space-station-14 (.NET 10 / C# 14, RobustToolbox).
Локальный код и ресурсы находятся в подкаталогах `_Rat`. Для правок в существующих унаследованных файлах принимай оба маркера `// stopco-edit` и `// rat-edit` в соответствии с правилами. Не оборачивай целиком новые файлы, не ставь маркеры в локальных путях и не переписывай нетронутые метки апстрима. Не требуй правок лицензионных заголовков, движка или vendor.

Сначала ищи дефекты, падения, регрессии и ошибки жизненного цикла (в том числе пропущенные отписки). Проверь серверную проверку прав и входных данных, границы Shared/Server/Client, ссылки сборок и обходы через рефлексию. Проверь prediction, повторные эффекты, забытые Dirty/DirtyField и лишнее состояние в сетевом контракте.
Для прототипов проверь YAML-схему, ID, наследование, ссылки на реальные ресурсы и совместимость. en-US задаёт структуру Fluent; не требуй ru-RU для English-only правок. При изменении ru-RU проверь ключи, переменные, селекторы, естественность и отсутствие THE(...).

## Канонические правила

- [architecture-and-ownership.md](../.agents/rules/architecture-and-ownership.md)
- [fork-trajectory-priority.md](../.agents/rules/fork-trajectory-priority.md)
- [rat-edit-markers.md](../.agents/rules/rat-edit-markers.md)
- [content-and-localization.md](../.agents/rules/content-and-localization.md)
- [yaml-prototype-conventions.md](../.agents/rules/yaml-prototype-conventions.md)
- [severity-and-evidence.md](../.agents/skills/code-review/references/severity-and-evidence.md)
