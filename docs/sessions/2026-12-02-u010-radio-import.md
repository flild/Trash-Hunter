# U-010 — импорт SV-17 в Unity

02.12.2026 · `F:\UnityProjects\Trash-Hunter` · `main` · HEAD `11ac2a5`

Для проверки выбран `Radio.fbx` из B-020, входной ассет этапа U-020.
Подключённый Unity Editor 6000.6.9f1 целевым переимпортом загрузил
`Assets/TrashHunter/Content/Models/Items/Radio/Export/Radio.fbx` и PNG из
манифеста модели. Замеры сделаны на экземпляре в служебной сцене предпросмотра.
Сцена предпросмотра закрыта, активная сцена и её состояние сохранения
совпали с исходными, Editor завершил проверку в Edit Mode.

## Результаты

| Проверка | Измерение в Unity |
|---|---|
| Габарит и ориентация | 140 × 95 × 58,375 мм по X/Y/Z. Низ на Y=0, лицевая сторона по +Z, задняя крышка по −Z, сложенная антенна сверху. Корневой масштаб (1, 1, 1) и нулевой поворот. |
| Геометрия | 41 меш и 9 804 треугольника, как в B-020. |
| Съёмная деталь | При отключении `Tuning_Knob_REMOVABLE` скрывается этот меш, `Tuning_Spindle` остаётся видимой. Начала координат совпадают по X (−39 мм) и Y (36,5 мм). По Z это 27,75 и 25,6 мм соответственно. Три слота ручки совпадают с исходником Blender. |
| UV | UV0 есть у всех 41 мешей и лежат в пределах 0–1. Общие границы по U — 0,00188…0,99682, по V — 0,00188…0,99812. |
| Материалы и карта | 43 назначения подмешей, все девять имён совпадают с `Radio.materials.json`. Unity автоматически связал `MAT_Radio_Face_Painted_Steel` на URP/Lit с `Textures/Radio_Face_BaseColor.png`, 512 × 512, sRGB. |

Для сверки съёмной детали Blender 5.3.0 также открыл `Source/Radio.blend`
в фоновом режиме. У `Tuning_Knob_REMOVABLE` один меш без дочерних объектов
и три слота, в том числе `MAT_Function_Accent` для указателя. В слое
`Without tuning knob` ручка скрыта, ось видна.
[Исходные параметры и кадры B-020](2026-12-01-b020-pocket-radio.md).

## Повторение проверки

Применены локальные страницы Pipeline `connectivity.md`,
`commands/scripts.md`, `commands/assets-and-files.md`,
`commands/editor-lifecycle-and-observability.md` и `commands/runtime.md`.
Диагностика читает вершины и UV через `MeshUtility.AcquireReadOnlyMeshData`
при обычном импорте с отключённым Read/Write.
[Справка Unity API](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityeditor/meshutility/acquirereadonlymeshdata).

Исторические команды прогона. Временный скрипт диагностики и JSON-лог удалены при закрытии Blender-эстафеты.

```powershell
$projectPath = 'F:\UnityProjects\Trash-Hunter'
unity command console status --caller plugin --skill unity-pipeline --project-path $projectPath --format json
unity command script run --caller plugin --skill unity-pipeline --project-path $projectPath --format json -- --file AgentScripts/Diagnostics/U010.tmp/VerifyRadioImport.cs --entry VerifyRadioImport.Run
unity command console get --caller plugin --skill unity-pipeline --project-path $projectPath --format json -- --since 3 --tail 10
unity command editor status --caller plugin --skill unity-pipeline --project-path $projectPath --format json
```

`failures: []`, `previewClosed: true`, `activeScenePreserved: true`.
Для повторения в другой сессии взять `cursor` из начального `console status`
вместо 3. После проверки по исходному курсору новых записей нет.
Три сообщения `Blender could not be found` присутствовали уже до U-010
и касаются прямого импорта `.blend`. Ошибок компиляции нет.

`git diff` по `Assets/` пуст, включая FBX, PNG и их `.meta`.
Незакоммиченные материалы этапов B-090, B-100 и B-110 были в дереве
к началу U-010. Изменения U-010 записаны в документации.

Игровой префаб, материалы, коллизия и точки взаимодействия относятся к U-020.
Внешний вид при игровом освещении и интерактивность относятся к проверке в игре.
[Сборка и проверка префаба U-020](2026-12-02-u020-radio-prefab.md).
