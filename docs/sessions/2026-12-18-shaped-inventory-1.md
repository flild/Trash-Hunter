# Фигурная укладка — 1/3

18.12.2026. Завершена геометрия фигурной укладки по [C-156](../DECISIONS.md).
Правила и рабочие размеры описаны в [дизайне](../design/LOOT_AND_INVENTORY.md#фигурная-укладка-c-156).

## Реализация

- [BagInventory.cs](../../Assets/TrashHunter/Runtime/Inventory/BagInventory.cs)
  хранит форму `BagFootprint`, проверяет конкретные занятые клетки
  в `BagPlacement.Contains` и `Overlaps`, поддерживает четыре поворота
  по часовой стрелке и явно заданную ширину и высоту переноски. Для
  прямоугольников оставлена быстрая проверка пересечения границ.
- [LootCatalog.cs](../../Assets/TrashHunter/Runtime/Inventory/LootCatalog.cs)
  проверяет маски при чтении каталога. `LootDefinition.PackingFootprint`
  предоставляет фигурную форму или прямоугольник с удвоенными сторонами.
- [LootCatalog.json](../../Assets/TrashHunter/Resources/LootCatalog.json)
  содержит пробные маски молотка 3×4 и дрели 4×4. В молотке шесть занятых
  клеток, в дрели одиннадцать. Геометрию можно уточнять по моделям на этапе 3.

На этапе 1 активная игра использует исходные `size`, сетки 3×2 / 3×3 и
булев поворот. Включение `PackingFootprint` в `SearchItem`, `GameState`,
`SearchSession` и `BagView` составляет следующий этап. Владелец уточнил,
что обратная совместимость старых автослотов в режиме разработки не нужна.
Этап 2 может сразу перейти на новый формат и новые тестовые слоты.

## Свежие проверки

Unity 6000.6.9f1, CLI 1.2.0, Pipeline 1.0.0. Использованы локальные
инструкции Unity CLI/Pipeline и страницы пакета `commands/scripts.md`,
`commands/build-and-compilation.md`, `commands/runtime.md`. CLI сообщил о
доступных обновлениях CLI, skills и Pipeline. Для проекта использованы
установленные версии по DEVELOPMENT.md.

- `script recompile` / `script recompile_status` — завершено успешно.
  Первичная ошибка CS0188 в инициализации структуры исправлена.
- [VerifyBagFootprints.cs](../../AgentScripts/Verification/VerifyBagFootprints.cs)
  — **177 проверок, 81 запись каталога, passed**. Четыре ориентации фигуры,
  границы, выбор по занятой клетке, пустоты, пересечения, перемещение и
  проверка неправильных масок. Молоток и кружка помещаются рядом в 6×4,
  повёрнутый холодильник помещается в 8×6 и не помещается в 6×6.
- Дополнительно запущен исторический `VerifyQuestJournal.cs`. Он остановился
  на `Continuing mid-step restores both quests and rejects a different inspected instance`.
  В сформированном основном слоте формата 8 у радио отсутствовал `brandId`,
  поскольку скрипт подставляет старый `world` из фикстуры формата 1.
  Резервный слот содержал предшествующее состояние у старьёвщика.
  По уточнению владельца проверка миграции старых слотов исключена из задачи.
- Unity Console после успешной компиляции сообщает `compilationFailed=false`,
  `consoleErrors=0`, `consoleWarnings=0`. В истории есть исправленная ошибка
  CS0188. Editor в Edit Mode.

Повтор проверки геометрии:

```powershell
unity command script eval --caller plugin --skill unity-pipeline --project-path 'F:\UnityProjects\Trash-Hunter' --format json -- --file AgentScripts/Verification/VerifyBagFootprints.cs --timeout 45
```

Игровой HUD новой сетки и реальное перетаскивание фигур будут проверяться
на этапе 2. Итоговый баланс находок и размер тачки будут проверяться на этапе 3.

## Передача

Следующий чат выполняет только [этап 2/3](../NEXT_SESSION.md). Этапы ITM-140
и GP-030 ожидают продолжения после фигурной укладки. До начала работы в Git
были три несвязанные правки материалов `WorkshopCamera`, их не включать
в изменения инвентаря.
