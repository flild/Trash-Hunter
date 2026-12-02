# ENV-060 — мебель убежища и лавки

## Результат

Blender-этап ENV-060 завершён в чистом background Blender 5.3.0 процессе.
Четыре ассета пересозданы независимо: `HomeWorkbench`, `HomeStorageCabinet`,
`TraderCounter` и `TraderStockCabinet`. Для каждого сохранены отдельные
`.blend`, FBX и material manifest. `WorkshopFacade.blend` (ENV-050) и
`ENV060_Furniture.blend` не смешивались и не пересохранялись.

Светильник не добавлялся: в доступном аудите ENV-010 для него нет основания.
Внешние текстуры и сторонние материалы не использованы.

## Фактическая проверка

Независимый скрипт `AgentScripts/Blender/verify_env060_roundtrip.py` в новом
Blender-процессе открыл каждый source `.blend`, затем импортировал соответствующий
FBX в чистую сцену. Сравнение bounds выполнено с допуском `1e-4 м` для float
погрешности FBX.

| Ассет | Mesh | Bounds X × Y × Z, м | Source UV/slots | FBX UV/slots | Результат |
|---|---:|---:|---:|---:|---|
| `HomeWorkbench` | 12 | 2,35 × 0,90 × 0,85 | 12/12 | 12/12 | pass |
| `HomeStorageCabinet` | 11 | 2,00 × 0,80 × 1,80 | 11/11 | 11/11 | pass |
| `TraderCounter` | 7 | 3,20 × 0,95 × 0,95 | 7/7 | 7/7 | pass |
| `TraderStockCabinet` | 11 | 1,50 × 0,65 × 2,00 | 11/11 | 11/11 | pass |

Количество mesh сохранилось при round-trip. Все имена mesh начинаются с
префикса конкретного ассета (`HomeWorkbench_`, `HomeStorageCabinet_`,
`TraderCounter_`, `TraderStockCabinet_`). Источник проверки сохранён локально в
`Logs/ENV-060/roundtrip.json`; логи и PNG не добавляются в Git.

## Визуальная проверка

Batch-preview выполнен скриптом `AgentScripts/Blender/render_env060_previews.py`.
Осмотрены четыре PNG в `Logs/ENV-060/`: у верстака свободна рабочая поверхность,
у домашнего шкафа видны полки и створки, у прилавка столешница отдельна, у шкафа
товара видны открытые секции для образцов. Посторонней геометрии не обнаружено.

## Границы

Unity import, URP-материалы, коллайдеры, масштабирование в `Home`/`Trader`,
интерактивные точки, игровые сцены и маршрут не проверялись и остаются задачами
ENV-090/ENV-100. Unity-сцены, `SecondYard` и climb-маркеры в этой работе не
изменялись. Текущие ENV-060 FBX не интегрированы в Unity.
