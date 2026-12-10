# Передача эстафеты интеграции готовых моделей

Корень `F:\UnityProjects\Trash-Hunter`, ветка `main`.
[План](PLAN.md) · [Контекст](CONTEXT.md) · [Учёт временных файлов](FILES.md).

## ITM-360 · done

Кофейная банка Flipperside добавлена в первый двор как обычная находка
`coffee-tin-a` на 1 × 1 ячейку. Цена продажи 6 ₽. По ответу владельца
использует стандартные действия как исключение из C-134. У модели
вмятина крышки, этикетка «Кофе» и собственная иконка.
[Отчёт авторинга и приёмки](../../sessions/2026-12-10-itm360-coffee-tin.md) ·
[Источник и CC0](../../THIRD_PARTY_NOTICES.md#кофейная-банка-из-psx-soviet-apartment-props).

`AgentScripts/Verification/RunItemRoute.ps1 -Check CheckITM360` прошёл
route 31/31 и resume 9/9 в Unity 6000.6.9f1. Восемь seeds первого двора,
версии навалов 36 и 8. По кадрам проверены осмотр, верстак и прилавок.
Runner восстановил настройки, Play Mode остановлен, свежих ошибок и
предупреждений нет. Старый автослот, отдельный прогон EN, ручной ввод и
Windows Player не проверялись.

До этапа были изменения в `DuctTape/UnityMaterials/DuctTape.mat` и
`ElectricKettle/UnityMaterials/Replacement plastic.mat` под
`Assets/TrashHunter/Content/Models/Items/`. Перед следующей правкой
сверить фактический Git status и сохранить эти правки.

## Следующая задача · ITM-370

Взять керамическую кружку Soviet Apartment. Прочитать
[NEXT_SESSION](../../NEXT_SESSION.md), [план](PLAN.md) и [контекст](CONTEXT.md).
Первое действие — сверить две модели кружек из архива Flipperside 1.1
и выбрать силуэт. До авторинга определить применение по C-134.

У ITM-070, ITM-110 и ITM-140 остаются [открытые решения](CONTEXT.md#открытые-решения).
