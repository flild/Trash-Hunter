# I-350 · Текущая сюжетная цель в HUD

Взять I-350 по [текущей передаче](relay/HANDOFF.md). Сверить
[инструкции проекта](../AGENTS.md), Git, [бэклог декабря](BACKLOG.md#декабрь-2026)
и [контекст](relay/CONTEXT.md). Прочитать официальный навык Unity по UI.

Изучить [контракт журнала](ARCHITECTURE.md#данные-журнала-i-330),
[SearchHud](../Assets/TrashHunter/Runtime/Ui/SearchHud.cs),
[SearchSession](../Assets/TrashHunter/Runtime/Search/SearchSession.cs)
и [проверку I-340](sessions/2026-11-30-i340-journal-window.md).

Показать краткую текущую сюжетную цель в игровом HUD. Проверить
смену цели, отсутствие преждевременного раскрытия сведений и читаемость
рядом с подписью предмета и при работе с инвентарём. Источник ключа цели —
`GameState.ReadJournal()`. Начать с проверки текущего HUD и состояний, в
которых он скрывает подсказки.
