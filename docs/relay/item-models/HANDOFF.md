# Передача эстафеты интеграции готовых моделей

Корень `F:\UnityProjects\Trash-Hunter`, ветка `main`. На старте ITM-440
дерево было чистым, HEAD `1980e74`. Этап завершён, незаконченных изменений
и вопросов по огнетушителю нет. Сверить `git status --short` и
`git log -1 --oneline` перед работой.

## ITM-440 · done · 13.12.2026

В мастерских появилась находка `fire-extinguisher-a`. За управление отвечают
SearchSession и SettlementSession, за временную пену — FoamSpray.
[Решение C-149](../../design/ART_DIRECTION.md#огнетушитель) ·
[Отчёт и файлы](../../sessions/2026-12-13-itm440-fire-extinguisher.md) ·
[Журналы](FILES.md).

Unity 6000.6.9f1. Выполнены `script recompile`, `script recompile_status`,
`script run` с `AuthorFireExtinguisher.Install` и `CheckExtinguisherPile.Run`.
Из 32 партий огнетушитель найден в семи. Проверены размер партии и границы
проходов. Итоговый `AgentScripts/Verification/RunItemRoute.ps1 -Check CheckITM440 -RunTimeoutSeconds 100`
на RU прошёл 37 проверок за 1 664 кадра и 26 за 539 кадров после загрузки
того же слота. Проверены осмотр, поясная сумка, запас, верстак, пена во
всех трёх сценах, исчезновение и повторное применение, продажа за 16 ₽
и сохранение двух цветов краски. Просмотрены кадры. В Console нет новых
ошибок, Play Mode остановлен, настройки восстановлены. EN проверен по ключам.
Windows Player, старые слоты и ручной прогон не запускались.

## Следующая задача · ITM-450 · todo

Прочитать [NEXT_SESSION](../../NEXT_SESSION.md), [план](PLAN.md),
[контекст](CONTEXT.md) и [реестр](../../sessions/2026-12-05-item-model-relay.md#источники).
Сначала проверить исходник пустой канистры и лицензию Industrial Props,
габариты и переноску. Согласовать с владельцем место появления и действие
по C-134 до авторинга. ITM-450 не начат. ITM-070, ITM-110 и ITM-140 остаются
[открытыми](CONTEXT.md#открытые-решения). Отдельная эстафета ожидает
[GP-030](../gameplay/HANDOFF.md#gp-030--todo).
