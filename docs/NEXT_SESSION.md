# I-300 · Сюжетные данные первой главы

Взять один этап по [текущей передаче](relay/HANDOFF.md). Сверить
[инструкции проекта](../AGENTS.md), состояние Git,
[бэклог декабря](BACKLOG.md#декабрь-2026), [контекст](relay/CONTEXT.md)
и [проверку I-290](sessions/2026-11-29-i290-home-tag-dialogue.md).

Первое действие — выписать факты, условия и переходы первой главы по
[GameState](../Assets/TrashHunter/Runtime/Run/GameState.cs),
[RunSnapshot](../Assets/TrashHunter/Runtime/Run/RunSnapshot.cs),
[TraderDialogue](../Assets/TrashHunter/Resources/TraderDialogue.json)
и [правилам улик](design/STORY.md). Сопоставить их с загрузкой автослота
в [SaveSlot](../Assets/TrashHunter/Runtime/Run/SaveSlot.cs).

Вынести условия, факты и переходы первой главы в сюжетные данные.
Проверить, что осмотр подтверждает только прочитанную сторону, а
автослот формата 6 продолжает с теми же фактами. Редактор сюжетных
данных предусмотрен отдельным этапом I-310.
