# Передача эстафеты интеграции готовых моделей

## ITM-070 · done · 16.12.2026

Ветка `main`, исходный HEAD `a7d72ec`. Изменения этапа в рабочем дереве.
Перед следующей задачей сверить Git и существующую правку `OvenEnamel.mat`.
Телефон `retro-mobile-a`: оба двора, `ItemTest`, домашний запас, верстак и
прилавок. В осмотре отдельная история RU/EN и R для антенны. Сложенная
антенна восстанавливается из автослота вылазки. В Unity прошли маршрут
27 проверок, продолжение 9 и `ItemTest` 42; Console чистая.
[Отчёт](../../sessions/2026-12-16-itm070-retro-mobile.md).

Следующий этап — [ITM-110](../../NEXT_SESSION.md): полноразмерный телевизор
в общем розыгрыше обоих дворов. Вывоз на тачке после GP-050. Затем ITM-140:
переносное радио в общем розыгрыше. Эстафета остаётся открытой.

## ITM-500 · done · 13.12.2026

Корень `F:\UnityProjects\Trash-Hunter`, ветка `main`, исходный HEAD `d109833`.
Этап сохранён локально. Ранее изменённый
`Assets/TrashHunter/Content/Models/Items/Oven/Materials/OvenEnamel.mat`
остался вне этапа (Git-хеш рабочего файла `643fe0192d7c5d16eb6e7f96781231ee8ab1c1dc`).
Перед работой сверить HEAD и status.

[Решение владельца](CONTEXT.md#itm-500--настольная-лампа) ·
[Отчёт и файлы](../../sessions/2026-12-13-itm500-desk-lamp.md) · [Локальные результаты](FILES.md).

`desk-lamp-a` — добыча обоих дворов и четвёртый ряд ItemTest.
Точка входа — `AuthorDeskLamp.Install`
в AuthorLavaLamp.cs. DeskLamp, SearchItem, SearchSession и GameState
сохраняют свет при продолжении вылазки, укладка в сумку выключает его.
Каталог, PileGeneration, локализации и пять сцен обновлены.

Unity 6000.6.9f1, RU. Через Pipeline `script run` проверены CheckFuelPiles.Run
(138 раскладок) и CheckExtinguisherPile.Run (32). Через
`AgentScripts/Verification/RunItemRoute.ps1 -Check CheckITM500` пройдено
34 + 11 проверок. С `CheckItemTest` дважды по 42 после исправления пути кадра,
с `CheckITM440` на seed 3029 — 37 + 26. Play Mode остановлен, открыта ItemTest.
В текущей Console ошибок нет. Проверены ключи EN и чтение поля света на старых
фикстурах. Windows Player, ручной проход, EN в игре и игровой запуск старых
слотов не проверялись.
