# Передача «Живых дворов»

`F:\UnityProjects\Trash-Hunter`, ветка `main`. [План](PLAN.md) · [контекст](CONTEXT.md)
· [учёт файлов](FILES.md).

## LY-110 · done

30.12.2026 · В Appraiser.unity у Appraisal Desk коллекционер сверяет
карточки. По E обращается к посетителю, при выборе SV-17 поднимает
образец. По [C-223](../design/ART_DIRECTION.md#оценщик-ly-110) камера
фиксируется, меню слева. Esc из списка возвращает исходный вид.
Content/Models/Appraiser, AppraiserReaction, SettlementSession.FrameBesideMenu,
ExpeditionView.leftPanel. Цены и формат слота прежние.

[Отчёт, ограничения и ручная проверка](../sessions/2026-12-30-ly110-appraiser.md) ·
[команды](../DEVELOPMENT.md#проверка-оценщика-ly-110).
Unity 6000.6.9f1, CheckSO110.Sample — 723 положения. RunItemRoute.ps1
с CheckSO110 на RU — 44 проверки и 21 после загрузки. CheckSO110English
и CheckSO050 на фазе route — 11 и 36 проверок. Осмотр, оплата, нехватка
денег, отказ записи, повтор, возврат вида и продажа после загрузки прошли.
Ручного прохождения, полного регресса, других разрешений и сборки не было.

До этапа изменены `Assets/TrashHunter/Resources/CacheFinds/Note ink.mat`,
`Notes.mat`, `Paper band.mat`. Они остаются вне коммита. Исходники Mixamo/
оставлены вне Git. По LY-110 незавершённых изменений и открытых вопросов нет.
Предложение о ракурсе в мастерской электрика остаётся без решения.

## Далее LY-120 · todo

[Старт и обязательные документы](../NEXT_SESSION.md). Сначала осмотреть
маршрут к баку в ResidentialYard.unity и сверить [LY-050](../sessions/2026-12-29-ly050-stairwell.md),
SearchSession.ApplySnapshot и CheckFD210Residential. Согласовать с владельцем
конкретное действие человека и условия появления. LY-120 ещё не начат.
