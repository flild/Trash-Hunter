# Временные файлы «Живых дворов»

Корень проекта — `F:\UnityProjects\Trash-Hunter`. Уборка только по команде
владельца «заверши эстафету». Автоматическую уборку владелец не поручал.
После последнего этапа сохранить передачу до такой команды.

## Созданные временные файлы

| Путь от корня | Назначение |
|---|---|
| docs/relay/PLAN.md | Единственная очередь LY |
| docs/relay/CONTEXT.md | Рабочая карта, ответы и границы |
| docs/relay/HANDOFF.md | Передача следующему чату |
| docs/relay/FILES.md | Этот перечень, удалять последним |

## Локальные кадры LY-010

- `Logs/LY010/player.png` — ракурс игрока в SecondYard.
- `Logs/LY010/look.png` — поворот головы с той же точки.
- `Logs/LY010/grip.png` — проверка обхвата провода вблизи.
- `Logs/LY010/detail.png` — крупный план профиля и крыла.
- `Logs/LY010/turn.png` — крупный план открытого клюва.

## Локальные кадры LY-020

- `Logs/LY020/grip.png` — лапы второй вороны у стыка на наклонном проводе.
- Кадры и слоты штатного runner хранятся в `Logs/ItemRoutes/`. Это локальные
  журналы проверок. Идентификаторы сравнительных прогонов приведены в отчёте LY-020.

## Локальные проверки LY-030

Штатные журналы, изолированные слоты и кадры runner остаются под
`Logs/ItemRoutes/`. [Идентификаторы прогонов](../sessions/2026-12-29-ly030-flight.md).
Дополнительных временных скриптов и ассетов нет.

## Локальные проверки LY-040

Кадры и изолированные слоты штатного runner хранятся в `Logs/ItemRoutes/`.
[Идентификаторы прогонов](../sessions/2026-12-29-ly040-yards.md).
DressYards.cs, проверки и меши остаются в проекте.

## Локальные проверки LY-050

Кадры и изолированные слоты штатного runner остаются под `Logs/ItemRoutes/`.
[Идентификаторы прогонов](../sessions/2026-12-29-ly050-stairwell.md).
LightStairwell.cs и проверки остаются в проекте.

## Локальные проверки LY-060

- `Logs/LY060/Standard.zip` — бесплатная основа Quaternius для проверки и адаптации.
- `Logs/LY060/Base.fbx` — исходная мужская модель для Blender.
- `Logs/LY060/Pose.py` — локальный исходник позы и привязки рук для Blender MCP.
- `Logs/LY060/PlaceDealer.cs` — установка через Editor, перенесён из `AgentScripts/Authoring/PlaceDealer.cs` после импорта.
- Кадры и слоты runner в `Logs/ItemRoutes/` и `Logs/SO070/`. Переданный владельцем
  набор `Mixamo/` сохранять отдельно от уборки.

## Локальные проверки LY-070

Кадры прилавка и показа, журналы и слоты штатного runner хранятся в
`Logs/ItemRoutes/` и `Logs/SO070/`. [Идентификаторы прогонов](../sessions/2026-12-30-ly070-reaction.md#проверки).
Для доработки лавки сохранены исходные копии из 1723a02 в Temp/restore/LY070.

- `Temp/restore/LY070/Trader.unity`
- `Temp/restore/LY070/SettlementSession.cs`
- `Temp/restore/LY070/SearchSceneScope.cs`
- `Temp/restore/LY070/TraderDialogueView.cs`
- `Temp/restore/LY070/SearchHud.cs`
- `Temp/restore/LY070/ru.json`
- `Temp/restore/LY070/en.json`

## Локальные проверки LY-080

- `Temp/restore/LY080/Home.unity` — копия до кадрирования.
- `Temp/restore/LY080/ExpeditionView.cs` — копия до кадрирования.
- `Temp/restore/LY080/SettlementSession.cs` — копия до кадрирования.
- `Temp/restore/LY080/DealerReaction.cs` — копия до кадрирования.
- `Temp/restore/LY080/CheckSO030.cs` — копия до кадрирования.
- `Temp/restore/LY080/RunItemRoute.ps1` — копия до кадрирования.
- `Logs/LY080/Vendor.py` — адаптация основы и анимации в Blender MCP.
- `Logs/LY080/PlaceVendor.cs` — разовая установка через Unity Pipeline, перенесён из `AgentScripts/Authoring/PlaceVendor.cs`.
- Кадры и слоты runner остаются под `Logs/ItemRoutes/`.

## Локальные проверки LY-090

- `Logs/LY090/Loupe.py` — переработка хозяина, часов, лупы и трёх движений в Blender MCP, фоновый экспорт и проверка пересечений.
- `Logs/LY090/ConfigureBroker.cs` — настройка клипов и реакций через Unity Pipeline.
- `Logs/LY090/Broker.py` — адаптация модели и цикла в Blender MCP.
- `Logs/LY090/PlaceBroker.cs` — разовая установка через Unity Pipeline, перенесён из `AgentScripts/Authoring/PlaceBroker.cs`.
- Слоты, кадры и журналы проверок остаются в Logs/SO090, Logs/SO130 и Logs/ItemRoutes.

## Локальные проверки LY-100

- `Logs/LY100/Electrician.py` — адаптация модели, инструмента, кистей и движений в Blender.
- `Logs/LY100/PlaceElectrician.cs` — установка, замеры и подбор тестовой вылазки через Editor, перенесён из `AgentScripts/Authoring/PlaceElectrician.cs`.
- Слоты, кадры и журналы runner остаются под Logs/SO100, Logs/SO120 и Logs/ItemRoutes.

## Локальные проверки LY-110

- `Temp/restore/LY110/Appraiser.unity` — копия до изменения ракурса.
- `Temp/restore/LY110/SettlementSession.cs` — копия до изменения ракурса.
- `Temp/restore/LY110/ExpeditionView.cs` — копия до изменения ракурса.
- `Temp/restore/LY110/CheckSO110.cs` — копия до изменения ракурса.
- `Temp/restore/LY110/RunItemRoute.ps1` — копия до изменения ракурса.
- `Logs/LY110/Appraiser.py` — адаптация рига, карточек и движений в Blender.
- `Logs/LY110/PlaceAppraiser.cs` — осмотр кабинета и установка в Editor, перенесён из `AgentScripts/Authoring/PlaceAppraiser.cs`.
- `Logs/LY110/desk.png` — исходная расстановка с уровня игрока.
- Кадры и слоты runner остаются под Logs/SO110 и Logs/ItemRoutes.

## Локальные проверки LY-120

- `Logs/LY120/Resident.py` — адаптация жильца, лейки и анимации в Blender.
- `Logs/LY120/PlaceResident.cs` — установка и проверка балкона в Editor, перенесён из `AgentScripts/Authoring/PlaceResident.cs`.
- Слоты, кадры и результаты штатного runner остаются под Logs/ItemRoutes.

## Локальные проверки LY-130

- `Logs/LY130/Neighbours.py` — адаптация соседей и движений в Blender.
- `Logs/LY130/PlaceNeighbours.cs` — установка и замеры в Editor, перенесён из `AgentScripts/Authoring/PlaceNeighbours.cs`. Связь porchGrille добавлена отдельно через script eval.
- Кадры и изолированные слоты штатного runner остаются под Logs/ItemRoutes.

## Локальные проверки LY-150

- `Logs/LY150/Collectors.py` — адаптация основы и анимация двух персонажей в Blender.
- `Logs/LY150/PlaceCollectors.cs` — импорт, сборка и измерения постановки в Editor, перенесён из `AgentScripts/Authoring/PlaceCollectors.cs`.
- Кадры и изолированные слоты штатного runner остаются под Logs/ItemRoutes.

## Локальные проверки LY-160

- `Logs/LY160/puppet.py` — авторская сцена и монтаж кукольной передачи Blender.
- `Logs/LY160/stage.bmp` и `Logs/LY160/tape/000.bmp`–`215.bmp` — рендер и 216 кадров для кодирования.
- `Logs/LY160/PuppetShow.mp4` — исходная копия ролика для импорта в Editor.
- Кадры и изолированные слоты штатного runner остаются под Logs/ItemRoutes.

## Локальные проверки LY-170

Копии до изменения подсказок в существующем HUD и логики связи
- `Temp/restore/LY170/HomeAppliance.cs`
- `Temp/restore/LY170/HomePlacement.cs`
- `Temp/restore/LY170/GameState.HomeAppliances.cs`
- `Temp/restore/LY170/SettlementSession.cs`
- `Temp/restore/LY170/ru.json`
- `Temp/restore/LY170/en.json`

Слоты и журналы штатного runner остаются под Logs/ItemRoutes.

## Локальные проверки LY-180

- `Logs/LY180/birthday.py` — авторская сцена и монтаж записи в Blender.
- `Logs/LY180/frame.bmp`, `Logs/LY180/tape/000.bmp`–`143.bmp` и `Logs/LY180/Birthday.mp4` — рендер, кадры и копия ролика до импорта.
- `Temp/restore/LY180/SettlementSession.cs`, `Temp/restore/LY180/HomeAppliance.cs`, `Temp/restore/LY180/ru.json`, `Temp/restore/LY180/en.json` — копии до изменения управления и подсказок.

Слоты и журналы runner остаются под Logs/ItemRoutes.

## Локальные проверки LY-190

- `Logs/LY190/yard.py` — авторская сцена и монтаж записи в Blender.
- `Logs/LY190/frame.bmp`, `Logs/LY190/tape/000.bmp`–`143.bmp` и `Logs/LY190/RainYard.mp4` — рендер, кадры и ролик до импорта.

Слоты и журналы runner остаются под Logs/ItemRoutes.

## Локальные проверки LY-200

Штатные слоты, кадры и журналы в `Logs/ItemRoutes/`.
[Итоговые прогоны](../sessions/2027-01-01-ly200-crows.md). Дополнительных временных файлов нет.

## Локальные проверки LY-210

Штатные слоты, кадры и журналы в `Logs/ItemRoutes/`.
[Итоговый прогон](../sessions/2027-01-01-ly210-window.md). Дополнительных временных файлов нет.

## Локальные проверки LY-220

Штатные каталоги слотов и прогонов в `Logs/ItemRoutes/`, включая кадры
осмотра у прилавка и в баке. [Отчёт](../sessions/2027-01-01-ly220-sheet.md).
Дополнительных временных файлов нет.

## Локальные проверки LY-230

- `Logs/LY230/Portrait.py` — построение сцены и поз в отдельном процессе Blender.
- `Logs/LY230/yard.png` — рендер двора до печати снимка.
- `Logs/LY230/cast.png` — проверка силуэтов персонажей.
- `Logs/LY230/grip.png`, `Logs/LY230/shoulder.png` — проверка кистей у ящика и на плече.
- Штатные изолированные слоты, кадры и прогоны в `Logs/ItemRoutes/`.

## Используемые существующие файлы — сохранить

`AGENTS.md`, `docs/README.md`, `docs/PROJECT_STATE.md`, `docs/NEXT_SESSION.md`,
`docs/BACKLOG.md`, `docs/DECISIONS.md`, `docs/DEVELOPMENT.md`,
`docs/THIRD_PARTY_NOTICES.md`, `docs/ARCHITECTURE.md`, `docs/ROADMAP.md`,
`docs/design/CONCEPT.md`, `docs/design/STORY.md`, `docs/design/ART_DIRECTION.md`,
`docs/design/LOOT_GENERATION.md`, `docs/design/ECONOMY_BALANCE.md`,
`docs/design/FUTURE_RELAYS.md`. Каталог `docs/relay/` и его подкаталоги
`blender/` и `prototype/` существовали до LY и в уборку не входят.

## Что сохранить перед уборкой

Новый постоянный отчёт `docs/sessions/2026-12-29-living-yards.md` и отчёты
этапов остаются. Перенести решения, ограничения, источники и результаты
в соответствующие постоянные документы. Обновить старт, ссылки и бэклог.
Игровые файлы, проверки, материалы других работ и пользовательские правки
сохранять. Перед удалением проверить происхождение, пути и содержимое.
