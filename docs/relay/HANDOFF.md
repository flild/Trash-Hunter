# Передача «Живых дворов»

`F:\UnityProjects\Trash-Hunter`, ветка `main`, база этапа `f2ac263` (LY-030).
[План](PLAN.md) · [контекст](CONTEXT.md) · [учёт файлов](FILES.md).

## LY-040 · done

29.12.2026 · Владелец выбрал случайный вариант. SearchSession.DressYard
выбирает видимые MeshRenderer по сохранённому pileSeed отдельным генератором.
Пять вещей на верёвке в StarterYard и три пледа в ResidentialYard.
Изменены обе сцены, StarterYard.asset, добавлены восемь мешей в Content/Courtyards.
Формат сохранений, предметы и события прежние. [Отчёт и команды](../sessions/2026-12-29-ly040-yards.md).

- Pipeline `script run` с `AgentScripts/Authoring/DressYards.cs`,
  `DressYards.Check` — все 31 и 7 наборов на 512 seed с повтором в каждой сцене.
- `RunItemRoute.ps1 -Check CheckFD210Starter` — 30 и 17 проверок,
  519 и 121 кадр. После нового Play прежнее бельё и радио в сумке.
- `RunItemRoute.ps1 -Check CheckFD210Residential -Phases route` —
  22 проверки за 253 кадра. F5 после показа альтернативы вернул три пледа
  и 14 активных находок. Пройдены поиск и возврат. Оба маршрута RU
  с `-RunTimeoutSeconds 90 -SetupTimeoutSeconds 60`. Проверки в
  CheckFD200Opening.cs и CheckYardContainer.cs. Просмотрены три игровых кадра.
- В конце `console status` 0 ошибок и предупреждений, Play остановлен,
  фон выключен, SecondYard открыта без правок. Без ручного обхода,
  перезапуска процесса Editor и Windows-сборки.

Ещё до этапа изменены `Assets/TrashHunter/Resources/CacheFinds/Note ink.mat`,
`Notes.mat`, `Paper band.mat`. Они остаются вне коммита. Сверить status.
Незавершённых правок LY-040 и ожидаемых ответов по нему нет.

## Далее LY-050 · todo

[Старт](../NEXT_SESSION.md) · [события](../design/LOOT_GENERATION.md#события-на-вылазках-gp-040) ·
[вопросы](CONTEXT.md#решения-и-вопросы-по-этапам).
Первым делом сверить зависимости pileEvent, билетов и наводки в PileRules,
GameState и LotteryTicket. Цель — сценка без людей и без влияния на добычу.
Окна — пример. Частоту, сочетания и спорные правила продолжения обсудить
с владельцем до реализации. Не запускать старые генераторы, DressYards.Apply,
SeatCrows.Apply или AddFlight. Документы эстафеты хранить до команды владельца.
