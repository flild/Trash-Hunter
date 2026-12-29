# Передача «Живых дворов»

`F:\UnityProjects\Trash-Hunter`, ветка `main`, база этапа `c319e8e` (LY-040).
[План](PLAN.md) · [контекст](CONTEXT.md) · [учёт файлов](FILES.md).

## LY-050 · done

29.12.2026 · Три окна подъезда ResidentialYard загораются снизу вверх.
С пятого рейса 10% на любой визит, при загрузке повтор с начала.
[Решение владельца](../design/ART_DIRECTION.md#свет-в-подъезде-ly-050) ·
[отчёт, команды и результаты](../sessions/2026-12-29-ly050-stairwell.md).
SearchSession.ApplySnapshot и StairwellLights используют отдельный розыгрыш
по pileSeed. Изменена только одна сцена. LightStairwell.Apply уже выполнен.

- Pipeline `script run` с CheckGP010.InspectStairwell — 394/4096,
  четыре пары вылазок со сценкой и без неё. Совпали наводки, добыча и билеты.
  DressYards.Check — 31 и 7 вариантов, повтор совпал.
- RU Play, RunItemRoute.ps1 с `-Phases route -RunTimeoutSeconds 90 -SetupTimeoutSeconds 60`.
  CheckFD210Residential — 33 проверки за 982 кадра, включая F5, пледы,
  15 находок и возврат. CheckYardContainerResidential — 10 за 112 без сценки.
  Просмотрены игровые кадры. Чтобы увидеть верхнее окно, поднять взгляд.
- `console status` — 0 ошибок и предупреждений. Play остановлен, фон выключен,
  открыта чистая SecondYard. Без ручного обхода, перезапуска Editor и сборки.

До этапа изменены `Assets/TrashHunter/Resources/CacheFinds/Note ink.mat`,
`Notes.mat`, `Paper band.mat`. Их хеши сохранены, они вне коммита.
Незавершённых правок и ожидаемых ответов по LY-050 нет.

## Далее LY-060 · todo

[Старт](../NEXT_SESSION.md) · [C-212](../DECISIONS.md#живые-дворы-и-дальнейшая-игра) ·
[вопросы](CONTEXT.md#решения-и-вопросы-по-этапам).
Сверить Git, Trader.unity, SettlementSession и TradeCounter. Проверить
доступность и лицензии конкретных файлов Quaternius и Mixamo до импорта.
При недоступности согласовать передачу файла или замену. Цель — рабочая
поза и движение старьёвщика за прилавком в покое. Реакция относится к LY-070.
Не запускать старые генераторы и миграции дворов. Документы эстафеты хранить
до команды владельца.
