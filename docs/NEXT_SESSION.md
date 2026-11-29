# I-320 · Проверка сюжетных данных до запуска

Взять один этап по [текущей передаче](relay/HANDOFF.md). Сверить
[инструкции проекта](../AGENTS.md), Git, [бэклог декабря](BACKLOG.md#декабрь-2026),
[контекст](relay/CONTEXT.md) и
[отчёт I-310](sessions/2026-11-29-i310-story-episode-editor.md).

Сначала прочитать [контракт данных](ARCHITECTURE.md#сюжетные-данные-первой-главы-i-300),
[парсер фактов](../Assets/TrashHunter/Runtime/Run/StoryCatalog.cs),
[парсер тем](../Assets/TrashHunter/Runtime/World/DialogueCatalog.cs) и
[проверки при записи редактора](../Assets/TrashHunter/Editor/StoryEpisodeDocument.cs).

На намеренно испорченной копии найти повтор ID, отсутствующий переход
и недостижимый шаг до запуска игры. В сообщениях указать эпизод и запись.
Сверить диагностику со штатными данными и контрактом формата 6.
