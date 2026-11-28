# Передача на I-290

**I-280 завершён** 28 ноября 2026. Следующий этап — **I-290**, статус `todo`.
Корень Git и Unity — `F:\UnityProjects\Trash-Hunter`, ветка `main`. На старте
дерево было чистым на `d44c01e`. Изменения этапа и передача входят в локальный
коммит `I-280 Move RP-07 request into trader dialogue`. Незавершённых изменений
по этапу и ожидаемых ответов владельца нет.

## Результат и проверка I-280

- У старьёвщика F открывает тему РП-07. Ответ зависит от первой продажи,
  принятия, наличия экземпляра и завершения поручения. Отдельные экраны J и P
  у старьёвщика заменены темой. J дома и на вылазке показывает активное условие.
- [SettlementSession](../../Assets/TrashHunter/Runtime/World/SettlementSession.cs)
  передаёт подтверждения в `DialogueExecutor.TrySelect` и
  `TradeCounter.Present`. [TraderDialogueView](../../Assets/TrashHunter/Runtime/Ui/TraderDialogueView.cs)
  показывает кнопку только для доступного действия. При предъявлении
  экземпляр остаётся в запасе, контакт открывается один раз.
- Unity Editor 6000.6.9f1 завершил `script recompile_status` без ошибок.
  `script eval` со [сценарием](../../AgentScripts/Verification/VerifyTraderTurntable.cs)
  прошёл 39 + 30 + 8 проверок на каждой локали в трёх Play-сессиях.
  `script run` прошёл 21 проверку окна, 15 исполнителя и 40 торговли на RU.
  Консоль после исходного курсора 13 без новых записей. Editor в Edit Mode,
  временные настройки восстановлены. Автослоты и результаты — в `Logs/I-280/`.
- [Отчёт I-280](../sessions/2026-11-28-i280-turntable-dialogue.md) содержит
  команды и охват. Windows Player, полный перезапуск Editor, другие размеры
  Game View и ручной проход за рамками свежего прогона.

## Следующий этап

Прочитать [задание I-290](../NEXT_SESSION.md), [план](PLAN.md), [контекст](CONTEXT.md)
и [бэклог](../BACKLOG.md#декабрь-2026). Первое действие — сопоставить
`SettlementSession.ShowLead` и ветку G с условием `trader-home-tag` в
[TraderDialogue.json](../../Assets/TrashHunter/Resources/TraderDialogue.json).
После чтения обеих сторон метки добавить вопрос о номере партии в окно F.
Пройти оба порядка тем, проверить наводку на второй двор и продолжение.
