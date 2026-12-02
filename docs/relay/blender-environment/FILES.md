# Реестр временных файлов Blender-эстафеты окружения

Корень проекта: `F:\UnityProjects\Trash-Hunter`. Уборка только по отдельной
команде владельца. Этот список не управляет активной Unity-эстафетой или
старыми моделями.

## Документы и постоянные результаты — сохранять

| Путь относительно корня | Назначение |
|---|---|
| docs/relay/blender-environment/PLAN.md | План и критерии новой очереди |
| docs/relay/blender-environment/CONTEXT.md | Ограничения и решения |
| docs/relay/blender-environment/HANDOFF.md | Передача этапа |
| docs/relay/blender-environment/FILES.md | Этот реестр, удалять последним |
| docs/sessions/2026-12-02-env-020-concrete-wall-kit.md | Постоянный отчёт завершённого этапа ENV-020 |
| Assets/TrashHunter/Content/Models/ConcreteWallKit/Source/ConcreteWallKit.blend | Постоянный Blender-исходник бетонного набора |
| Assets/TrashHunter/Content/Models/ConcreteWallKit/Export/*.fbx | Постоянные FBX трёх ENV-020 модулей |
| Assets/TrashHunter/Content/Models/ConcreteWallKit/Materials/*.materials.json | Постоянные манифесты ENV-020 |
| docs/sessions/2026-12-02-env-030-door-floor-kit.md | Постоянный отчёт завершённого этапа ENV-030 |
| Assets/TrashHunter/Content/Models/DoorFloorKit/Source/DoorFloorKit.blend | Постоянный Blender-исходник двери и модулей пола ENV-030 |
| Assets/TrashHunter/Content/Models/DoorFloorKit/Export/DoorFloorKit.fbx | Постоянный FBX ENV-030 с отдельными объектами комплекта |
| Assets/TrashHunter/Content/Models/DoorFloorKit/Materials/DoorFloorKit.materials.json | Постоянный манифест материалов ENV-030 |
| docs/sessions/2026-12-02-env-040-roll-off-container.md | Постоянный отчёт завершённого Blender-этапа ENV-040 |
| Assets/TrashHunter/Content/Models/RollOffContainer/Source/RollOffContainer.blend | Постоянный Blender-исходник контейнера ENV-040 |
| Assets/TrashHunter/Content/Models/RollOffContainer/Export/RollOffContainer.fbx | Постоянный FBX контейнера ENV-040 |
| Assets/TrashHunter/Content/Models/RollOffContainer/Materials/RollOffContainer.materials.json | Постоянный манифест материалов ENV-040 |
| Assets/TrashHunter/Content/Models/RollOffContainer/Source/RollOffContainer.blend1 | Blender backup предыдущей версии исходника; сохранён как резерв, автоматической уборке не подлежит |
| docs/sessions/2026-12-02-env-050-workshop-facade.md | Постоянный отчёт Blender-этапа ENV-050 |
| Assets/TrashHunter/Content/Models/WorkshopFacade/Source/WorkshopFacade.blend | Постоянный Blender-исходник фасада мастерской ENV-050 |
| Assets/TrashHunter/Content/Models/WorkshopFacade/Export/WorkshopFacade.fbx | Постоянный FBX фасада мастерской ENV-050 |
| Assets/TrashHunter/Content/Models/WorkshopFacade/Materials/WorkshopFacade.materials.json | Постоянный манифест материалов ENV-050 |
| docs/sessions/2026-12-02-env-060-furniture.md | Постоянный отчёт завершённого Blender-этапа ENV-060 |
| docs/sessions/2026-12-02-env-060-furniture-partial.md | Исторический отчёт частичного результата ENV-060; не является текущим статусом |
| Assets/TrashHunter/Content/Models/HomeWorkbench/ | Постоянный ассет ENV-060, подключён в ENV-090 |
| Assets/TrashHunter/Content/Models/HomeStorageCabinet/ | Постоянный ассет ENV-060, подключён в ENV-090 |
| Assets/TrashHunter/Content/Models/TraderCounter/ | Постоянный ассет ENV-060, подключён в ENV-090 |
| Assets/TrashHunter/Content/Models/TraderStockCabinet/ | Постоянный ассет ENV-060, подключён в ENV-090 |
| AgentScripts/Authoring/AuthorSettlementFurniture.cs | Воспроизводимый авторинг и проверка сохранённой расстановки ENV-090 |
| docs/sessions/2026-12-02-env-090-settlement-furniture.md | Постоянный отчёт ENV-090 |

- `docs/relay/PLAN.md`, `CONTEXT.md`, `HANDOFF.md`, `FILES.md` принадлежат
  активной Unity-эстафете.
- `docs/design/BLENDER_MODELS.md`, `docs/design/ART_DIRECTION.md`,
  `docs/DEVELOPMENT.md` и отчёты `docs/sessions/` — документация проекта.
- Игровые исходники моделей, экспортёр `AgentScripts/Blender/export_asset.py`,
  сцены и созданные в будущем ассеты окружения — результаты, не временные файлы.

## Позднее добавлять только новые вспомогательные файлы

До создания временного скрипта, тестовой копии сцены, слота или кадра добавить
точный относительный путь и назначение. Не считать файл временным по имени,
расширению или расположению. Постоянные ассеты не удалять при уборке.

| Путь относительно корня | Назначение |
|---|---|
| Logs/ENV-010/InspectEnvironmentScenes.cs | Временный read-only аудит иерархий, рендер-габаритов и коллайдеров четырех сцен через Editor; удалить после фиксации результатов |
| Logs/ENV-010/InspectOpenSceneSetup.cs | Временное read-only подтверждение открытого Editor scene setup после аудита; удалить после фиксации результатов |
| Logs/ENV-010/InspectSceneHierarchy.cs | Временный read-only аудит иерархий и позиций входов/выходов/точек SV-17; удалить после фиксации результатов |
| Logs/ENV-010/audit-report.txt | Не использовать: пустой/непроверенный отчёт прежней неудачной попытки; файл не был источником выводов |
| Logs/ENV-010/audit.json | Не использовать: непроверенный результат прежней неудачной попытки; файл не был источником выводов |
| Logs/ENV-040/inspect_rolloff.py | Одноразовая read-only инвентаризация сохранённого Blender-исходника, сцены и bounds; удалить после завершения ENV-040 |
| Logs/ENV-040/isolate_rolloff.py | Одноразовый скрипт удаления лишних сцен из RollOffContainer.blend; удалить после завершения ENV-040 |
| Logs/ENV-040/verify_roundtrip.py | Одноразовая проверка чистого FBX round-trip; при повторном применении обновить ожидание Y до min −3.245 м и использовать отдельный процесс |
| Logs/ENV-040/render_preview.py | Неудачный вспомогательный рендер-скрипт; для визуальной проверки использован подключённый Blender look, скрипт не запускался |
| AgentScripts/Blender/build_env060_clean.py | Воспроизводимый чистый background builder четырёх ENV-060 ассетов |
| AgentScripts/Blender/verify_env060_roundtrip.py | Независимая проверка source `.blend` и FBX round-trip ENV-060 |
| AgentScripts/Blender/render_env060_previews.py | Batch-рендер четырёх preview в `Logs/ENV-060/` |
| Logs/ENV-060/roundtrip.json | Фактический результат последней проверки; локальный лог, не включается в Git |
| AgentScripts/Diagnostics/InspectSettlementScenes.cs | Read-only аудит импортных bounds/material slots и сцен Home/Trader, включая сериализованные ссылки; сохранён до завершения ENV-090 |
| Logs/env090-readme-old.tmp | Локальная резервная копия README после замены файла в ENV-090. Удалить после освобождения файла Windows |