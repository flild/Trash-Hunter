# Передача «Живых дворов»

`F:\UnityProjects\Trash-Hunter`, ветка `main`. [План](PLAN.md) · [контекст](CONTEXT.md)
· [учёт файлов](FILES.md).

## LY-120 · done

30.12.2026 · Жилец поливает цветы на левом балконе ResidentialYard.
[Решение владельца](../design/ART_DIRECTION.md#полив-цветов-ly-120) реализовано
в SearchSession.ApplySnapshot, RollResident и ShowResident. На Search Scope
выключенный Resident, модель и клипы в Content/Models/Resident.
Выбор по pileSeed независим от света и добычи. Слот не менялся.

[Отчёт и ручная проверка](../sessions/2026-12-30-ly120-resident.md) ·
[команды](../DEVELOPMENT.md#проверка-полива-ly-120).
В Unity 6000.6.9f1 проверены 482 положения. CheckGP010.InspectStairwell
дал 399 показов на 4096 seed. RunItemRoute.ps1 на RU с CheckFD210Residential,
CheckYardContainerResidentialMove и CheckYardContainerResidential проверил
повтор при F5, окна, добычу с билетом и переезд, отсутствие жильца, вход
в бак, подбор и выход. Ручного обхода, полного регресса и сборки не было.

До этапа изменены `Assets/TrashHunter/Resources/CacheFinds/Note ink.mat`,
`Notes.mat`, `Paper band.mat`. Они остаются вне коммита, Mixamo/ вне Git.
По LY-120 незавершённых изменений и открытых вопросов нет. Предложение
о ракурсе в мастерской электрика остаётся без решения.

## Далее LY-130 · todo

[Старт и обязательные документы](../NEXT_SESSION.md). Сначала осмотреть
подходящие места для уличной сценки с двумя людьми, сверить ApplySnapshot
и [события добычи](../design/LOOT_GENERATION.md#события-на-вылазках-gp-040).
Уточнить у владельца эпизод, место, частоту, сочетания и повтор при загрузке.
Потасовка лишь пример. LY-130 не начат.
