# Передача на I-280

**I-270 завершён** 28 ноября 2026. Следующий этап — **I-280**, статус `todo`.
Корень Git и Unity — `F:\UnityProjects\Trash-Hunter`, ветка `main`. На старте
дерево было чистым на `cc40643`. Результат и передача сохранены локальным
коммитом `I-270 Add trader dialogue window`. Незавершённых изменений по
I-270 и ожидаемых ответов владельца нет.

## Результат и проверка I-270

- F у старьёвщика открывает [окно uGUI](../../Assets/TrashHunter/Runtime/Ui/TraderDialogueView.cs)
  из списка вещей. Две справочные темы открываются мышью и клавиатурой,
  возврат восстанавливает фокус на теме, выход возвращает к вещам.
- [Окно](../../Assets/TrashHunter/Content/Search/Prefabs/SearchHud.prefab) использует
  общий HUD. [Trader](../../Assets/TrashHunter/Scenes/Trader.unity) содержит один
  EventSystem. [SettlementSession](../../Assets/TrashHunter/Runtime/World/SettlementSession.cs)
  выделяет режим разговора. Поручение, предъявление и наводка пока доступны
  на прежних экранах J, P и G.
- `script recompile_status` вернул `completed` без ошибок.
  `script run` со [сценарием](../../AgentScripts/Verification/VerifyTraderDialogue.cs)
  прошёл 21 проверку на RU и 21 на EN. Проверены реальные события ввода,
  границы длинного ответа, прокрутка, возврат к управлению и отсутствие
  записи автослота. Кадры и отдельные слоты находятся в `Logs/I-270/`.
  Итоговая консоль — 0 ошибок и 0 предупреждений. Editor в Edit Mode,
  временные настройки восстановлены.
- Команды, измерения и охват приведены в [отчёте I-270](../sessions/2026-11-28-i270-trader-dialogue-window.md).
  За рамками свежей проверки — Windows Player, ручной проход и другие
  разрешения Game View.

## Следующий этап

Прочитать [задание I-280](../NEXT_SESSION.md), [план](PLAN.md), [контекст](CONTEXT.md),
[бэклог](../BACKLOG.md#декабрь-2026) и [отчёт I-260](../sessions/2026-11-28-i260-dialogue-executor.md).
Первое действие — сопоставить обработчики J и P, `DialogueExecutor.TrySelect`
и `TradeCounter.Present` с текущими вариантами `TraderDialogueView.Open`.
Перенести предложение и предъявление РП-07. Учитывать первую продажу,
принятие поручения и однократное открытие контакта. Тема домашней метки
запланирована на I-290.
