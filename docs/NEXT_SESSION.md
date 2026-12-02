# ENV-060: исправление round-trip мебели убежища и лавки

Завершить незакрытый Blender-этап ENV-060. Прочитать
`AGENTS.md`, `docs/README.md`, `docs/PROJECT_STATE.md`, `docs/DEVELOPMENT.md` и
`docs/relay/blender-environment/{PLAN,CONTEXT,HANDOFF,FILES}.md`. Перед началом
сверить Git status, реальные сцены, имеющиеся модели и локальные инструкции.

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

В текущей сессии созданы четыре каталога ENV-060, но round-trip подтвердил
старые имена mesh и неверные bounds: верстак 2,35 × 0,952 × 0,85 м;
шкаф 1,96 × 0,812 × 1,76 м; прилавок 3,20 × 0,95 × 0,782 м;
шкаф товара 1,44 × 0,64 × 1,94 м. Не использовать эти FBX в Unity.
В открытой Blender-сцене возникли дубли ENV060-коллекций; не удалять их и не
сохранять сцену. Повторить производство в чистом background Blender процессе,
проверить изолированные `.blend` и FBX по фактическим bounds, UV и material slots.
Unity Editor 6000.6.9f1 оставлен остановленным; игровые сцены не менялись.
Подробности: [частичный отчёт ENV-060](sessions/2026-12-02-env-060-furniture-partial.md).

**Готовый промпт нового чата:** «Заверши Blender-этап ENV-060 в
`F:\\UnityProjects\\Trash-Hunter`: прочитай
`AGENTS.md`, `docs/NEXT_SESSION.md` и
`docs/relay/blender-environment/{PLAN,CONTEXT,HANDOFF,FILES}.md`; сверь Git,
сцены и четыре частичных ассета. Пересоздай/исправь мебель в чистом Blender,
проверь round-trip FBX bounds, UV и material slots. Не используй нынешние FBX,
не удаляй дубли в открытой ENV-050 сцене и не меняй Unity-сцены или маркеры
`SecondYard`; обнови документы и handoff по фактическим проверкам».