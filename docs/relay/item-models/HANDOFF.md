# Передача эстафеты интеграции готовых моделей

Корень `F:\UnityProjects\Trash-Hunter`, ветка `main`.
[План](PLAN.md) · [Контекст](CONTEXT.md) · [Учёт временных файлов](FILES.md).

## ITM-380 · done

`roly-poly-doll-a` — Red Roly-Poly Doll Flipperside. Находка первого
двора 1 × 1, рабочее предложение 6 ₽. По решению владельца её особое
действие — установка в мире. Наклонённая игрушка качается и встаёт
вертикально. Префаб подключён к поиску, верстаку и прилавку.
[Описание действия](../../design/ART_DIRECTION.md#неваляшка) ·
[Отчёт авторинга и приёмки](../../sessions/2026-12-10-itm380-roly-poly-doll.md) ·
[Источник и CC0](../../THIRD_PARTY_NOTICES.md#неваляшка-из-psx-soviet-apartment-props).

`AgentScripts/Verification/RunItemRoute.ps1 -Check CheckITM380` прошёл
route 38/38 и resume 9/9 в Unity 6000.6.9f1. Проверены установка через G,
раскачивание, восстановление положения после F5, повторный подбор и
продажа. Восемь seeds первого двора, версии навалов 38 и 8. Контрольный
route ITM-370 прошёл 31/31. Play Mode остановлен, Console без ошибок
и предупреждений. Сверена парность RU/EN. Старый автослот, отдельный прогон отпускания ЛКМ, отдельный
прогон EN и Windows Player не проверялись.

До этапа `main` была на `602bc64`. В рабочем дереве были пользовательские
правки `DuctTape/UnityMaterials/DuctTape.mat` и
`ElectricKettle/UnityMaterials/Replacement plastic.mat` под
`Assets/TrashHunter/Content/Models/Items/`. Они остаются локальными.
Перед началом следующего этапа сверить фактический Git status.

## Следующая задача · ITM-390

Взять игрушку-пружинку Soviet Apartment. Прочитать [NEXT_SESSION](../../NEXT_SESSION.md),
[план](PLAN.md) и [контекст](CONTEXT.md). Первое действие — сверить исходный
меш Rainbow Spring из архива Flipperside 1.1 и выбрать применение по C-134.
Критерии модели в PLAN: приглушённый цвет, читаемый контур и отдельное
состояние смятых витков.

У ITM-070, ITM-110 и ITM-140 остаются [открытые решения](CONTEXT.md#открытые-решения).
