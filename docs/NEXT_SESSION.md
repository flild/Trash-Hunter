# I-290 · Тема домашней метки

Взять один этап по [текущей передаче](relay/HANDOFF.md). Сверить
[инструкции проекта](../AGENTS.md), состояние Git, [бэклог декабря](BACKLOG.md#декабрь-2026),
[контекст](relay/CONTEXT.md) и [отчёт I-280](sessions/2026-11-28-i280-turntable-dialogue.md).

Первое действие — сопоставить `ShowLead` и ветку G в
[SettlementSession](../Assets/TrashHunter/Runtime/World/SettlementSession.cs)
с темой `trader-home-tag` в
[TraderDialogue.json](../Assets/TrashHunter/Resources/TraderDialogue.json)
и [правилами улик](design/STORY.md).

После чтения обеих сторон метки дать игроку выбор между темой РП-07 и вопросом
о номере партии в окне по F. Наводка открывает второй двор. Пройти обе
очередности из одного входа в разговор и проверить продолжение из автослота.
Обновить очередь и передачу по результату I-290.
