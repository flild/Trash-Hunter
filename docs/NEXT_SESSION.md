# Следующая задача: ENV-090 — интеграция мебели убежища и лавки

ENV-060 завершён на Blender-этапе. Перед началом прочитать `AGENTS.md`,
`docs/README.md`, `docs/PROJECT_STATE.md`, `docs/DEVELOPMENT.md` и
`docs/relay/blender-environment/{PLAN,CONTEXT,HANDOFF,FILES}.md`; сверить Git
status и подключённый Unity Editor.

Нужны верстак со свободной рабочей поверхностью, домашний шкаф/полка,
прилавок и шкаф товара; светильник включать только при основании в аудите.
Измеренные ENV-010 размеры: `Home` — Storage Cabinet 2,00 × 1,80 × 0,80 м,
Bench 2,35 × 0,90 × 0,85 м; `Trader` — Counter Base 3,00 × 0,90 × 0,75 м,
Counter Top 3,20 × 0,10 × 0,95 м, Stock Cabinet 1,50 × 2,00 × 0,65 м.
Сохранять доступность интерактивных точек и поверхностей. Размеры не объявлять
глобальной сеткой. Не менять сцены и маркеры `SecondYard`.

ENV-050 завершён в Blender: `WorkshopFacade` содержит 31 меш, round-trip
подтвердил UV и material slots у всех; Unity import и размещение остаются
интеграции ENV-080. Фасадная ширина 8 м в ENV-050 — допущение отдельного ассета,
не утверждённый проектный стандарт. [Отчёт ENV-050](sessions/2026-12-02-env-050-workshop-facade.md) ·
[Передача](relay/blender-environment/HANDOFF.md) · [Очередь](relay/blender-environment/PLAN.md).

Четыре готовых ассета прошли source/FBX round-trip: `HomeWorkbench` 12 mesh,
2,35 × 0,90 × 0,85 м; `HomeStorageCabinet` 11 mesh, 2,00 × 0,80 × 1,80 м;
`TraderCounter` 7 mesh, 3,20 × 0,95 × 0,95 м; `TraderStockCabinet` 11 mesh,
1,50 × 0,65 × 2,00 м. У всех проверены UV, material slots и имена mesh.
Preview осмотрен. Unity Editor оставлен остановленным; игровые сцены не менялись.
Подробности: [отчёт ENV-060](sessions/2026-12-02-env-060-furniture.md).
**Готовый промпт нового чата:** «Продолжи ENV-090 в
`F:\\UnityProjects\\Trash-Hunter`: прочитай `AGENTS.md`,
`docs/NEXT_SESSION.md`, `docs/PROJECT_STATE.md`, `docs/DEVELOPMENT.md` и
`docs/relay/blender-environment/{PLAN,CONTEXT,HANDOFF,FILES}.md`. Используй
прошедшие round-trip ассеты ENV-060, импортируй их только через Unity Editor,
настрой URP-материалы/простые коллайдеры и замени мебельные блок-ауты в Home и
Trader, сохранив интерактивные точки. Не меняй `SecondYard` без основания».
`SecondYard`; обнови документы и handoff по фактическим проверкам».