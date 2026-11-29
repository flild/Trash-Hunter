# Передача на I-300

**I-290 завершён** 29 ноября 2026. Следующий этап — **I-300**, статус `todo`.
Корень Git и Unity — `F:\UnityProjects\Trash-Hunter`, ветка `main`, исходный
коммит `35bdb32` (I-280). На старте Git показывал `M` для
`ProjectSettings/ProjectSettings.asset`. Его рабочее содержимое совпадает с
индексом по хешу `d39916ebeccc859e06cd3ad7276bb314e6d6a43e`. Файл исключён из
изменений этапа. Изменения и передача входят в локальный коммит
`I-290 Add house tag topic to trader dialogue`. Ожидаемых ответов владельца
и незавершённых изменений по I-290 нет.

## Результат и проверка I-290

- В [SettlementSession](../../Assets/TrashHunter/Runtime/World/SettlementSession.cs)
  наводка переведена с G в окно F. Оба факта с метки открывают тему.
  Подтверждение записывает `StoryFact.Lead` через `DialogueExecutor.TrySelect`.
  После записи или загрузки в теме можно перечитать указание на двор мастерских.
- [VerifyDialogueExecutor](../../AgentScripts/Verification/VerifyDialogueExecutor.cs)
  через Pipeline `script run` проверил РП-07 → метка и метка → РП-07 на RU.
  На EN проверен порядок метка → РП-07 и границы подписей. Каждый прогон
  прошёл 24 проверки выбора и 12 при продолжении, включая выход во второй двор.
- [VerifyChapterEvidence](../../AgentScripts/Verification/VerifyChapterEvidence.cs)
  через `script run` прошёл 21 + 25 + 12 проверок на RU. Тема отсутствует после
  чтения одной стороны. Чтение второй открывает тему даже без метки в запасе.
  Проверены переход во второй двор и продолжение с тем же кассетником.
- `script recompile_status` завершён без ошибок. `console status` вернул
  0 ошибок и 0 предупреждений. Editor 6000.6.9f1 в Edit Mode. Переопределения
  запуска, локали, слота и фонового режима восстановлены. Результаты находятся
  в `Logs/I-290/`, команды и ограничения — в [отчёте I-290](../sessions/2026-11-29-i290-home-tag-dialogue.md).

Свежие прогоны выполнены в Editor. Windows Player, полный перезапуск
Editor, ручная проверка и другие размеры Game View остаются вне этого прогона.

## Следующий этап

Прочитать [задание I-300](../NEXT_SESSION.md), [план](PLAN.md),
[контекст](CONTEXT.md), [бэклог](../BACKLOG.md#декабрь-2026) и
[правила улик](../design/STORY.md). Начать с сопоставления
`GameState.ReadHeldEvidence`, `ReadStockEvidence` и `AskAboutBatch`
с `RunSnapshot.story`, загрузчиком `SaveSlot` и предикатами тем.
Перенести правила первой главы в сюжетные данные и проверить загрузку
слота формата 6 с тем же состоянием, включая одну прочитанную сторону.
