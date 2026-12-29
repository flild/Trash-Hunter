# Передача «Живых дворов»

`F:\UnityProjects\Trash-Hunter`, ветка `main`, база LY-010 `6065fc3`.
[План](PLAN.md) · [контекст](CONTEXT.md) · [учёт файлов](FILES.md).

## LY-010 · done

29.12.2026 · Создана серая ворона в
`Assets/TrashHunter/Content/Models/Environment/Crow/`. Использовать
`Prefabs/Crow.prefab`. Исходник Blender, анимация и палитра собственные.
[Отчёт, команды и ракурсы](../sessions/2026-12-29-ly010-crow.md).

В Unity Pipeline, Edit Mode, `script run` с `AgentScripts/Authoring/AuthorCrow.cs`.
`Build` и `Check` прошли. За 240 шагов Animator поворот головы от исходного
положения до 57,65°, на стыке 0°, вершины лап неподвижны. Пять кадров
`capture game_view` в `Logs/LY010/`, в том числе две позы с уровня игрока.
Временный экземпляр удалён через `Restore`. Хеши сцены и меша совпали,
`console status` без ошибок и предупреждений. Play Mode и сборку не запускали.
Auto tick включён, 16 мс. В этой версии для чтения исходного значения пользоваться
`AgentScripts/Verification/ReadVerificationState.cs`, метод `AutoTick`.

До работы были изменены `Assets/TrashHunter/Resources/CacheFinds/Note ink.mat`,
`Notes.mat`, `Paper band.mat`. Они оставлены вне коммита. Сверить status.
Незавершённой работы по LY-010 нет.

## Далее LY-020 · todo

Прочитать [старт](../NEXT_SESSION.md), [план](PLAN.md), [контекст](CONTEXT.md),
[отчёт LY-010](../sessions/2026-12-29-ly010-crow.md) и [DEVELOPMENT](../DEVELOPMENT.md).
Сначала сверить пять групп Rook в подмеше Wire с сохранённой SecondYard
и снять исходный замер для сравнения. Старый генератор не запускать.
Заменить силуэты, проверить разные фазы, хват, отсутствие дублей и сохранность двора.
Взлёт и посадка остаются в LY-030.

Блокирующих вопросов для старта нет. Поздние решения перечислены
[в контексте](CONTEXT.md#решения-и-вопросы-по-этапам).
Документы эстафеты сохранять до команды владельца.
