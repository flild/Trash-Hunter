# Передача эстафеты интеграции готовых моделей

Корень `F:\UnityProjects\Trash-Hunter`, ветка `main`.
[План](PLAN.md) · [Контекст](CONTEXT.md) · [Учёт временных файлов](FILES.md).

## ITM-370 · done

`ceramic-mug-a` — керамическая кружка Red Coffee Mug из набора Flipperside.
Обычная находка первого двора 1 × 1; рабочая цена продажи 6 ₽. У кружки
собственная керамическая глазурь, клеймо партии «07» и скол на ободке.
Выбранное владельцем действие «Налить чай из чайника» записано для будущей
жилой зоны. [Арт-направление](../../design/ART_DIRECTION.md#керамическая-кружка) ·
[Отчёт авторинга и приёмки](../../sessions/2026-12-10-itm370-ceramic-mug.md) ·
[Источник и CC0](../../THIRD_PARTY_NOTICES.md#керамическая-кружка-из-psx-soviet-apartment-props).

`AgentScripts/Verification/RunItemRoute.ps1 -Check CheckITM370` прошёл
route 31/31 и resume 9/9 в Unity 6000.6.9f1. Восемь seeds первого двора,
версии навалов 37 и 8. Проверены кадры осмотра, верстака и прилавка, а также
рендер клейма в Blender. Runner восстановил настройки Editor. Play Mode
остановлен, ошибок и предупреждений Console нет.
Старый автослот, отдельный прогон EN, ручной ввод
и Windows Player не проверялись.

До этапа `main` была на `9d80557`. В рабочем дереве были пользовательские
правки `DuctTape/UnityMaterials/DuctTape.mat` и
`ElectricKettle/UnityMaterials/Replacement plastic.mat` под
`Assets/TrashHunter/Content/Models/Items/`. Перед началом следующего этапа
сверить фактический Git status и сохранить эти правки.

## Следующая задача · ITM-380

Взять неваляшку Soviet Apartment. Прочитать [NEXT_SESSION](../../NEXT_SESSION.md),
[план](PLAN.md) и [контекст](CONTEXT.md). Первое действие — сверить исходный
меш Red Roly-Poly Doll из архива Flipperside 1.1 и выбрать применение по C-134.
Критерии модели в PLAN: масштаб, угловатый силуэт, износ окраски и след шва.

У ITM-070, ITM-110 и ITM-140 остаются [открытые решения](CONTEXT.md#открытые-решения).
