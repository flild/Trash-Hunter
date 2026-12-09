# Следующая задача

Перед новой задачей применять общий Editor runner:
`AgentScripts/Verification/RunItemRoute.ps1` (правила — в
`docs/DEVELOPMENT.md`, «Надёжный runner маршрута Editor»). Для сквозного
маршрута у новой проверки должны быть parameterless `PrepareRoute`, `RunRoute`,
`RunResume`, `Restore`; избегать PowerShell JSON `--args`.

**ITM-280: исправление и ключевой маршрут завершены; остаётся только полная
приёмка визуальных кадров и подлинного fixture версии 27.**

Открыть [передачу](relay/item-models/HANDOFF.md), [план](relay/item-models/PLAN.md)
и [контекст](relay/item-models/CONTEXT.md). Использовать навык `relay`, один этап
на чат. ITM-070, ITM-110 и ITM-140 ожидают решений о появлении и показе серии.

ITM-280: модель, префаб, каталог, локализация и `CheckITM280` подготовлены.
Через Editor исправлены отсутствующие `LootVisualState.lightDirt` и `heavyDirt`
у `Toolbox.prefab` и экземпляра `toolbox-a`; исключение `SearchItem.Restore`
устранено. Route прошёл 33/33, resume — 7/7.
Цена ключа после ремонта согласована: 18 ₽ при базе 18 ₽, грязный 7 ₽,
вымытый 11 ₽. Play Mode остановлен, `CheckITM280.Restore` выполнен;
свежая консоль 0 ошибок/предупреждений. Play Mode остановлен, `Restore`
выполнен. Результаты сохранены в `Logs/ITM-280/result-route-final.json` и
`result-resume-final.json`.
[Реестр источников](sessions/2026-12-05-item-model-relay.md#источники).

При изменении обязательного состава первого двора проверить продолжение
навала версии 27. [Отчёт ITM-280](sessions/2026-12-09-itm280-wrench.md).
