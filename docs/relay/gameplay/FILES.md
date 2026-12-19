# Учёт файлов эстафеты GP

Корень проекта — `F:\UnityProjects\Trash-Hunter`. Уборка только по команде
владельца «заверши эстафету». Автоматическое удаление не запрошено.
До подготовки 12 декабря 2026 года каталог этой эстафеты отсутствовал.

## Временные файлы

| Путь от корня | Назначение |
|---|---|
| docs/relay/gameplay/PLAN.md | Очередь GP и критерии |
| docs/relay/gameplay/CONTEXT.md | Контекст и открытые решения |
| docs/relay/gameplay/HANDOFF.md | Передача между чатами |
| docs/relay/gameplay/FILES.md | Этот перечень, удаляется последним |
| Logs/GP010/ContainerSearch/slot.json | Начатая вылазка версии 40 для проверки продолжения |
| Logs/GP010/ContainerSearch/slot.lock | Файл блокировки тестового слота Unity, не трогать во время работы |
| Logs/GP010/SecondYard/slot.json | Начатая вылазка версии 8 для проверки продолжения |
| Logs/GP010/SecondYard/slot.lock | Файл блокировки тестового слота Unity, не трогать во время работы |
| Logs/GP030/pile-samples.json | Свежая выборка трёх дворов по текущему генератору |

## Что сохранить

Существующие `AGENTS.md`, `docs/README.md`, `docs/PROJECT_STATE.md`,
`docs/NEXT_SESSION.md`, `docs/BACKLOG.md`, `docs/DECISIONS.md`,
`docs/DEVELOPMENT.md`, `docs/ARCHITECTURE.md`, все документы дизайна и
отдельная эстафета в `docs/relay/item-models/` остаются в проекте.
Сохранять тестовые фикстуры GP-010 и `gp070-departure.json` в AgentScripts/Fixtures и проверки в
AgentScripts/Verification. Вывод штатного runner в Logs/ItemRoutes в Git не входит.
Новые постоянные документы — `docs/design/FUTURE_RELAYS.md` и
`docs/sessions/2026-12-12-gameplay-relay.md`. Сохранять также отчёты этапов.

Перед уборкой перенести решения, ограничения, результаты проверок и остаток
в постоянные документы, обновить ссылки и следующую задачу. Сверить список
с Git. Каталог целиком и файлы других эстафет не удалять.
