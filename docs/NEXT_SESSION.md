# ENV-060: мебель убежища и лавки

Продолжить Blender-эстафету окружения следующим ID — ENV-060. Прочитать
`AGENTS.md`, `docs/README.md`, `docs/PROJECT_STATE.md`, `docs/DEVELOPMENT.md` и
`docs/relay/blender-environment/{PLAN,CONTEXT,HANDOFF,FILES}.md`. Перед началом
сверить Git status, реальные сцены, имеющиеся модели и локальные инструкции.

По плану нужны верстак со свободной рабочей поверхностью, домашний шкаф/полка,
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

**Готовый промпт нового чата:** «Продолжи Blender-эстафету окружения в
`F:\\UnityProjects\\Trash-Hunter` с ENV-060 — мебель убежища и лавки. Прочитай
`AGENTS.md`, `docs/NEXT_SESSION.md` и
`docs/relay/blender-environment/{PLAN,CONTEXT,HANDOFF,FILES}.md`; сверь Git,
сцены и готовые ассеты. Сохрани все прежние изменения. Не меняй Unity-сцены и
маркеры `SecondYard`; обнови документы и передачу по фактическим проверкам».