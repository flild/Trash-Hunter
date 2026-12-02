# Передача Blender-эстафеты окружения

## Текущий этап

**ENV-040 — завершён в Blender; Unity-интеграция ожидает ENV-080**. Направление
знака выхода однозначно показывает наружу по −Y. Корень `F:\\UnityProjects\\Trash-Hunter`,
ветка `main`; commit не создавался. При начале уже были изменены документы
`NEXT_SESSION.md`, `PROJECT_STATE.md`, `README.md`, relay-документы, а также
untracked `RollOffContainer/` и отчёт ENV-040; эти ранее существовавшие изменения
сохранены. Текущие изменения обновлены поверх них. Оставшиеся untracked/modified
пути перечислены в Git status; дерево не чистое.

ENV-040 продолжен по прямому запросу пользователя. Unity-сцены и повторные
climb-маркеры `SecondYard` не менялись.

## Результат ENV-040

- Создано `Assets/TrashHunter/Content/Models/RollOffContainer/`:
  `Source/RollOffContainer.blend`, `Export/RollOffContainer.fbx`,
  `Materials/RollOffContainer.materials.json`.
- FBX содержит 24 отдельных меша: пол-поддон, стенки/окантовку, две ступени,
  сливную рамку и планки, знак выхода с геометрической стрелкой.
- Свежий финальный Blender 5.3.0 round-trip: импортировано 24 меша, у всех UV
  и material slot; bounds X `[-2,375; 2,375]`, Y `[-3,245; 3,245]`,
  Z `[-0,000001; 1,64]` м. Соответствует измеренным 4,75 × 1,64 × 6,49 м
  (Unity X/Y/Z); малое отрицательное Z — погрешность float FBX.
- При фактическом осмотре файла обнаружены четыре сцены (три посторонние от
  ConcreteWallKit/ENV-020); они удалены. Сохранённый исходник содержит одну
  сцену `ENV-040 | Roll-off container`, коллекцию `RollOffContainer`, 24 mesh.
- После осмотра выяснено, что прежняя плоская стрелка была направлена вниз
  по Z. Вал и объёмный наконечник переработаны в указатель по −Y, наружу через
  входной торец. Preview общего входа и крупный план знака осмотрены спереди,
  сбоку и в перспективе; стрелка читается пространственно, а не как указатель
  вниз на ступени. Габарит ассета сохранён.
- Свежий round-trip после исправления: 24 mesh, 24/24 UV, 24/24 material slot;
  envelope X `[-2.375,2.375]`, Y `[-3.245,3.245]`, Z `[-0.000001,1.64]` м.
  Стрела после импорта: вал Y `[-3.225,-3.205]`, наконечник Y `[-3.245,-3.225]`;
  остриё смотрит к −Y и не выступает за прежний envelope.
- Измерение исходника: `Container_Floor_Pan` задаёт опорный уровень Z 0;
  `Step_Outer` bounds X ±0.725, Y `[-3.19,-2.67]`, Z `[0,0.15]`;
  `Step_Inner` X ±0.625, Y `[-2.90,-2.58]`, Z `[0.07,0.31]`;
  знак пластиной/стрелкой направлен на входной торец Y≈-3.245, Z 1.1–1.34;
  слив расположен сбоку у входа, bounds X `[-1.99,-1.17]`, Y `[-2.76,-2.14]`.
  Ступени и слив остаются внутри внешнего footprint.
- Внешние текстуры не использованы. Unity предполагаемые назначения —
  существующие `Dark_Metal.mat` и `Concrete.mat`, только на ENV-080.
- Unity-сцены, коллайдеры/маршрут и повторные `SecondYard` climb-маркеры
  не менялись. Unity import и игровая проходимость не проверялись; относятся
  к ENV-080/ENV-100.
- Отчёт и критерии: [ENV-040](../../sessions/2026-12-02-env-040-roll-off-container.md),
  [PLAN](PLAN.md). `.blend1` — зарегистрированный временный backup; не удалён.

## Следующий этап

ENV-050 — следующий ID. Интеграцию RollOffContainer не начинать до ENV-080. `Source/RollOffContainer.blend1`
оставлен резервом и внесён в FILES; не удалять без отдельного решения владельца.

## Сверка Git и проверки

Фактический начальный `git status --short`: изменены `docs/NEXT_SESSION.md`,
`docs/PROJECT_STATE.md`, `docs/README.md`, relay PLAN/CONTEXT/HANDOFF/FILES;
untracked `Assets/TrashHunter/Content/Models/RollOffContainer/` и
`docs/sessions/2026-12-02-env-040-roll-off-container.md`. Все сохранены.
В этой сессии обновлены HANDOFF, отчёт ENV-040, CONTEXT, PLAN, NEXT_SESSION,
PROJECT_STATE, README и FILES. Свежая проверка: preview и round-trip успешны
по направлению, count, UV, material slots и envelope. Unity import/Editor и
игровая проходимость не проверялись. Итоговые `git diff --check` и сверка ссылок
выполнены отдельно; дерево содержит исходные и новые изменения.

## Проверки и ограничения

- Blender 5.3.0: свежие общий и крупный preview; знак проверен спереди, справа,
  в перспективе. Наконечник направлен по −Y, envelope не изменился.
- Свежий FBX round-trip: 24 mesh, 24 UV, 24 material slots; envelope
  X `[-2.375,2.375]`, Y `[-3.245,3.245]`, Z примерно `[-0.000001,1.64]` м.
- Не выполнялись Unity import/Editor, игровые коллизии, Play Mode и сборка.
- `Source/RollOffContainer.blend1` оставлен до подтверждения актуальности.
- Работал подключённый Blender 5.3.0; Unity Editor не запускался. Зарегистрированные
  helper-файлы в `Logs/ENV-040/` остаются вне Git и учитываются в FILES.

Готовый промпт следующего чата: «Продолжи Blender-эстафету в
`F:\\UnityProjects\\Trash-Hunter`. Прочитай `AGENTS.md`, `docs/NEXT_SESSION.md`
и `docs/relay/blender-environment/{PLAN,CONTEXT,HANDOFF,FILES}.md`. Выполни один
этап ENV-050 — двор мастерских; сверь handoff с Git и фактическими файлами,
сохрани все ранее существовавшие изменения. Не меняй Unity-сцены и повторные
climb-маркеры `SecondYard`. Обнови документы и подготовь передачу».