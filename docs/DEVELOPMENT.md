# Разработка Trash-Hunter

## Проверенное окружение — 16 ноября 2026

- Корень Git и Unity-проекта: `F:\UnityProjects\Trash-Hunter`.
  `Assets`, `Packages`, `ProjectSettings` находятся в корне; подпапки `Game` нет.
- Windows 10.0.19045 (build 19045), Windows PowerShell 5.1.19041.3803.
- Unity **6000.6.9f1**, revision **8c45277fb9c5**. Версия не менялась.
- Официальный Unity-плагин Codex **0.1.9-beta**; применены инструкции
  `unity-cli` и `unity-pipeline` из установленного плагина.
- Unity CLI **1.0.0**, `%LOCALAPPDATA%\Unity\bin\unity.exe`, доступен в PATH.
  `unity self-update --check --format json` подтвердил актуальность 1.0.0.
- Unity Pipeline **1.0.0**, установлен командой `unity pipeline install`.
  Версия подтверждена в manifest, packages-lock и package.json загруженного пакета.
- Universal RP 17.6.0, Input System 1.20.1, uGUI 2.6.0 по manifest проекта.

Дополнительных AGENTS.md в проекте и родительских каталогах не обнаружено.
Применены глобальные инструкции пользователя.

## Подключение и запуск Editor

CLI управляет открытым Editor через локальный HTTP API Unity Pipeline.
Отдельный MCP-сервер для этой работы не требуется. Установка плагина Codex сама
по себе не подтверждает соединение: проверять `status` и ответ `editor status`.

```powershell
Set-Location 'F:\UnityProjects\Trash-Hunter'
$projectPath = 'F:\UnityProjects\Trash-Hunter'

unity --version
unity self-update --check --format json
# Если проект ещё не открыт:
unity open $projectPath

# Уже выполнено; повторная установка для этого checkout не нужна:
# unity pipeline install --project-path $projectPath --format json --non-interactive

unity pipeline editors --format json
unity status --until-ready --timeout 45 --project-path $projectPath --format json
unity command editor status --caller plugin --skill unity-pipeline --project-path $projectPath --format json
unity command script run --caller plugin --skill unity-pipeline --project-path $projectPath --format json -- --file AgentScripts/Diagnostics/SetupCheck.cs --entry SetupCheck.Inspect
```

## Сохранение состояния «Особого заказа»

Для [правил C-191–208](DECISIONS.md#особый-заказ) использованы формат слота 13
и генератор v52. При проверке продолжения сверять следующие данные.

- [RunSnapshot](../Assets/TrashHunter/Runtime/Run/RunSnapshot.cs) переносит
  из `WorldItem` в `HomeItem` тайник, билет, показание `tally` и признак
  `rareSeries`. На вылазке `cacheSource` отличает содержимое тайника от исходных
  товаров кучи. Дома выдача до подбора хранится в `homeCacheFinds`.
  Билет хранит исход, след стирания и отметку о выплате. Для суммы важен
  день находки `HomeItem.expedition`.
- [GameState](../Assets/TrashHunter/Runtime/Run/GameState.cs) сохраняет поездки
  к каждому контакту отдельно. Сон сбрасывает признаки оплаты дороги.
  У `radio-b` значение `specialistFee` остаётся нулевым. При загрузке
  старого слота ремонт дома не должен открывать мастерскую. Установку ручки
  у электрика учитывает `TradeCounter.RepairPrice`.
- [Каталог](../Assets/TrashHunter/Resources/QuestCatalog.json) связывает три заказа
  через `requiresPaidOrder`. Только последний требует `requiresRareSeries`.
  `QuestJournal.CounterOrder` отдаёт приоритет активной заявке. Пустой шаг
  и `orderPayment` фиксируют оплату. `GameState.SubmitOrder` сверяет заявку,
  вещь и сумму перед записью сделки. Заказ РП-07 есть только в копии для SO-130.

Для повторной проверки сохранять [дворы](sessions/2026-12-27-yard-walk.md),
включая SecondYard из `fa9fb9b`, [помещения](sessions/2026-12-27-interiors.md)
и [кабинет оценщика](sessions/2026-12-28-so110-appraiser.md).
Старые сценарии генерации сцен не запускать.

## Сквозная приёмка SO-180

В Edit Mode при закрытой ContainerSearch из корня проекта выполнить

~~~powershell
unity command script run --caller plugin --skill unity-pipeline --project-path 'F:\UnityProjects\Trash-Hunter' --format json -- --file AgentScripts/Verification/CheckSO180.cs --entry CheckSO180.Survey --timeout 100
foreach ($case in 'CheckSO180','CheckFD240Recovery','CheckSO020CashHome','CheckSO040Jackpot','CheckSO050','CheckSO170') {
    & .\AgentScripts\Verification\RunItemRoute.ps1 -Check $case -RunTimeoutSeconds 160 -SetupTimeoutSeconds 65
}
~~~

Survey использует отдельное состояние перед шестой вылазкой для 256 раскладок.
Проверить также список skipped. [CheckSO180Opening](../AgentScripts/Verification/CheckFD200Opening.cs)
открывает пустую папку слота, проходит начало FD-240 с зерном −64 и оставляет
игрока в стартовом дворе с упакованным радио. [CheckSO180](../AgentScripts/Verification/CheckSO180.cs)
в той же Play-сессии проходит до трёх выплат. Вторая сессия загружает
ломбард и проверяет выезд № 10. Условия зависят от раскладок v52 и цен.
При расхождении сверить операции с игровыми правилами и фактическим слотом.

В Logs/ItemRoutes/CheckSO180-* смотреть StartOpening в commands.log и ledger
в результатах route и resume. Слева номер вылазки и операция, справа остаток
денег, еда/вода, выручка взносного периода и платёж со сроком. До письма
отображаются начальные значения полей слота. [Отчёт и ограничения](sessions/2026-12-28-so180-acceptance.md).

## Проверка детской фотографии LY-230

В Edit Mode выполнить [диагностику главы](#диагностика-сюжетных-данных)
и `python AgentScripts/Authoring/Pricing.py audit`. Затем по очереди запустить

~~~powershell
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckLY230 -RunTimeoutSeconds 160 -SetupTimeoutSeconds 75
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckLY230English -Phases route -RunTimeoutSeconds 160 -SetupTimeoutSeconds 75
~~~

[CheckPileRoute](../AgentScripts/Verification/CheckPileRoute.cs) начинает с копии
GP070Departure с маской 63 после чтения листа. На копиях снимка проверяет
порядок вещдоков. Два визита в мастерские проверяют пропуск, подбор и вынос.
На RU проверяет запрет продажи, отказ записи, осмотр у старьёвщика и
продолжение после продажи. На EN читает в баке. Общая проверка LY-220
после листа теперь ожидает цель о партии 17-Б и фотографию.

Для изменения постановки открыть [FirstBall.blend](../Assets/TrashHunter/Content/Models/Childhood/Source~/FirstBall.blend)
в Blender. У каждого героя своя коллекция со скелетом. Сохранить рендер
камеры 720×368 в `Logs/LY230/yard.png`. Из корня проекта в Windows PowerShell
запустить [PrintChildhoodPhoto.ps1](../AgentScripts/Authoring/PrintChildhoodPhoto.ps1)
и в Edit Mode через Pipeline `script run` вызвать `AuthorShiftSheet.InstallPhoto`
из [AuthorShiftSheet.cs](../AgentScripts/Authoring/AuthorShiftSheet.cs).
Для материала отдельного FBX с UV палитры используется
[AuthorHero.Install](../AgentScripts/Authoring/AuthorHero.cs). Ассеты уже созданы.

## Проверка сменного листа LY-220

В Edit Mode выполнить [диагностику главы](#диагностика-сюжетных-данных)
и `python AgentScripts/Authoring/Pricing.py audit`. Затем по очереди запустить

~~~powershell
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckLY220 -RunTimeoutSeconds 160 -SetupTimeoutSeconds 75
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckLY220English -Phases route -RunTimeoutSeconds 160 -SetupTimeoutSeconds 75
~~~

[CheckPileRoute](../AgentScripts/Verification/CheckPileRoute.cs) готовит копию
gp070-departure с пятью известными фактами, пустым запасом и значениями еды
и воды по 100. На копиях снимка проверяет порог и другой двор. В игре открывает
журнал, дважды ездит в мастерские, пропускает лист и выносит его в поясной
сумке. На RU проверяет отказ продажи, отказ сохранения у прилавка и повтор
осмотра, на EN читает уже в баке. После продажи на RU запускает продолжение,
сверяет журнал и следующую вылазку. Кадры лежат в папке проверочного слота.

Для повторного создания модели при изменении оформления запустить
[BuildShiftSheet.py](../AgentScripts/Authoring/BuildShiftSheet.py) с Pillow
под Windows, затем через Pipeline `script run` вызвать `AuthorShiftSheet.Install`
из [AuthorShiftSheet.cs](../AgentScripts/Authoring/AuthorShiftSheet.cs).
Готовый префаб уже находится в Resources/ShiftSheet.

## Проверка тени за окном LY-210

~~~powershell
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckLY210 -RunTimeoutSeconds 160 -SetupTimeoutSeconds 75
~~~

[Маршрут](../AgentScripts/Verification/CheckPileRoute.cs) подбирает runId для обычного
возвращения в шестой вылазке и редкого в седьмой. Признак наблюдения глаза
задан в слоте. Сверить отказ записи до старта, шкаф, управление, восстановление
света, ЭЛТ, F5 и продолжение. В resume проверить V и A по отдельности, обе
покупки секций, перенос окна и ожидание разговора с коллекторами. Кадры
«ly210-shadow.png» и «ly210-clear.png» в каталоге тестового слота.

GameState.ReturnHome сохраняет windowShadowPending в слоте 13. В старом слоте
значение по умолчанию false. SettlementSession при первом свободном управлении
снимает отметку через ConsumeWindowShadow до показа или пропуска. При отказе
записи эффект не начинается. При загрузке незавершённое ожидание сохраняется.
HomePlacement.ApplyExpansion переносит окно вместе с источником света.

## Проверка тревожного двора LY-200

В Edit Mode с сохранённой сценой. [InspectCrows](../AgentScripts/Verification/CheckGP010.cs)
сверяет розыгрыш, дворы и пары снимков шестого рейса при разных событиях добычи.
[Маршруты](../AgentScripts/Verification/CheckYardContainer.cs) используют временные
слоты, виртуальный ввод и F5. Для редкого варианта в копии gp070-departure
заданы сведения о дворе, наблюдение глаза и runId для pileSeed 6247.
Сверить положение всех птиц, направление клювов, диктофон, обыск и уход домой.
Кадры и замеры wire-wide и wire-near остаются под Logs/ItemRoutes.

~~~powershell
$flags = @('--caller','plugin','--skill','unity-pipeline','--project-path','F:\UnityProjects\Trash-Hunter','--format','json')
unity command script run @flags -- --file AgentScripts/Verification/CheckGP010.cs --entry CheckGP010.InspectCrows
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckYardContainerCrows -Phases route -RunTimeoutSeconds 90 -SetupTimeoutSeconds 60
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD210Workshop -Phases route -RunTimeoutSeconds 90 -SetupTimeoutSeconds 60
unity command console status @flags
~~~

## Проверка двух записей VHS LY-190

~~~powershell
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckLY190 -RunTimeoutSeconds 160 -SetupTimeoutSeconds 75
~~~

[Маршрут](../AgentScripts/Verification/CheckPileRoute.cs) начинает с VHS вылазки 5
без поля записи. При начальном значении 33 в runId обычный генератор даёт
кассеты в вылазках 6 и 7. Проверить просмотр старой, доставку новой, сон,
воспроизведение на ЭЛТ и паузу. В resume сверить кадр, конец, повтор, продажу
и вторую доставку. Кадр осмотра — `ly190-tv.png` в папке слота.

В слоте 13 у WorldItem и HomeItem поле `recording` хранит TapeRecording.
Ноль у старой VHS означает день рождения и не участвует в чередовании.
У остальных предметов допустим только ноль. SearchPile.Generate назначает
1 ([двор](../Assets/TrashHunter/Resources/RainYard.mp4)) или 2
([день рождения](../Assets/TrashHunter/Resources/Birthday.mp4)) по
`nextTapeBirthday` без расходования случайных чисел. GameState.ReturnHome
сохраняет выбор вместе с вещью и меняет очередь в той же операции записи.
VintageCRTDisplay.ToggleTape ищет VHS по ссылке аппарата при запуске.

## Проверка домашней VHS LY-180

~~~powershell
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckLY180 -RunTimeoutSeconds 160 -SetupTimeoutSeconds 75
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckLY180English -RunTimeoutSeconds 160 -SetupTimeoutSeconds 75
~~~

[Маршрут](../AgentScripts/Verification/CheckPileRoute.cs) начинает с двух
VHS вылазок 5 и 6. Проверить отказ записи и выбор второй кассеты, пуск,
осмотр, выключатель, розетки, разрыв связи, снятие ЭЛТ и поездку к старьёвщику.
В resume сверить кадр, конец записи, повтор, извлечение, снятие аппарата
и продажи через GameState в лавке. Кадр осмотра — `ly180-tv.png` в папке слота.
При изменении общего VideoPlayer повторить [SO-170](#проверка-трансляции-so-170).

В формате 13 у HomeItem видеомагнитофона `tapeExpedition` указывает на
`vhs-tape-a` в том же массиве home. Ноль означает пустой аппарат.
`tapeFrame` — позиция в [записи выбранной VHS](#проверка-двух-записей-vhs-ly-190).
При замене ролика сверить число кадров с VintageCRTDisplay.TapeFrames.
Кадр обновляется в памяти, попадает в обычные сохранения, при ручной паузе
и в конце выполняется Save. Признак воспроизведения в слот не входит.

## Проверка подключения видеомагнитофона LY-170

~~~powershell
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckLY170 -RunTimeoutSeconds 160 -SetupTimeoutSeconds 75
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckLY170English -RunTimeoutSeconds 160 -SetupTimeoutSeconds 75
~~~

[CheckLY170](../AgentScripts/Verification/CheckPileRoute.cs) подготавливает
два ЭЛТ и два видеомагнитофона марки `jivisi`. Расстояние от первого
телевизора до обоих приборов ровно 1,5 м. Раньше найден сломанный,
в списке он последний. У второго уже выставлены признаки диагностики
и ремонта. Маршрут проверяет пару с обеих сторон, размер подсказок,
снятие, потерю связи, перестановку, питание и продолжение из слота.
Для повторной проверки управления ЭЛТ использовать также CheckLY160.

## Проверка домашнего ЭЛТ LY-160

~~~powershell
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckLY160 -RunTimeoutSeconds 145
~~~

[CheckLY160](../AgentScripts/Verification/CheckPileRoute.cs) подготавливает
изолированный слот с двумя `vintage-crt-a` из разных вылазок без поля `use`.
Игрок переносится к целям. Ввод, попадание луча, размещение и запись слота
проверяются в Play Mode. После включения проверять материал на стекле и
отсутствие VideoPlayer. `IsPlaying` показывает наличие видеобуфера дворового эфира или VHS, включая паузу.
Установленный дома телевизор использует `HomeItem.use` из слота 13.
Кадры `ly160-inspection.png` и `ly160-floor.png` лежат в каталоге
`folder` результата. При изменении экрана повторить и проверку SO-170.

## Проверка трансляции SO-170

~~~powershell
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO170 -RunTimeoutSeconds 125
~~~

[CheckSO170](../AgentScripts/Verification/CheckSO170.cs) подбирает обычную
раскладку шестого дня с телевизором, идолом и домашней меткой. Для подбора
ContainerSearch должна быть закрыта. В изолированном слоте проверяет R,
удержание E, встречу с идолом, оба исхода, паузу, повтор и сохранение во время
эпизода. После загрузки проверяет выключенный экран, новый розыгрыш и чтение
метки. Число переключений меняется. Результаты в Logs/ItemRoutes/CheckSO170-*,
кадры room.png, visitor.png и film.png в указанном в результате каталоге SO170-*.
С LY-160 проверяются также клип PuppetShow, отсутствие звуковой дорожки,
буфер 400×300 и возврат к началу 18-секундной петли. Общий и крупный планы
сохранены в stage.png и closeup.png.
Для съёмки двух исходных изображений служит
[AuthorCrtBroadcast.Shoot](../AgentScripts/Authoring/AuthorCrtBroadcast.cs).
Он открывает Home для предпросмотра без сохранения сцены. Для проверки
игры переснимать кадры не требуется.

## Проверка редкой серии SO-160

~~~powershell
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO160 -RunTimeoutSeconds 100 -SetupTimeoutSeconds 65
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO160English -RunTimeoutSeconds 100 -SetupTimeoutSeconds 65
~~~

Оба входа в [CheckSO140.cs](../AgentScripts/Verification/CheckSO140.cs)
используют штатный каталог, слот после двух выплат и 1000 ₽. RU проверяет
установку ручки у электрика и оценку того же radio-b, EN — целый radio-a
с чаем. Проверить обе фазы, отказы для обычной и непроверенной серии,
три записи в журнале и отсутствие заявки после загрузки. Слоты в Logs/SO160/,
результаты в Logs/ItemRoutes/. Переход после SV-04 проверяет CheckSO150.

## Проверка заказа SV-04 SO-150

~~~powershell
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO150 -RunTimeoutSeconds 100 -SetupTimeoutSeconds 65
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO150Power -RunTimeoutSeconds 100 -SetupTimeoutSeconds 65
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO150English -RunTimeoutSeconds 100 -SetupTimeoutSeconds 65
~~~

[CheckSO150](../AgentScripts/Verification/CheckSO150.cs) начинает дома после
пятой вылазки с оплаченной заявкой SV-17, открытой мастерской и 2000 ₽.
В каждом маршруте проверить route и resume. По порядку проверяются
трещина и рейка с чаем, ремонт питания у электрика и целая лампа на EN.
Слоты в Logs/SO150/, результаты в Logs/ItemRoutes/. Переход от активного
SV-17 к предложению SV-04 проверяет CheckSO140Repair ниже.

## Проверка заказа SV-17 SO-140

~~~powershell
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO140 -RunTimeoutSeconds 100 -SetupTimeoutSeconds 65
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO140Repair -RunTimeoutSeconds 100 -SetupTimeoutSeconds 65
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO140English -RunTimeoutSeconds 100 -SetupTimeoutSeconds 65
~~~

[CheckSO140](../AgentScripts/Verification/CheckSO140.cs) начинает дома после
пятой вылазки с направлением в ломбард. Во всех трёх случаях каталог штатный.
Слоты в Logs/SO140/, отчёты в Logs/ItemRoutes/. Проверить обе фазы.
RU проходит повторный поиск и оценку редкого radio-a, Repair — установку
dial-b на radio-b с бонусом чая, English — сдачу обычного radio-c.
При изменении генератора для подбора примеров можно отдельно вызвать
CheckSO140.FindSamples через script run в Edit Mode при закрытой ContainerSearch.
Метод открывает двор аддитивно, закрывает без сохранения и возвращает
подходящие номера примеров и пропуски генерации.

## Проверка заказов SO-130

~~~powershell
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO130 -RunTimeoutSeconds 90 -SetupTimeoutSeconds 65
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO130English -RunTimeoutSeconds 90 -SetupTimeoutSeconds 65
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO090 -RunTimeoutSeconds 90 -SetupTimeoutSeconds 65
~~~

[CheckSO130](../AgentScripts/Verification/CheckSO130.cs) подготавливает
слот формата 13 в Logs/SO130/ с завершённым показом проигрывателя.
В копии каталога игровые заказы заменены проверочным РП-07. Копия
передаётся через SessionState по ключу с путём слота.
Restore удаляет ключ. В обычной игре проверочной заявки нет.
Нужны обе фазы каждого варианта. RU сдаёт вещь с чаем в первой сессии
и загружает выполненный заказ. EN загружает активный заказ и сдаёт вещь
без чая. Проверяются движение кадров, луч на прилавок, кнопки, тексты и
размеры полей, журнал, сон, сохранение, отказ записи и повторное подтверждение.
CheckSO090 использует штатный каталог. Отчёты остаются в Logs/ItemRoutes/.

## Проверка диагностики SV-04 SO-120

~~~powershell
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO120 -RunTimeoutSeconds 90 -SetupTimeoutSeconds 65
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO120English -Phases route -RunTimeoutSeconds 90 -SetupTimeoutSeconds 65
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO070 -RunTimeoutSeconds 90 -SetupTimeoutSeconds 65
~~~

[CheckSO120](../AgentScripts/Verification/CheckSO120.cs) использует отдельный
слот в Logs/SO120/. В обычном дворе на шестой день генератор v52 выдаёт
лампу с обрывом. После осмотра, возврата и урока у электрика проверка
воспроизводит копию той же вылазки с полученными навыками. Сравниваются
текст осмотра и массив world. Для положительной проверки C-126 временно
включается признак автомойки в памяти. Вторая Play-сессия читает записанный
слот с лампой в руке. Обе фазы заканчиваются с открытым осмотром.
Английский вариант повторяет маршрут. CheckSO070 проверяет прежний урок.
Результаты сохраняются в Logs/ItemRoutes/.

## Проверка оценщика LY-110

В Edit Mode проверить в Appraiser.unity стыки трёх циклов, подъём
карточки, зазоры у стола и положение ног. Затем выполнить
[маршрут SO-110 и продолжение](#проверка-оценщика-so-110).
Для проверки общей камеры и бокового меню повторить [киоск](#проверка-выплаты-в-киоске-so-050).

~~~powershell
unity command script run --caller plugin --skill unity-pipeline --project-path 'F:\UnityProjects\Trash-Hunter' --format json -- --file AgentScripts/Verification/CheckSO110.cs --entry CheckSO110.Sample
~~~

По E на оценщике и столе проверяются переключение на посетителя,
подъём карточки при выборе, видимость кистей и головы справа от меню,
сохранение ракурса и восстановление вида после Esc. В каталоге прогона
сверить appraiser.png и compare.png. [Отчёт LY-110](sessions/2026-12-30-ly110-appraiser.md).

## Проверка оценщика SO-110

~~~powershell
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO110 -RunTimeoutSeconds 160 -SetupTimeoutSeconds 90
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO110English -Phases route -RunTimeoutSeconds 160 -SetupTimeoutSeconds 90
~~~

[CheckSO110](../AgentScripts/Verification/CheckSO110.cs) использует отдельный
слот в `Logs/SO110/` и двух одинаковых SV-17 из разных вылазок. На RU
проверяются розыгрыш серии, открытие адреса в ломбарде, дверь дома,
поездка, проверка и возврат. Продолжение загружает кабинет, затем сравнивает
цены и проверяет продажу. На EN проверяются условия и результат услуги.
Кадр кабинета и результаты остаются в Logs/ItemRoutes/CheckSO110*/.
[Сценарий создания](../AgentScripts/Authoring/AuthorAppraiser.cs)
предназначен для однократного создания отдельной сцены.

## Проверка электрика LY-100

В Edit Mode проверить два цикла, стыки, контакт жала с каждой клеммой,
пальцев с платой и корпуса с ковриком. Затем запустить по очереди
[ремонт](#проверка-мастерской-электрика-so-100) и
[урок](#проверка-диагностики-sv-04-so-120).

~~~powershell
unity command script run --caller plugin --skill unity-pipeline --project-path 'F:\UnityProjects\Trash-Hunter' --format json -- --file AgentScripts/Verification/CheckSO100.cs --entry CheckSO100.Sample
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO100 -RunTimeoutSeconds 160 -SetupTimeoutSeconds 90
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO120 -RunTimeoutSeconds 160 -SetupTimeoutSeconds 90
~~~

В SO-100 сверить движение кисти при обращении и после отмены,
повторное обращение по E и восстановление слота. Кадры в Logs/ItemRoutes
показывают список у мастера и работу с клеммами. В SO-120 проверяется
реакция при показе SV-04. [Результаты LY-100](sessions/2026-12-30-ly100-electrician.md).

## Проверка мастерской электрика SO-100

```powershell
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO100 -RunTimeoutSeconds 70 -SetupTimeoutSeconds 55
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO100English -Phases route -SetupTimeoutSeconds 55
```

Сценарий открывает отдельный слот в `Logs/SO100/`. Он проводит предъявление
РП-07, ранний ремонт у старьёвщика и изучение записи кассетника, затем
проверяет доступ и проезд из дома, диагностику и оплату у верстака. Фаза
продолжения загружает мастерскую при нулевых остатках, проверяет возврат
после отказа записи и блокировку нового выезда при нуле каждой шкалы.
Английская фаза отдельно проверяет текст и размеры предложения по
кассетнику при нехватке денег. Результаты и кадр помещения сохраняются
под `Logs/ItemRoutes/CheckSO100*/`.

Сцену создал Editor entrypoint `AuthorRepairShop.Create`. В ней повторно
использованы верстак, шкаф, предметные модели, материалы и светильник
из проекта. Интерактивные цели двери и верстака привязаны к
`SettlementSession`, игрок и HUD подключены через `SearchSceneScope`.

## Проверка владельца ломбарда LY-090

В Edit Mode проверить [три цикла, положение лупы и зазор над столом](../AgentScripts/Verification/CheckSO090.cs).
Затем выполнять команды по очереди из корня проекта.

~~~powershell
unity command script run --caller plugin --skill unity-pipeline --project-path 'F:\UnityProjects\Trash-Hunter' --format json -- --file AgentScripts/Verification/CheckSO090.cs --entry CheckSO090.Sample
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO090 -RunTimeoutSeconds 160 -SetupTimeoutSeconds 90
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO130 -RunTimeoutSeconds 160 -SetupTimeoutSeconds 90
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO130English -RunTimeoutSeconds 160 -SetupTimeoutSeconds 90
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO080 -RunTimeoutSeconds 160 -SetupTimeoutSeconds 90
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckLY060 -Phases route -RunTimeoutSeconds 160 -SetupTimeoutSeconds 90
~~~

SO-080 проходит от входа к прилавку и обратно. SO-090 проверяет E, выкладку,
скупку РП-07 и после загрузки сдачу штатного заказа SV-17 за 430 ₽.
В SO-130 ЛКМ по стеклу фиксирует
ракурс. Проверяются возврат к часам, подъём лупы при показе, смешанный набор,
возврат к ходьбе и [сдача тестового заказа](#проверка-заказов-so-130).
Кадры в Logs/ItemRoutes. LY-060 проверяет общие компоненты в лавке.
[Результаты LY-090](sessions/2026-12-30-ly090-broker.md).

## Проверка скупки в ломбарде SO-090

~~~powershell
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO090 -RunTimeoutSeconds 60 -SetupTimeoutSeconds 55
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO090English -Phases route -RunTimeoutSeconds 60 -SetupTimeoutSeconds 55
~~~

[CheckSO090](../AgentScripts/Verification/CheckSO090.cs) создаёт слот
в `Logs/SO090/` и сравнивает цену одного РП-07 у двух покупателей до
и после ремонта. В ломбарде открывает окно через E у прилавка, проверяет
отказы приёмки, отмену, отказ записи и подтверждение с клавиатуры.
Фаза `resume` проверяет сохранение продажи в новой Play-сессии.
Сценарий восстанавливает параметры Editor и возвращает аппаратный ввод.
`AuthorPawnshop.AddSaleInput` добавляет корневой EventSystem из сцены
старьёвщика через Editor к уже созданному ломбарду.

## Проверка визита в ломбард SO-080

```powershell
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO080 -RunTimeoutSeconds 55 -SetupTimeoutSeconds 55
```

Сценарий создаёт изолированный слот в `Logs/SO080/`. Первая сессия
проверяет доступ до и после показа РП-07, путь через домашнюю дверь,
расход, повтор, прилавок, возврат, сон и ограничение списания по остатку.
Вторая сессия загружает визит при 0/0, проверяет повтор выхода после отказа
записи и блокировку нового визита при нуле каждой шкалы. В
`Logs/ItemRoutes/CheckSO080-*/` остаются результаты двух фаз, команды
и кадры помещения и витрины. Результат зафиксирован в
[отчёте SO-080](sessions/2026-12-27-so080-pawnshop.md).

Сцена создана через Editor entrypoint `AuthorPawnshop.Create`.
Она использует существующие материалы убежища, прилавок и шкаф
старьёвщика и модели находок. Геометрия решётки, витрин и табличек
собрана в Unity. `AuthorPawnshop.UpdateLayout` выставляет фасады на
существующей сцене. Исходники сценариев находятся в `AgentScripts/`.

## Проверка старьёвщика LY-060 и LY-070

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckLY060 -RunTimeoutSeconds 90 -SetupTimeoutSeconds 60
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckLY060English -RunTimeoutSeconds 90 -SetupTimeoutSeconds 60
```

[CheckLY060](../AgentScripts/Verification/CheckSO070.cs) проверяет полный цикл Ledger,
подход с клавиатуры, наведение мышью, E на продавце и прилавке, возврат на
прежнее место, выкладку, продажу и клик. В следующей Play-сессии проверяет
продажу по слоту, отмену и повтор показа РП-07. В папке прогона остаются
counter.png, presentation.png и на RU также walk.png. Выход через дверь
с движением вдоль прилавка проверяет CheckSO080. Для замера пальцев в Edit Mode
использовать [CheckLY060.Sample](sessions/2026-12-30-ly070-reaction.md#проверки).

## Проверка направления в ломбард SO-070

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO070 -RunTimeoutSeconds 55 -SetupTimeoutSeconds 55
```

[CheckSO070](../AgentScripts/Verification/CheckSO070.cs) начинает с изолированного
слота после первой продажи в сцене старьёвщика. Поручение, предъявление,
наводку по метке и урок подтверждает через кнопки действующего окна диалога.
В той же сессии проверяет отказ записи, ремонт и сюжетный запрет продажи.
В отдельной Play-сессии открывает тот же слот и повторно читает направление.

## Проверка рулетки и счётчика SO-060

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO060 -RunTimeoutSeconds 80 -SetupTimeoutSeconds 85
```

[Маршрут](../AgentScripts/Verification/CheckSO060.cs) выбирает обычную
партию с обеими находками, проверяет удержание E, габариты, переноску,
отказ записи, перевозку, домашнее размещение и продажу после запуска
новой Play-сессии. Скрипт [авторинга](../AgentScripts/Authoring/AuthorMechanicalFinds.cs)
создаёт исходные префабы в `Resources/MechanicalFinds`. В `ItemTest` обе
вещи появляются рядом с ручкой настройки. Сцены обновлять не требуется.

## Проверка продавца киоска LY-080

В Edit Mode через Pipeline запустить замер опоры и стыка цикла Wipe.

```powershell
$flags = @('--caller','plugin','--skill','unity-pipeline','--project-path','F:/UnityProjects/Trash-Hunter','--format','json')
unity command script run @flags -- --file AgentScripts/Verification/CheckSO030.cs --entry CheckSO050.Sample
```

[Проверка выплаты](#проверка-выплаты-в-киоске-so-050) включает движение руки,
остановку, повторное E, поворот головы, положение меню, рук и товара, возврат
позиции и поворота камеры. Кадры kiosk-route.png и kiosk-resume.png сохраняются
в каталоге прогона. [Проверка киоска и мебели](#проверка-киоска-и-мебели-fd-130)
включает подход пешком, обращение к продавцу, покупку воды и заварки.
Для проверки общей реакции в лавке использовать CheckLY060.

## Проверка выплаты в киоске SO-050

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO050 -RunTimeoutSeconds 60
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckSO050English -Phases route -RunTimeoutSeconds 60
```

Сценарии в [CheckSO030.cs](../AgentScripts/Verification/CheckSO030.cs)
создают отдельный автослот с несколькими билетами и идут к киоску через
игровое взаимодействие. Проверяют формулу дня находки, отказ записи,
повторное предъявление, покупку за выигрыш и поля графика долга. Русский
маршрут продолжает тот же слот в отдельной Play-сессии. Английский
маршрут проверяет тексты и размеры в окне предъявления.

## Проверка стирания билета SO-040

Маршруты `CheckSO040Loss`, `CheckSO040Win` и `CheckSO040Jackpot`
запускаются через [RunItemRoute.ps1](../AgentScripts/Verification/RunItemRoute.ps1)
с фазами route и resume. Фиксированные ID прохождения дают штатные билеты
с тремя исходами. Фаза resume открывает тот же слот в отдельной Play-сессии.
`CheckSO030Used` и `CheckSO030Torn` проверяют отказ в стирании у использованного
билета и билета с надорванным номером. Файл сценариев —
`AgentScripts/Verification/CheckSO030.cs`.

## Проверка лотерейных билетов SO-030

[Команды и результаты SO-030](sessions/2026-12-26-so030-lottery-tickets.md#проверки).
`CheckSO030.InspectGeneration` проверяет штатные раскладки в Edit Mode
при закрытой сцене ContainerSearch. Сценарии `CheckSO030Intact`,
`CheckSO030Used` и `CheckSO030Torn` запускаются через `RunItemRoute.ps1`
с фазами route и resume. Runner записывает один кадр домашнего осмотра
в каталоге отчёта каждого сценария.

Текстуру пересобирает `AgentScripts/Authoring/BuildLotteryTicketTexture.py`
через Pillow, модель и префаб сохраняет `AuthorLotteryTicket.Install`
через Unity Pipeline. Сцены менять не требуется.

## Проверка тайников SO-020

[Команды и результаты SO-020](sessions/2026-12-26-so020-loot-caches.md#проверки).
Проверка генерации запускается в Edit Mode, когда сцена ContainerSearch
закрыта. Маршруты через `RunItemRoute.ps1` используют отдельные автослоты
и фиксированные ID прохождения, найденные штатным генератором. Для
проверок продолжения фаза resume запускается после route на том же слоте.

## Сквозная приёмка FD-240

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD240 -RunTimeoutSeconds 125
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD240Recovery -RunTimeoutSeconds 80
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD190Tea -RunTimeoutSeconds 80
```

[CheckFD200Opening](../AgentScripts/Verification/CheckFD200Opening.cs)
переиспользует стартовый бак для сценариев FD-240. Каждый начинает с пустой
папки автослота в русской локали. Основной маршрут использует один слот до
шестой вылазки, затем продолжает его из новой Play-сессии. Позиции для
взаимодействий и начальное зерно заданы проверкой. Первая продажа, переходы,
укладка, покупка и мойка используют игровой ввод. Дополнительные продажи и
употребление купленных припасов вызывают штатные операции состояния.

Сценарий восстановления оставляет первую вылазку пустой, спит и проверяет
гарантированные безопасные еду и воду после холодного продолжения. Чайная
ветка проверяет расход бонуса пустым рейсом в отдельном слоте. JSON, автослоты
и кадры остаются в `Logs/ItemRoutes/`.

## Проверка первой странной находки FD-230

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD230 -RunTimeoutSeconds 125
```

[CheckFD230](../AgentScripts/Verification/CheckFD230.cs) продолжает отдельный
слот после первой продажи и проходит дни 2–7. Сценарий проверяет домашнюю
метку, смену дней, пропуск идола, паузу с камерой на предмете, раскрытие и
поворот глаза, ограничения по четырём направлениям, прохождение за спиной
идола, запись наблюдения и холодную загрузку. После загрузки
сценарий проверяет запаздывание, точность взгляда, моргание и полный оборот при осмотре,
упаковку, осмотр у верстака и старьёвщика и запрет продажи. Пользовательский
слот и открытая Play-сессия не используются. Кадры лежат в `Logs/ItemRoutes/`.

Модель, исходник Blender и иконку пересобирает
[build_stone_idol.py](../AgentScripts/Blender/build_stone_idol.py) через
`blender --background --python-exit-code 1 --python AgentScripts/Blender/build_stone_idol.py`.
Через Unity Pipeline `AuthorStoneIdol.RebuildPrefab` обновляет модель и
материалы в префабе, а `AuthorStoneIdol.Install` также привязывает его к сценам.

## Проверка событий на вылазках

С GP-040 генератор v43 сохраняет событие и наводку в автослоте. С GP-070 новые партии v44 включают реальные припасы. Текущий формат слота — 13, см. [FD-100](#проверка-раскрытия-долга-fd-100).
[Правила](design/LOOT_GENERATION.md#события-на-вылазках-gp-040).
В Edit Mode `InspectEvents` сравнивает обычные партии и все события на
трёх рубежах прохождения во всех дворах. В Play Mode изолированные
маршруты проверяют обычную поездку, событие с наводкой, неожиданные
события, отказ записи, продолжение и расходование наводки.

```powershell
unity command script run --caller plugin --skill unity-pipeline --project-path 'F:\UnityProjects\Trash-Hunter' --format json -- --file AgentScripts/Verification/CheckGP010.cs --entry CheckGP010.InspectEvents --timeout 120
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP040Move -RunTimeoutSeconds 160
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP040Workshop -RunTimeoutSeconds 160
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP040PickedOver -RunTimeoutSeconds 160
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP040Lead -RunTimeoutSeconds 160
```

Маршруты подбирают воспроизводимые ID прохождения с нужными результатами
розыгрыша, затем используют обычное создание вылазки. Регрессии GP-010,
GP-020 и GP-030, которым нужна исходная партия, выбирают контрольный ID
с обычным событием. Слоты и результаты runner остаются в `Logs/ItemRoutes/`.

## Проверка фигурной укладки

С FD-050 действуют поясная сумка 12×8, рюкзак 12×12, тачка 34×26,
клетка 5 см. Формат при приёмке FD-050 — 11.
Для ручной новой игры в Editor используйте **Tools → Trash Hunter → Start From Scratch**.
По C-171 обратная совместимость форматов 1–10 не требуется. Ниже сохранены
исторические процедуры, их фикстуры и координаты нуждаются в адаптации к FD-050.
Актуальная проверка укладки выполняется так:

```powershell
unity command script eval --caller plugin --skill unity-pipeline --project-path 'F:\UnityProjects\Trash-Hunter' --format json -- --file AgentScripts/Verification/VerifyBagFootprints.cs --timeout 45
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD050Waist -RunTimeoutSeconds 75
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD050Backpack -RunTimeoutSeconds 75
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD050Cart -RunTimeoutSeconds 90
python AgentScripts/Verification/ComparePackingEconomy.py --fd050-before Logs/FD050/LootCatalog-before.json
```

[VerifyBagFootprints](../AgentScripts/Verification/VerifyBagFootprints.cs) сверяет
все записи каталога в четырёх ориентациях, совместные укладки, контрольные
грузы, размеры тачки и реальные предложения старьёвщика.
[CheckShapedInventory](../AgentScripts/Verification/CheckShapedInventory.cs)
создаёт изолированные слоты текущего формата с радио, ручкой и шкафом на тачке,
управляет HUD виртуальной мышью и клавиатурой, проверяет положение, поворот
и холодное продолжение. Runner восстанавливает настройки Editor. Кадры и
JSON-результаты остаются в `Logs/ItemRoutes/`.
[MeasurePackingModels.cs](../AgentScripts/Diagnostics/MeasurePackingModels.cs)
в Edit Mode измеряет модели из Preview Scene ItemTest, проецирует меши
на широкую сторону и возвращает маски и углы укладки. Для воспроизведения
экономики исходный каталог доступен также в `git show 4113b3b:Assets/TrashHunter/Resources/LootCatalog.json`.
Старые маршруты `CheckShapedWaist`, `CheckShapedBackpack`, `CheckShapedCatalog`,
отдельные `VerifyBagSelection`, `VerifyBagRearrangement` и `VerifyInventoryInspection`
сохраняют сценарии прежней геометрии.
[Отчёт этапа 2](sessions/2026-12-18-shaped-inventory-2.md) · [Отчёт этапа 3](sessions/2026-12-18-shaped-inventory-3.md).

## Модели больших баков

`AuthorYardContainers.Measure` снимает размеры контейнеров из трёх сцен
в `Logs/YardBinsGeometry.json`. Скрипт
[BuildYardContainerModels.py](../AgentScripts/Authoring/BuildYardContainerModels.py)
строит корпуса и выпускает FBX и карты URP/Lit. Перед повторной генерацией
выполнить `AuthorYardContainers.Measure` и восстановить
[исходные карты 2K](THIRD_PARTY_NOTICES.md#крашеная-сталь-больших-баков).
Для генерации передать Blender путь проекта после разделителя аргументов
`--`. Развёртка использует период 1,8 м на обеих осях.
`AuthorYardContainers.Install` импортирует меши и материалы, подключает
их к существующим корням контейнеров и сверяет масштаб развёртки основных
панелей и геометрию коллайдеров.

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckYardContainerService -Phases route
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckYardContainerWorkshop -Phases route
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckYardContainerResidential -Phases route
```

Маршруты проверяют вход, наведение, подбор и выход в локальных слотах.
Новый прогон сохраняет кадры в собственный каталог `Logs/ItemRoutes/YardContainer-<id>/`.
[Отчёт](sessions/2026-12-25-yard-containers.md).

## Проверка близкого осмотра FD-040

Целевой поиск проверяется в ItemTest, верстак и улика — на изолированном
домашнем слоте с обычным переходом к торговцу. Проверяются приближение,
вращение, отдаление, масштаб и поза после выхода, независимость колеса
физического хвата, чтение маркировки и отсутствие лишней записи.

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD040 -Phases route -RunTimeoutSeconds 125
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD040Workbench -Phases route -RunTimeoutSeconds 125
```

[CheckPileRoute.cs](../AgentScripts/Verification/CheckPileRoute.cs) и
[VerifyWorkbench.cs](../AgentScripts/Verification/VerifyWorkbench.cs).
Кадры поиска остаются в `Logs/ItemRoutes/GP010-*`, верстака — в `Logs/GP140/`.
[Отчёт FD-040](sessions/2026-12-21-fd040.md).

## Проверка выбрасывания из переноски FD-030

По C-187 обычный G и отпускание за окном используют общий путь
`PlaceFromBag` для содержимого сетки и руки. Два маршрута проверяют
условия C-156, попытку выбросить в препятствие, отказ записи, короткий
импульс, повторный подбор и холодное продолжение. В тачке дополнительно
проверяются исчезновение визуального груза и обе операции с рукой.

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD030Backpack -RunTimeoutSeconds 125
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD030Cart -RunTimeoutSeconds 125
```

Сценарии находятся в [CheckShapedInventory.cs](../AgentScripts/Verification/CheckShapedInventory.cs).
Отказ записи воспроизводится в отдельном слоте через временный каталог
`slot.pending`, тест убирает его в `finally`. Runner сохраняет результаты
в `Logs/ItemRoutes/` и восстанавливает Editor. [Отчёт FD-030](sessions/2026-12-21-fd030.md).

## Проверка тачки GP-050

Сетка 34×26 по FD-050, покупка за 100 ₽ и выбор переноски по C-159.
[Правила](design/LOOT_AND_INVENTORY.md#тачка-gp-050).
Основной маршрут проверяет покупку, отказ записи, переноску груза, положение
тачки после холодного продолжения, полный шкаф, несовместимую ориентацию,
выкладку, возврат, выбор прежних переносок. Дополнительный маршрут проверяет
подход и перемещение в двух других дворах. `CheckGP050Cargo` проверяет
транзакции крупной техники на сгенерированных партиях и игровые экраны Home/Trader.

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP050Cart -RunTimeoutSeconds 120
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP050Yards -Phases route -RunTimeoutSeconds 100
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP050Cargo -Phases route -RunTimeoutSeconds 100
```

Пять существующих префабов крупной техники подключаются к представлениям
верстака и прилавка через `AuthorGP050Cargo.Install`. Применять авторинг
повторно только при необходимости восстановления связей сцены. Результаты
и целевой кадр груза хранятся в `Logs/ItemRoutes/`.

## Проверка потребностей GP-070

Параметры C-161 и расход за подтверждённое отправление описаны в
[правилах](design/SURVIVAL.md#параметры-gp-070). Начиная с v44 партии сохраняют
прежний `goodsCount`, еда и вода добавляются отдельными предметами.

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP070Survival -RunTimeoutSeconds 160
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP070Yards -Phases route -RunTimeoutSeconds 160
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP060Intro -RunTimeoutSeconds 160
```

Первый маршрут проверяет начало с 0/0, отмену и подтверждение, восполнение,
поездку к старьёвщику, ноль до и после списания, переноску и разбор излишков
после холодной загрузки. Дополнительный использует изолированную фикстуру
`AgentScripts/Fixtures/gp070-departure.json`, проверяет конкретную отправку,
образцы трёх обычных дворов и старые манифесты. GP-060 проверяет холодное
продолжение съеденной пищи и радио. Кадры и JSON сохраняются в
`Logs/ItemRoutes/`.

## Проверка здоровья GP-080

[Параметры C-162](design/SURVIVAL.md#параметры-gp-080): риск и скрытый исход
еды сохраняются в манифесте v45, остатки эффектов и серия медпомощи — в автослоте.

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP080Health -RunTimeoutSeconds 160
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP080HealthEnglish -Phases route -RunTimeoutSeconds 75
```

Маршрут использует пустой изолированный слот, воспроизводимый seed и
контрольную кассу. Сверяет выборку риска, безопасную первую порцию, признаки
на месте и домашнюю оценку, помощь при трёх размерах кассы с отказом записи,
сохранение добычи и риска при продолжении, параметры бегового бонуса, отравление,
переход домой с эффектом, холодное продолжение, раздельные настройки комфорта
и завершение таймеров. Кадр меню комфорта и результаты — `Logs/ItemRoutes/`.

## Проверка магазина и календаря GP-090

[Правила C-163](design/SURVIVAL.md#магазин-и-календарь-gp-090). Из убежища
P открывает магазин, стрелки выбирают товар, Enter покупает, Esc возвращает
домой. Купленные порции доступны в U. HUD показывает номер дня.

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP090Shop -RunTimeoutSeconds 160
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP090ShopEnglish -Phases route -RunTimeoutSeconds 75
```

Первый маршрут проверяет начало с нулевой кассой, отмену, найденную порцию
и покупные копии, отказ записи, заполненный запас, холодное продолжение
двух одинаковых покупок в активной вылазке, употребление и визит к старьёвщику
по правилам дня. Касса после первой вылазки задаётся контролируемым снимком.
Английский маршрут читает старый слот v44 и проверяет покупку и текстовые
границы магазина. `CheckGP060Cart` и `CheckGP060HomeEnglish` проверяют
подсказки четырёх направлений, переноски и магазина; `CheckGP060Intro`
проверяет расширенную домашнюю панель с верстаком. Результаты и кадр
магазина остаются в `Logs/ItemRoutes/`.

## Проверка дня и сна FD-080

[Правила C-179](design/SURVIVAL.md#день-и-сон-fd-080). Ниже сохранены команды
этапа FD-080 для формата 12 и прежнего управления дома. При сквозной приёмке
FD-240 используется [актуальный маршрут восстановления](#сквозная-приёмка-fd-240)
через физическую дверь и открытый бак.

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD080Evening -RunTimeoutSeconds 85
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD080Morning -RunTimeoutSeconds 85
```

Первый маршрут продолжает слот после пустого возвращения. Он проверяет запрет
второго выхода, отказ записи сна и переход дня по E у постели. Второй
продолжает слот после сна, выходит в служебный двор и употребляет найденные
еду и воду при пустом кошельке. Результаты сохраняются в `Logs/ItemRoutes/`.

## Проверка поездок и истощения FD-090

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD090Travel -RunTimeoutSeconds 125
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD080Morning -RunTimeoutSeconds 110
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP080Health -RunTimeoutSeconds 150
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP070Survival -RunTimeoutSeconds 150
```

`CheckFD090Travel` проверяет стоимость на экране отправления, отмену и
отказ записи, отсутствие расхода на обратной дороге и повторном визите,
загрузку, ночную границу и запрет выезда при нуле каждой шкалы.
`CheckFD080Morning` проверяет первую вылазку, пустой рейс и восполнение
на следующий день. На поздней вылазке сравнивает скорость движения и
усилие физического хвата, проверяет камеру, звук и настройку затемнения.
`CheckGP080Health` проходит серию медпомощи со второй вылазки, сохраняет
отравление, продолжает его после загрузки и сверяет настройки комфорта.
`CheckGP070Survival` повторяет первую продажу, заполнение запаса и
проверку партий на трёх дворах.
Результаты runner сохраняются в `Logs/ItemRoutes/`.

## Проверка раскрытия долга FD-100

Формат автослота — 13. Три действующие фикстуры GP-010 и GP-070 сохраняют
прежние партии с текущим состоянием долга. По C-171 для игры нужен новый
слот. Исходные файлы прежних слотов остаются на диске.

~~~powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD100Notice -RunTimeoutSeconds 125
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD100NoticeEnglish -Phases route -RunTimeoutSeconds 125
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP100Debt -RunTimeoutSeconds 180
~~~

Первые два маршрута проверяют скрытый долг, пятое возвращение, отказ записи,
текст письма, подтверждение и размеры панели. С FD-120 письмо открывают по E
на столе после возврата. Русский маршрут включает
холодное продолжение непрочитанного письма и переход через сон к шестой
вылазке. Проверка GP-100 использует сроки FD-100.

## Проверка звонков LY-140

[Правила](design/STORY.md#звонки-коллекторов-ly-140) · [отчёт](sessions/2026-12-31-ly140-calls.md).
Использовать в Edit Mode при остановленной игре, по одному запуску.

~~~powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP100DebtCalls -RunTimeoutSeconds 180 -SetupTimeoutSeconds 60
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP100Debt -RunTimeoutSeconds 180 -SetupTimeoutSeconds 60
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP100DebtEnglish -Phases route -RunTimeoutSeconds 180
~~~

Первый маршрут моделирует состояние перед 14-й вылазкой. Проверяет полный
расчёт и оплату в срок, отказ записи обоих действий, F5, варианты дня со
звонком и без него, паузу в меню и сумке, холодное продолжение во дворе.
Для повторяемости подбираются ID партий, перед показом во дворе остаток
таймера сокращается до 0,05 с. Случайные задержки отдельно сверяются
на 10 000 начальных значений. Два других маршрута проверяют просрочку,
передачу долга, текст и размеры панели. В русской фазе resume дополнительно
проверяются звонок в лавке и сохранность серии до оплаты или поражения.
По C-225 CheckGP100Debt начинает ускоренные поездки с полными шкалами
300/300. Контролирует ограничение прироста, восстановление на 30%, 50%
и 100%, HUD, расход и сохранение остатков выше 100 после перезапуска Play Mode.
Входящие и реплики открывает ExpeditionView. Сумма и просрочка живут
в Debt независимо от ответа. Новые поля слота 13 по умолчанию нулевые,
старое сохранение после передачи не разыгрывает первый звонок задним числом.

## Проверка встречи LY-150

[Постановка](design/STORY.md#встреча-с-коллекторами-ly-150) · [отчёт](sessions/2026-12-31-ly150-collectors.md).
При остановленной игре из корня проекта выполнить

~~~powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP100Debt -RunTimeoutSeconds 180 -SetupTimeoutSeconds 60
~~~

[CheckPileRoute](../AgentScripts/Verification/CheckPileRoute.cs) ускоряет
поездки и перед выходом № 15 назначает звонок с задержкой 12 с. В route
сверить две модели, кивок, приближение каждой кисти одновременно с откликом
камеры, падение, возврат вида, паузу звонка и отказ записи. Кадры
`collectors-*.png` в папке слота под `Logs/ItemRoutes` нужны для оценки жестов
и контакта с землёй. В resume продолжить из слота с одним затемнением.
После Esc проверка ещё дважды вызывает StartDebtEncounter на том же
неподтверждённом состоянии для качания без затемнения и отключения обоих
эффектов. Сверить штраф, возврат домой, оплату, предупреждение и поражение.

Оба клипа Encounter в [префабе](../Assets/TrashHunter/Resources/Collectors.prefab)
выбираются в LateUpdate по времени камеры. Контакты через 50 и 68 интервалов
при 30 кадрах/с. При смене клипов сверить FirstBlow и SecondBlow в SearchSession.

## Проверка долга GP-100

Отказ прежнего формата 12 проверяется отдельным изолированным слотом.

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP100Debt -RunTimeoutSeconds 180
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP100DebtEnglish -Phases route -RunTimeoutSeconds 160
```

Маршруты проверяют график и зачёт выплат, фактические продажи, остаток
основного долга, последний обычный и последний просроченный взносы, переход
к коллекторам, движение камеры и затемнение первой встречи, холодное
продолжение незавершённой встречи, настройки комфорта, отказ записи,
поражение и замену слота. Результаты остаются в `Logs/ItemRoutes/`.

## Проверка дома FD-120

`AuthorFD120Home.Apply` добавляет цели в `Home.unity` через подключённый
Editor. Новый вход находится рядом с дверью. Старые слоты формата 13
загружаются у входа, если в них отсутствует `hasHomePlayerPose`.

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD120Start -Phases route -RunTimeoutSeconds 160
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD120Home -RunTimeoutSeconds 160
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD120HomeEnglish -Phases route -RunTimeoutSeconds 160
```

Стартовый прогон проверяет новый слот, управление и выход к первому баку.
Основная фикстура ставит игрока перед пятым выездом и проверяет цели,
отмену, смену переноски, размещение, обе секции, выезды, возвраты,
письмо, платёж и сон. Фаза `resume` проверяет уже записанный автослот после
нового входа в Play Mode. Логи и кадр проверки письма сохраняются в
`Logs/ItemRoutes/`. [Правила дома](design/ART_DIRECTION.md#дом-от-первого-лица-fd-120).

## Проверка киоска и мебели FD-130

`AuthorFD130Kiosk.Apply` через Pipeline настраивает проход рядом с открытой
входной дверью, площадку и прилавок в `Home.unity`. Запускать в Edit Mode
с закрытой сценой Home и скомпилированным `HomeFixtureKind.Shop`.

```powershell
$pipeline = @('--caller','plugin','--skill','unity-pipeline','--project-path','F:/UnityProjects/Trash-Hunter','--format','json')
unity command script run @pipeline -- --file AgentScripts/Authoring/AuthorFD130Kiosk.cs --entry AuthorFD130Kiosk.Apply
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD130Kiosk -RunTimeoutSeconds 160
```

`route` ведёт героя по площадке и обратно виртуальной клавиатурой, проверяет
покупку, два отказа интерфейса и отказ записи, готовит чай и проверяет рисунки
при повторном E и конечных положениях мебели. `resume` заново загружает слот
и сверяет деньги, воду, лампу, открытое положение обеих деталей и рисунки.
Результаты и `kiosk.png` остаются в `Logs/ItemRoutes/`.

## Проверка покупки верстака FD-140

`AuthorFD140Workbench.Apply` связывает сцену Home с моделью, коллизией,
светом и объявлением. Скрипт запускается в Edit Mode с закрытой сценой
Home. Для проверки записанной сцены повторный авторинг не требуется.

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD140Workbench -RunTimeoutSeconds 125
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD140WorkbenchEnglish -Phases route -RunTimeoutSeconds 125
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD120Home -RunTimeoutSeconds 125
```

Русский маршрут создаёт новый слот, проверяет отказ при нулевом балансе,
первую поездку, осмотр радио в руках, продажу и покупку воды. После этих
действий тест задаёт ровно 300 ₽ и набор предметов для проверки оплаты и
рабочих режимов. `resume` проверяет покупку в заново загруженном слоте.
Английский маршрут проверяет размеры надписи на бумаге и диалог объявления.
FD-120 проверяет обе секции и сохранение размещённой вещи.
Отчёты и кадры остаются в `Logs/ItemRoutes/`.

## Проверка струи FD-170

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD170Hose -RunTimeoutSeconds 160
```

Маршрут использует отдельный слот Home с СВ-04, радио и чайником. Виртуальный
ввод проверяет шкаф, кран, шланг, струю и поворот вещи. Временная преграда
перекрывает луч на пути к грязи. Фаза `resume` проверяет новую Play-сессию
из того же слота. Логи и кадры остаются в `Logs/ItemRoutes/`.

## Проверка каталога мойки FD-180

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD180Wash -RunTimeoutSeconds 160
```

Маршрут берёт все варианты с уценкой за грязь из `LootCatalog` и добавляет
отремонтированные состояния для вещей с услугой мастера. В Home он
сверяет наличие моделей, проверяет W на купленном верстаке и промывает маски
реальной струёй с разных поворотов и позиций перед раковиной. Отдельно
проверяются выставление пульта через шкаф, хват шланга, частичная мойка и
купленная автомойка. Холодное продолжение сверяет маску пульта, ремонт,
готовность партии и оплату двух вымытых вентиляторов.
`catalog.json` в папке слота содержит число ячеек и цены по вариантам.

## Проверка чая и продажи FD-190

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD190Tea -RunTimeoutSeconds 80
```

Маршрут загружает отдельный слот формата 13 с чайником, разыгрывает заварку,
выезды и возвраты. Для воспроизводимых цен проверка подставляет заданный груз
в тестовую вылазку через валидацию автослота. В Trader проверяются подписи,
смешанная сделка, квитанция и выручка. Новая Play-сессия продолжает пустой
рейс из того же слота, проверяет погашение активации при возврате, следующий
рейс без чая и отложенную продажу из запаса.

## Проверка первого бака FD-200

Запускать в Edit Mode. Основной маршрут подбирает сумку, безопасные
сухари, воду и радио с земли. После холодного продолжения он возвращает
радио домой, выполняет сон и едет к большому навалу без продажи. Вторая
команда повторяет подбор на другой раскладке. Runner изолирует автослот
и ввод, останавливает свой Play Mode и возвращает настройки.

```powershell
& 'AgentScripts/Verification/RunItemRoute.ps1' -Check CheckFD200Starter -RunTimeoutSeconds 80
& 'AgentScripts/Verification/RunItemRoute.ps1' -Check CheckFD200Alternate -Phases route -RunTimeoutSeconds 80
```

Итоговые JSON и игровой кадр сохраняются в `Logs/ItemRoutes/`.

## Проверка света дворов FD-210

`Survey` проверяет сохранённые сцены и снимает кадры в `Logs/YardStudy/`.
Не запускать `AuthorCourtyards.Apply` или `AuthorFD210Yards.Apply` поверх
сохранённых сцен. Генерация перезаписывает отделку и возвращает статичных
птиц в меш SecondYard. Для проверки посадки ворон после LY-020 открыть
сохранённую SecondYard и выполнить [SeatCrows.Check](../AgentScripts/Authoring/SeatCrows.cs)
через Pipeline. `SeatCrows.Apply` предназначен только для исходного меша LY-010.

С 27.12.2026 [AuthorCourtyards](../AgentScripts/Authoring/AuthorCourtyards.cs) задаёт окружение и свет в четырёх сценах
через Unity Editor. Параметры прожектора игрока хранятся в `SearchPlayer`.
Маршруты запускать последовательно в Edit Mode.

```powershell
unity command script run --caller plugin --skill unity-pipeline --project-path 'F:\UnityProjects\Trash-Hunter' --format json -- --file AgentScripts/Authoring/AuthorCourtyards.cs --entry AuthorCourtyards.Survey --timeout 120
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD210Starter -RunTimeoutSeconds 80
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD210Service -Phases route -RunTimeoutSeconds 80
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD210Workshop -Phases route -RunTimeoutSeconds 80
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD210Residential -Phases route -RunTimeoutSeconds 80
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD210Cart -Phases route -RunTimeoutSeconds 80
```

После [доработки дворов](sessions/2026-12-27-yard-walk.md) Survey проверяет также
меши опавших листьев и наличие шейдера луж. Кадры Gate и Jump показывают
обзор изнутри у самой решётки, Water — блики и контур воды. При Apply
сохраняются отдельные меши листьев, в игре используется копия каждого меша.
В CheckFD210Starter маршрут записывает два кадра белья с фиксированной
камеры, проверяет перемещение листьев при ходьбе W и высоту камеры
при прыжке у решётки. Кадры остаются в Logs/ItemRoutes/FD200-*/.

Маршрут первого бака начинает новую игру и продолжает её после холодной
загрузки до второго двора. Три больших двора проверяют F, E, хват ЛКМ,
выход из бака и возврат домой. Отдельный маршрут проверяет F около ручки
тачки и во время хвата. `CheckFD210Service` сохраняет пары `container-light-*.png`
и `white-card-*.png` в каталоге прогона `Logs/ItemRoutes/YardContainer-*/`.
Три кадра карточки показывают выключенный свет, включённый свет и тень
от преграды из одной позиции камеры.

С LY-020 `CheckFD210Workshop` также проверяет стаю, подход к баку с W
и пишет в JSON время кадра для двух ракурсов по 240 кадров в каждом.
Кадры `wire-wide.png` и `wire-near.png` лежат в `result.folder`.
Условия и исходные замеры — [в отчёте LY-020](sessions/2026-12-29-ly020-flock.md).

В [LY-030](sessions/2026-12-29-ly030-flight.md) добавлены проход справа
от бака с W/S, повтор, F5 рядом со стаей и поиск после загрузки. Кадры
`launch.png`, `turn.png`, `landing.png` лежат в том же каталоге прогона.
Для проверки траекторий в чистой SecondYard вызвать `SeatCrows.CheckFlight`
в Edit Mode. `SeatCrows.AddFlight` уже выполнен, повторять не нужно.

В [LY-040](sessions/2026-12-29-ly040-yards.md) добавлены проверки белья
в CheckFD210Starter при входе и продолжении, а в CheckFD210Residential —
альтернативный вид балконов, F5 и сравнение находок. Из одной чистой сцены
в Edit Mode через Pipeline запустить [DressYards.Check](../AgentScripts/Authoring/DressYards.cs)
для проверки вариантов в обеих сохранённых сценах. Исходная сцена вернётся.
DressYards.Apply уже выполнен. Генераторы дворов затрут привязки деталей.

В [LY-050](sessions/2026-12-29-ly050-stairwell.md) CheckFD210Residential
использует вылазку № 5 с билетом и светом в подъезде. Проверяет порядок
включения окон при входе и после F5. CheckYardContainerResidential с
`-Phases route` проверяет визит без сценки. В Edit Mode из одной чистой
сцены вызвать через Pipeline [CheckGP010.InspectStairwell](../AgentScripts/Verification/CheckGP010.cs)
для сравнения партий, билетов и наводок. [LightStairwell.Apply](../AgentScripts/Authoring/LightStairwell.cs)
уже выполнен. Для проверки повторять его не нужно.

## Проверка ссоры LY-130

В единственной чистой сцене Edit Mode выполнить из корня проекта в PowerShell.

```powershell
$flags = @('--caller','plugin','--skill','unity-pipeline','--project-path','F:\UnityProjects\Trash-Hunter','--format','json')
unity command script run @flags -- --file AgentScripts/Verification/CheckGP010.cs --entry CheckGP010.InspectStairwell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckYardContainerResidentialArgument -Phases route -RunTimeoutSeconds 100 -SetupTimeoutSeconds 70
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckYardContainerResidentialArgumentMove -Phases route -RunTimeoutSeconds 100 -SetupTimeoutSeconds 70
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD210Residential -Phases route -RunTimeoutSeconds 100 -SetupTimeoutSeconds 70
```

[InspectStairwell](../AgentScripts/Verification/CheckGP010.cs) считает долю ссор
среди визитов без полива и включения окон и сравнивает пары снимков.
[Маршруты](../AgentScripts/Verification/CheckYardContainer.cs) проверяют жесты,
F5 с позиции на прежней ступеньке, решётку, уход во время переезда и
контрольный визит с поливом и светом. [Отчёт](sessions/2026-12-30-ly130-neighbours.md).

## Проверка полива LY-120

В одной чистой сцене Edit Mode выполнить [InspectStairwell](../AgentScripts/Verification/CheckGP010.cs).
Проверка охватывает оба независимых события в ResidentialYard и сравнивает
наводки и снимки вылазок. Затем запустить по очереди из корня проекта.

```powershell
$flags = @('--caller','plugin','--skill','unity-pipeline','--project-path','F:\UnityProjects\Trash-Hunter','--format','json')
unity command script run @flags -- --file AgentScripts/Verification/CheckGP010.cs --entry CheckGP010.InspectStairwell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD210Residential -Phases route -RunTimeoutSeconds 100 -SetupTimeoutSeconds 70
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckYardContainerResidentialMove -Phases route -RunTimeoutSeconds 100 -SetupTimeoutSeconds 70
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckYardContainerResidential -Phases route -RunTimeoutSeconds 100 -SetupTimeoutSeconds 70
```

[CheckYardContainer](../AgentScripts/Verification/CheckYardContainer.cs) проверяет
полив при обычной добыче с билетом и после F5, при переезде и отсутствие
жильца на контрольном визите. Кадры и слоты под Logs/ItemRoutes.
[Результаты LY-120](sessions/2026-12-30-ly120-resident.md). Не пересоздавать двор генератором.

## Проверка загрязнений FD-160

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD160Grime -RunTimeoutSeconds 160
```

Сценарий проверяет маску и поворот трёх моделей, частичное и полное мытьё
СВ-04, отказ последней записи, холодное продолжение и материал влажного
контакта. В сценарии штатный режим верстака открывается через его метод,
а для мойки СВ-04 используется виртуальная мышь. Для радио и чайника
проверяются контакты рендер-слоя на тех же стендовых моделях.
Файлы `grime-*.png` и `grime-measurement.json` появляются в каталоге прогона
в `Logs/ItemRoutes/`. Замер сравнивает целые кадры Editor при включении слоя
на контрольной камере `960×540`: одна лампа вблизи и 15 реальных моделей в куче.
[Отчёт](sessions/2026-12-25-fd160.md).

## Проверка восстановления воды FD-150

`AuthorFD150Water.Apply` связывает кран, шланг и цели взаимодействия со
сценой Home. Скрипту нужен Edit Mode с закрытой сценой Home. Для проверки
уже сохранённой сцены повторно запускать авторинг не требуется.

```powershell
$pipeline = @('--caller','plugin','--skill','unity-pipeline','--project-path','F:/UnityProjects/Trash-Hunter','--format','json')
unity command script run @pipeline -- --file AgentScripts/Authoring/AuthorFD150Water.cs --entry AuthorFD150Water.Apply
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD150Water -RunTimeoutSeconds 125
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD140Workbench -Phases route -RunTimeoutSeconds 125
```

FD-150 проверяет новый слот, отказ брать шланг до ремонта, починку при нулевом
балансе без верстака, работу крана, хват и возврат шланга, отсутствие обхода
через W при обоих положениях крана и холодную загрузку. Маршрут FD-140 отдельно проверяет
первую продажу при сломанном кране. Для точной проверки цены верстака оба
маршрута после первой продажи выставляют контрольный баланс 300 ₽.
Результаты и кадры моечной ниши остаются в `Logs/ItemRoutes/`.

## Проверка убежища FD-110

Исторический маршрут. С FD-120 для актуального управления Home и
проверки переходов используйте [маршрут FD-120](#проверка-дома-fd-120).
В старых сценариях FD и GP могут встречаться команды общей домашней панели.

Текущая сцена `Home.unity` подготовлена в Unity через
`AuthorFD110Home.Apply`. Меши мойки, ткани и настенной отделки лежат в
`Content/Home/ShelterGeometry.asset`. Проверки используют сцену из проекта.

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP110Home -RunTimeoutSeconds 160
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP110Paint -Phases route -RunTimeoutSeconds 160
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP130Placement -RunTimeoutSeconds 125
```

Первый маршрут проверяет реальные проходы и наведение от входа к мойке,
стеллажу, постели, тумбе, верстаку и двери. Проверка рисунков охватывает
старую стену, пол, дверцу и ящик, повторный вход и холодное продолжение.
Маршрут GP-130 проверяет обе секции и сохранение размещённых вещей.
Кадры `fd110-entry.png`, `fd110-wash.png` и `gp110-living-area.png`
сохраняются в каталоге фикстуры внутри `Logs/ItemRoutes/`.
[Планировка](design/ART_DIRECTION.md#планировка-убежища-fd-110) ·
[Отчёт](sessions/2026-12-24-fd110.md).

## Проверка жилой зоны GP-110

Сцена `Home` расширена внутри прежнего периметра через
`AuthorGP110Home.Apply`. `FitOutlets` закрепил блок розеток на стене и добавил
розетку будущего компьютера. Переавторинг готовой сцены не требуется.
[Правила](design/ART_DIRECTION.md#жилая-зона-gp-110).

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP110Home -RunTimeoutSeconds 160
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP110HomeEnglish -Phases route -RunTimeoutSeconds 100
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP110Paint -Phases route -RunTimeoutSeconds 160
```

Исходная проверка GP-110 использовала формат 10. Фикстура runner использует текущий формат и добавляет сохранённые вещи,
купленную автомойку и рисунок на прежней стене. Новые поля комнаты в ней
отсутствуют. Маршрут проверяет загрузку, перемещение и наведение фактическим
виртуальным вводом, работу тумбы и выключателей, отказ записи, доступ к старым
действиям, покраску дверцы и холодное продолжение. `homeRoom` хранит флаги
состояния света, питания, дверцы и ящика. У меток `homePaint` на подвижных
деталях есть `fixture`, их координаты локальны. Прежние координаты
неподвижных поверхностей читаются без миграции.
`CheckGP110Paint` проверяет покраску пола и выдвинутого ящика, сохранение
прежнего цвета, переход к старьёвщику, временные следы там и восстановление
рисунков дома по возвращении. Использует сохранённый баллон, поскольку
исторический ITM-350 зависит от состава навала прежней версии генератора.

## Проверка использования находок GP-120

По C-173 в Home имеются пять рабочих мест, созданных через
`AuthorGP120Appliances.Apply` с существующими префабами. Повторный авторинг не
нужен для текущей сцены. [Правила приборов](design/ART_DIRECTION.md#использование-находок-gp-120) ·
[Запасы](design/SURVIVAL.md#чай-gp-120).

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP120Appliances -RunTimeoutSeconds 160
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP120AppliancesEnglish -RunTimeoutSeconds 125
```

После GP-130 маршруты GP-120 подготавливают прежнее рабочее место через
`ToggleAppliancePlacement` для проверки совместимости и работы приборов.
Фактические действия текущей расстановки проверяет маршрут GP-130 ниже.
RU проверяет выбор конкретного экземпляра, отказ сломанной вещи и отсутствие
компонентов, покупку, приготовление и переливание, питание, две скорости,
ход часов, отказ записи, холодное продолжение, употребление и выливание.
EN точечно проверяет магазин, подсказки, границы панели, снятие полной кружки,
прежний рисунок, выключение и повторный запуск приборов. Снимки кухни и стола
и результаты runner сохраняются в `Logs/ItemRoutes/`.

## Проверка обустройства убежища GP-130

C-174 реализован в `HomePlacement`, `GameState.HomePlacement.cs` и Home.
`AuthorGP130Home.Apply` связывает префабы и модели имеющихся находок, полки,
столы и пол, создаёт секции. Повторный авторинг текущей сцены не требуется.

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP130Placement -RunTimeoutSeconds 80
```

Фикстура дополняет сценарий GP-120 в текущем формате. В маршруте виртуальным вводом
покупаются обе секции, проверяется проход по полу, размещение, поворот,
отказ записи, отказ занятого места
и большого шкафа, включение перемещённой лампы, перемещение полной кружки,
установка ящика, освобождение полки, продажа выставленных часов и переход
в Trader и обратно. Resume открывает итоговый слот холодным запуском.
Кадр предпросмотра сохранён в каталоге фикстуры `Logs/ItemRoutes/`.

## Проверка диагностики и ремонта GP-140

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP140Workbench -RunTimeoutSeconds 160
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP140ItemTest -Phases route -RunTimeoutSeconds 80
```

`CheckGP140Workbench` создаёт 12 экземпляров текущего формата в изолированном
слоте, проверяет физическую диагностику питания и установку рейки, ошибочные
инструменты, отмену, отказ записи, оба установленных регулятора SV-17,
мойку, ремонт и сюжетный осмотр кассетника, продажу, размещение и включение
обеих отремонтированных ламп. Resume проверяет фактическое холодное
восстановление экземпляров, света и сюжетного состояния.
`CheckGP140ItemTest` проверяет новую модель на существующей столешнице и
подбор конкретного ключа в тестовой сцене без записи пользовательского слота.
[Правила](design/ART_DIRECTION.md#диагностика-и-ремонт-gp-140).

## Проверка разборки и запчастей GP-150

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP150Salvage -RunTimeoutSeconds 160
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP150Search -Phases route -RunTimeoutSeconds 160
```

`CheckGP150Salvage` использует изолированный слот текущего формата. Route физически
снимает целые детали с моделей, проверяет промах, отмену, отказ записи,
разные идентичности деталей одной вылазки, остаток донора и инструментальный
ящик. Resume продолжает с этих деталей, проверяет совместимость, установку,
работу приборов, продажу и кассу. `CheckGP150Search` начинает в Home до первой
продажи, отправляется на обычную стартовую вылазку, подбирает радио и укладывает
его в переноску по сетке, возвращается, извлекает ручку у домашнего донора,
восстанавливает и продаёт найденное радио через старьёвщика.
[Правила](design/ART_DIRECTION.md#разборка-и-запчасти-gp-150).

## Понятный ремонт FD-060

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD060Workbench -RunTimeoutSeconds 160
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD060WorkbenchEnglish -Phases route -RunTimeoutSeconds 160
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD060Salvage -RunTimeoutSeconds 160
```

Изолированные слоты текущего формата проверяют установленную позу силуэта ручек
SV-17 и рейки SV-04, подбор/drag, неверную установку, отмену, отказ записи,
разборку, сюжетный ремонт и холодное продолжение. Кадры обоих силуэтов
сохраняются в `Logs/GP140/`; маски переноски сверяются через
`VerifyBagFootprints.cs` вместе с проверкой формата и размеров FD-050.

## Проверка денежного масштаба FD-070

```powershell
.\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD070Economy -RunTimeoutSeconds 45
```

Маршрут создаёт изолированный слот формата 12 и проверяет денежные
транзакции, русские подписи и холодное продолжение. Скопированный слот
формата 11 отвергается и остаётся на диске. Для разработки используйте
отдельный каталог автослота через `TRASH_HUNTER_EDITOR_SAVE_DIR`. Настройки
возвращаются в `Restore`, рабочий профиль Unity не используется.
[Контрольные суммы и результаты](sessions/2026-12-24-fd070.md).

## Проверка начала игры GP-060

В новой игре слот создаётся в `Home`. E открывает отправление к малому
контейнеру, после первого возвращения G снова открывает этот бесплатный
маршрут. С GP-070 отправление подтверждается Enter. В обучении доступны еда после подбора сумки и сломанное радио
до первой продажи по C-160. [Правила](design/LOOT_GENERATION.md#стартовый-контейнер-gp-060).

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP060Intro -RunTimeoutSeconds 160
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP060Cart -Phases route -RunTimeoutSeconds 100
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP060HomeEnglish -Phases route -RunTimeoutSeconds 75
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckGP040Move -RunTimeoutSeconds 160
```

Первый маршрут использует пустой изолированный каталог слота. Проверяет
старт в убежище, съеденную пищу, пустой возврат, повторный рейс, осмотр и
укладку радио, холодное продолжение, первую продажу и появление домашней
метки. Включает выборку воспроизводимых малых партий. `CheckGP060Cart`
использует фикстуру прежней партии в текущем формате, проверяет сохранённую переноску и
доступ к малому контейнеру. `CheckGP060HomeEnglish` измеряет английские
подсказки четырёх направлений и текст вступления в существующих границах.
`CheckGP010Training` использует актуальный
маршрут обучения. Новая сцена создана через `AuthorGP060Starter.Create`
и сохранена в проекте. Вызывать создание повторно для имеющейся сцены не нужно.

## Проверка предметов в ItemTest

[ItemTest.unity](../Assets/TrashHunter/Scenes/ItemTest.unity) — площадка
со всеми предметами каталога. Здесь удобно сразу найти конкретную вещь,
проверить её масштаб, захват и действие. Для проверки выпадения, наполнения
упаковок и продолжения вылазки нужны [игровые дворы](design/LOOT_GENERATION.md#как-появляются-вещи-во-дворах).

### Как запустить и найти вещь

1. В окне Project откройте `Assets/TrashHunter/Scenes/ItemTest.unity`
   двойным щелчком и нажмите Play. Сумка уже надета. Перед игроком стоят
   столы с проходами, за спиной остаётся свободный асфальт.
2. В центре первого стола слева направо стоят канистра, оранжевый куб
   зажигалки и огнетушитель. Остальные вещи можно найти в Hierarchy
   по `id` из [LootCatalog.json](../Assets/TrashHunter/Resources/LootCatalog.json).
   Например, `lighter-a` находится в `Row 01`.
   Слева от первого стола на асфальте стоит генератор `generator-a`.
   Удерживайте ЛКМ и нажмите Q для осмотра. Щиток остаётся закрытым.
   Холодильник `fridge-a` стоит на асфальте справа от первого стола.
   Со свободной рукой наведитесь на нужную камеру и удерживайте E.
   Повторное удержание на той же камере закроет дверцу. При захвате
   холодильника ЛКМ обе дверцы закроются.
   Справа от холодильника стоит духовка `oven-a`. Удерживайте E на корпусе,
   чтобы откинуть дверцу, и ещё раз, чтобы закрыть. Противень остаётся внутри.
   Следом справа стоит стиральная машина `washer-a`. Наведите прицел на корпус.
   Удержание E открывает люк влево, повторное удержание закрывает его.
   Рядом с генератором слева от столов стоит ЭЛТ-телевизор `vintage-crt-a`.
   При наведении удержание E запускает зацикленную кукольную передачу без звука,
   повторное удержание выключает экран.
   В четвёртом ряду между молотком и лучковой пилой стоит настольная лампа
   `desk-lamp-a`. Наведите прицел и удерживайте E. На столе появится пятно
   тёплого света. Удержание E также работает в руке и при осмотре. Отпустите ЛКМ,
   чтобы оставить лампу включённой. При укладке в сумку свет гаснет.
3. Короткое E берёт или отпускает вещь. ЛКМ сохраняет физический хват,
   Q открывает осмотр. При наведении на инструмент или с инструментом в
   руке удерживайте E для входа в рабочий режим. ЛКМ применяет инструмент,
   E или Esc завершает режим. После выхода короткое E восстанавливает хват,
   ещё одно короткое E отпускает инструмент. Попробуйте канистру,
   куб-зажигалку, огнетушитель и баллончики краски.
4. Остановите Play и запустите снова, чтобы вернуть все вещи на места.
   Сцена доступна только в Editor. Игровой профиль остаётся закрытым,
   автосохранение и переходы между локациями отключены.

### Как проверить грязь и мойку

1. Возьмите любую вещь коротким E или удерживайте ЛКМ. За точкой старта
   стоят два поддона. Если смотреть на них со стороны столов, слева
   деревянный поддон с грязью, справа мойка с краном.
2. Поднесите вещь к поддону, наведите прицел и нажмите E по подсказке
   «Испачкать». Q позволяет рассмотреть пятна вблизи.
3. Вернитесь из осмотра, наведитесь на мойку и удерживайте E около двух секунд.
   Можно отпустить E, рассмотреть частично смытые пятна и продолжить.
   После полной очистки влажный след высыхает за несколько секунд.
   Грязь можно нанести повторно. При новом запуске Play вещи снова чистые.

СВ-04, переносное радио и электрочайник используют штатные пятна FD-160.
На остальных моделях ItemTest размещает тот же материал грязи на крупных
видимых частях. Смывание в поддоне работает по времени удержания E.

### Как собирается раскладка ItemTest

**При пересборке сцены** [AuthorItemTest.Install](../AgentScripts/Authoring/AuthorItemTest.cs)
читает все `SearchItem` из `ContainerSearch`, `SecondYard` и `ResidentialYard`, включая скрытые.
Для столов берёт первый экземпляр каждого ID в этом порядке вместе с префабом,
коллайдерами и компонентами сцены. Набор авторских ID должен совпасть с каталогом; три порции GP-070 создаются
при Play из существующих материалов и стандартных форм рядом с `tin-a`.
Упаковки очищаются, их содержимое выставляется отдельно.

Порядок задаёт каталог. Скрипт переносит три инструмента в позиции 4–6
первого ряда, затем расставляет вещи слева направо по девять на стол.
Между центрами соседних мест 1,25 м, между рядами 3 м. Высота зависит
от коллайдера, тонкие высокие предметы кладутся плашмя.
Генератор, холодильник, духовка, стиральная машина и ЭЛТ-телевизор стоят
на асфальте. У них те же префабы, что и во дворах. На момент FD-220
в Play Mode в сцене 85 предметов, включая порции.

**При нажатии Play** [SceneCoordinator](../Assets/TrashHunter/Runtime/World/SceneCoordinator.cs)
узнаёт активную сцену по пути до чтения слота.
[GameState.StartItemTest](../Assets/TrashHunter/Runtime/Run/GameState.cs)
создаёт в памяти раскладку из сохранённых поз всех предметов с марками
по умолчанию. Случайной выборки здесь нет. Изменение весов добычи
не меняет набор на столах.

### Как обновить сцену после добавления вещи

Сначала зарегистрируйте вещь в каталоге и игровых сценах. Выйдите из
Play Mode и сохраните открытые сцены. Из корня проекта выполните
в PowerShell следующие команды. Первая перезапишет `ItemTest.unity`
и сохранит скрытыми находки и стартовую сумку во всех трёх дворах.
Ручные изменения расстановки в тестовой сцене при этом потеряются.

```powershell
unity command script run --caller plugin --skill unity-pipeline --project-path 'F:\UnityProjects\Trash-Hunter' --format json -- --file AgentScripts/Authoring/AuthorItemTest.cs --entry AuthorItemTest.Install
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckItemTest
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckItemTestWash -Phases route
```

Вторая команда запускает [проверку](../AgentScripts/Verification/CheckPileRoute.cs)
дважды. Она сверяет доступность вещей из проходов, работу лампы и дверец, захват куба, режим
использования и неизменность копии тестового слота после F5.

## Проверка интерактивности FD-220

```powershell
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckItemTest -Phases route -RunTimeoutSeconds 160
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD020 -Phases route -RunTimeoutSeconds 200 -SetupTimeoutSeconds 90
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckFD220Lava -RunTimeoutSeconds 160
```

В ItemTest `CheckItemTest` сверяет каталог и доступность с проходов.
`CheckFD020` использует контекстные действия и временно показывает оба
состояния лавовой лампы через штатный компонент модели. `CheckFD220Lava`
подбирает её в изолированном `ContainerSearch`, осматривает, укладывает с
поворотом, размещает дома, проверяет верстак, прилавок, ремонт и продажу
после холодного продолжения. Питание дома отключено в обеих фазах.
[Отчёт](sessions/2026-12-25-fd220.md).

## Профиль проверок моделей

Перед авторингом сверить точный источник и лицензию, записать версию или
хеш и атрибуцию в [уведомлениях](THIRD_PARTY_NOTICES.md). Определить роль
и действие предмета по [C-134](design/ART_DIRECTION.md#интерактивные-предметы).
Проверить масштаб, материалы URP, коллизию и читаемость в близком осмотре.
Для подтверждения результата выбрать один кадр. Дополнительный нужен,
когда проверяется отдельное состояние, геометрия или материал.

- Для переносимой добычи выполнить `route` и `resume` на одном изолированном
  слоте. Проверить появление, подбор, поворот в осмотре, перенос, домашний
  запас, показ на верстаке и прилавке, предложение о продаже и продолжение.
  Для крупной вещи сначала подтвердить фактический габарит и доступную перевозку.
- Для упаковки проверить открытое и закрытое состояния, подбор содержимого
  и продолжение. Для сценического предмета проверить масштаб, коллизию
  и проходимость в его сцене. Для интеракции проверить доступность, результат
  и загрузку значимого состояния. Мойку, ремонт, цену, марку и смену вида
  проверять в тех маршрутах, которые используют эти свойства.
- При изменении состава или правил розыгрыша проверить несколько фиксированных
  seeds, состав, размер партии и проходы. `CheckItemRoute` уже покрывает
  стартовый двор в `route`. Для исторических партий ITM-440 есть
  `CheckExtinguisherPile`, для ITM-450–500 — `CheckFuelPiles`.
  Оставлять добычу скрытой в Edit Mode. При изменении каталога обновить
  и проверить [ItemTest](#проверка-предметов-в-itemtest).
- При изменении обязательного состава, версии генератора или фильтрации
  сверить совместимость старых слотов по коду или фикстуре. Загружать
  затронутый слот в игре при изменении загрузчика или при наличии подходящего
  существующего сохранения.
- Для статичных строк сверить пары RU/EN. Отдельный игровой прогон второй
  локали нужен при изменении поведения, разметки или формата и при дефекте
  конкретной локали. При изменении общего пути проверить один подходящий
  соседний предмет. Ссылку на результаты и ограничения записать в отчёте,
  JSON и журналы оставить в `Logs/`.

## Надёжный runner маршрута Editor

Для сквозных проверок предмета использовать
[`RunItemRoute.ps1`](../AgentScripts/Verification/RunItemRoute.ps1) из Windows
PowerShell 5.1. Он запускает только `route` и `resume`, сохраняет JSON в
игнорируемую папку `Logs/ItemRoutes/`, проверяет создание изолированного слота
и реальное продвижение кадров. Уже активный Play Mode runner не останавливает:
сначала нужно сознательно завершить его вручную.

```powershell
Set-Location 'F:\UnityProjects\Trash-Hunter'
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckITM280
# Для только что подготовленного другого предмета:
& .\AgentScripts\Verification\RunItemRoute.ps1 -Check CheckITM280 -Phases @('route')
```

Для использования runner у проверки должны быть parameterless Editor entrypoints
`PrepareRoute()`, `RunRoute()`, `RunResume()` и `Restore()`. Route создаёт слот,
resume запускается на нём после отдельной свежей Play-сессии; не вызывать Prepare
между этими фазами. Вызовы сделаны без `--args`, чтобы PowerShell 5.1 не ломал
JSON-аргументы. Для дополнительных отдельных фаз оставлять прежние
`Prepare(string)`/`Run(string)` и использовать отдельный сценарий.

Runner проверяет отказ записи результата через ненулевой CLI exit code,
диагностики компиляции, фазу/число проверок, наличие файла слота и изменение
`Time.frameCount`. В `finally` останавливает только начатую им Play-сессию,
вызывает `Restore`, восстанавливает ранее сохранённое Pipeline auto-tick и
значение Run In Background; в любом случае печатает финальный console/editor
status. Если восстановление не удалось, печатает явное предупреждение и не
скрывает исходный сбой. Runner сверяет Console с курсором в начале проверки.
Новые ошибки и сбой компиляции приводят к ненулевому коду выхода.

`CheckItemRoute` отключает обработку ввода от всех клавиатур и мышей, которые
включены в Input System на старте фазы. Виртуальные устройства теста добавляются
после этого. Первая проверка в JSON подтверждает изоляцию и указывает число
отключённых устройств. В `finally` сценарий удаляет свои устройства и возвращает
прежние устройства и настройки Input System. Runner дополнительно сохраняет
состояние клавиатур и мышей, текущие устройства и настройки Input System в
`SessionState` перед каждой фазой. После остановки Play Mode он восстанавливает
это состояние и удаляет оставшиеся виртуальные устройства теста, даже если
очистка внутри асинхронного сценария не завершилась. Изоляция действует на игровой
ввод. Во время работы на другом мониторе оставляйте Game View без фокуса:
сама игра включает захват курсора при входе в поиск.

При ошибке физической доступности сначала фиксировать player position, camera
position/forward, target bounds, угол на цель, collider enabled/trigger/layer
и первый collider на реальном physics raycast. Проверять ввод и направление
движения до изменения геометрии, масштаба или collision layer. Физический тест
должен завершаться реальным raycast и обычным игровым вводом, а не подменой
результата проверки.

**Минимальный разбор падения:** взять первую строку `FAILED` и предшествующие
проверки из JSON; проверить editor status и console status; затем повторить
только ближайший независимый этап с подробными координатами/состоянием. Не
читать целиком `Library/` или все `Logs/`; не считать сбой запуска CLI провалом
игровой проверки. После исправления повторить сначала упавший этап, затем route
и resume на одном изолированном слоте.

Фактически получены: `state: ready`, Editor PID 20700, порт 7800,
`projectPath: F:\UnityProjects\Trash-Hunter`, версия 6000.6.9f1.
Дополнительный вызов внутри Editor подтвердил
`Application.dataPath: F:/UnityProjects/Trash-Hunter/Assets`.
PID и порт относятся к проверенной сессии и могут измениться при перезапуске.
Всегда передавать полный `--project-path`, особенно при нескольких Editor.

В CLI 1.0.0 использовать `unity pipeline editors`: старой команды
`unity pipeline list` нет. Схемы команд получать из установленного пакета:

```powershell
unity command --query 'script run' --detail full --caller plugin --skill unity-pipeline --project-path $projectPath --format json
```

После установки сначала возник `STATUS_PIPELINE_LOAD_PENDING`: manifest уже
обновился, но Editor ещё не импортировал пакет. Пользователь переключился в
окно Unity и дождался импорта, после чего соединение заработало. Если это
повторится, переключиться в Editor и дождаться импорта/компиляции, затем повторить
`unity status`. Диалоги в Editor закрывать вручную; Safe Mode требует исправления
ошибок компиляции. В этой сессии дополнительная авторизация не потребовалась.
Если CLI явно запросит вход, выполнить `unity auth login` и завершить его в
браузере своей учётной записью. Не копировать данные авторизации в репозиторий.

На новой машине CLI устанавливается официальной командой
`irm https://unity.com/install.ps1 | iex`; после установки открыть новый PowerShell.
Unity-проект открывать установленной версией из ProjectVersion.txt.

## Git и настройки Unity

`.gitignore` настроен для проекта в корне. Library, Temp, Obj, Logs,
UserSettings, Build/Builds, генерируемые проекты IDE и локальные данные
инструментов/аккаунтов исключены. Сборки размещать в `Builds/`.
Хранить в Git Assets вместе с `.meta`, Packages вместе с `packages-lock.json`
и ProjectSettings. Перемещать ассеты через Editor, сохраняя GUID.

Проверены и на диске, и внутри подключённого Editor:

- Visible Meta Files: `VersionControlSettings.mode == "Visible Meta Files"`.
- Force Text: `EditorSettings.serializationMode == SerializationMode.ForceText`.

Менять значения не потребовалось. Игнорирование проверено для всех 70 файлов
под Assets, Packages, ProjectSettings: ни один не исключён; среди них 23 `.meta`.
В Git пока нет отслеживаемых файлов, поэтому исходники отображаются как untracked.
Кеши и файлы IDE в `git status --ignored` отмечены как ignored.
В 72 файлах под Assets, Packages, ProjectSettings, AgentScripts и docs
не найдены распространённые сигнатуры приватных ключей, AWS access key ID
и GitHub-токенов. Подозрительных имён файлов вне кешей не обнаружено.
Это ограниченная проверка; `.gitignore` не заменяет проверку содержимого
исходников перед будущим добавлением. Logs, включая снимок проверки,
и типовые локальные пути аккаунтов подтверждённо игнорируются.

## SetupCheck

Создана и сохранена **Assets/Diagnostics/SetupCheck.unity** вместе с `.meta`.
Сцена содержит четыре корневых объекта:

- Floor: Plane с коллайдером, размер 20 × 20.
- Cube: куб 1 × 1 × 1 на полу, центр на высоте 0.5.
- Main Camera: камера с AudioListener, направленная на куб.
- Directional Light: направленный свет.

Сцена создана через Editor командой `script run`, а не ручной записью YAML.
`AgentScripts/Diagnostics/SetupCheck.cs` хранится вне Assets, компилируется Pipeline в памяти
и не включается в игру. Entry point `SetupCheck.Inspect` читает окружение,
`SetupCheck.Create` создаёт сцену, `SetupCheck.Verify` проверяет активную сцену.
Create отказывается перезаписывать существующую SetupCheck и закрывать
несохранённые пользовательские сцены. Повторно Create запускать не нужно.
Исходная SampleScene была сохранена и не изменялась. SetupCheck оставлена открытой;
список сцен сборки не менялся. Игровые механики не реализованы.

## Фактически выполненные проверки

- `script run` для Inspect, Create и Verify завершились без diagnostics.
- `script recompile` вернул `up_to_date`; `script recompile_status` подтвердил
  `failed: false`, `compilationFailed: false`, `errors: []`.
- Console прочитана до Play Mode, во время и после него, без очистки:
  `consoleErrors: 0`, `consoleWarnings: 0`, `compilationFailed: false`.
- Editor сначала был в Edit Mode. Включены временные auto tick и background
  override, выполнены `editor.playmode start` и ожидание готовности.
- Серверный `job wait` с условием изменения `UnityEngine.Time.frameCount`
  вернул `met: true`, `timedOut: false`: кадр изменился с 4765 на 4779.
  Дополнительно `status` сообщил `playerLoopTicking: true`.
- Получен снимок Main Camera 1280 × 720:
  `Logs/SetupCheck-play.png`. Изображение просмотрено: видны пол и освещённый куб.
  Это снимок рендера камеры, а не захват окна Game View.
- Выполнен `editor.playmode stop`; повторный Verify подтвердил сохранённую сцену
  и `playing: false`. Финальный `editor status`: ready, playMode stopped,
  compiling false. Background override снят, auto tick выключен.
- Проверены наличие сцены и `.meta`, прежняя версия Unity и Git ignore.

Команды повторной проверки при открытой SetupCheck:

```powershell
unity command script recompile --caller plugin --skill unity-pipeline --project-path $projectPath --format json
unity command script recompile_status --caller plugin --skill unity-pipeline --project-path $projectPath --format json
unity command console status --caller plugin --skill unity-pipeline --project-path $projectPath --format json
unity command console get --caller plugin --skill unity-pipeline --project-path $projectPath --format json -- --tail 30
unity command script run --caller plugin --skill unity-pipeline --project-path $projectPath --format json -- --file AgentScripts/Diagnostics/SetupCheck.cs --entry SetupCheck.Verify
```

Для повторного Play Mode из остановленного Editor:

```powershell
unity command editor set_auto_tick --caller plugin --skill unity-pipeline --project-path $projectPath --format json -- --enabled true
unity command editor.playmode set_run_in_background --caller plugin --skill unity-pipeline --project-path $projectPath --format json -- --enabled true
unity command editor.playmode start --caller plugin --skill unity-pipeline --project-path $projectPath --format json
unity status --until-ready --timeout 45 --project-path $projectPath --format json
# Экранирование JSON ниже рассчитано на Windows PowerShell 5.1 и native unity.exe.
unity command job wait --caller plugin --skill unity-pipeline --project-path $projectPath --format json -- --condition '{\"member\":\"UnityEngine.Time.frameCount\",\"op\":\"changed\"}' --timeout 10
unity command capture game_view --caller plugin --skill unity-pipeline --project-path $projectPath --format json -- --source camera --output-path Logs/SetupCheck-play.png
unity command console status --caller plugin --skill unity-pipeline --project-path $projectPath --format json
unity command editor.playmode stop --caller plugin --skill unity-pipeline --project-path $projectPath --format json
unity status --until-ready --timeout 45 --project-path $projectPath --format json
unity command editor.playmode set_run_in_background --caller plugin --skill unity-pipeline --project-path $projectPath --format json -- --enabled false
unity command editor set_auto_tick --caller plugin --skill unity-pipeline --project-path $projectPath --format json -- --enabled false
```

Не останавливать Play-сессию пользователя, если она уже выполнялась до проверки.
Временные настройки восстанавливать и при неудачной проверке.
Набор тестов и сборка Player не запускались: проверена готовность Editor и
минимальной сцены. Commit и push не выполнялись. Обязательных ручных действий
для завершения этой подготовки не осталось.

Перед будущим добавлением файлов:

```powershell
git status --short
git status --short --ignored
git check-ignore -v Library/ Temp/ Logs/ UserSettings/ Builds/
git diff --check
```

## Проверка сцены поиска

Сцена — [ContainerSearch.unity](../Assets/TrashHunter/Scenes/ContainerSearch.unity).
Её, префабы и материалы создал Editor из [CreateSearchPrototype.cs](../AgentScripts/Authoring/CreateSearchPrototype.cs).
Повторный запуск Create для существующей сцены не требуется. VContainer 1.19.0
зафиксирован в manifest и lock по ревизии. Уведомление для Player —
[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

[VerifySearchPrototype.cs](../AgentScripts/Verification/VerifySearchPrototype.cs) проходит
маршрут виртуальными клавиатурой и мышью через Input System. Запускать на
свежем Play Mode или в только что открытом Windows Player с исходной укладкой.
Скрипт находится вне `Assets/` и не компилируется в игру.

```powershell
$projectPath = 'F:\UnityProjects\Trash-Hunter'
$pipeline = @('--caller','plugin','--skill','unity-pipeline','--project-path',$projectPath,'--format','json')
unity command script eval @pipeline -- --file AgentScripts/Verification/VerifySearchPrototype.cs --timeout 35
```

Проверочные Development-сборки I-010–I-040 удалены при закрытии эстафеты.
Для нового прогона в Player собрать ContainerSearch с временно включённым
Pipeline Runtime. Запускать исполняемый файл
с рабочей папкой проекта. [VerifySearchPlayer.cs](../AgentScripts/Verification/VerifySearchPlayer.cs)
выбирает маршрут по версии собранной игры и передаёт ему ссылки на библиотеки
ввода и DI через компилятор Pipeline 1.0.0. Для сборки I-010 используется команда:

```powershell
unity command script eval --runtime TrashHunterSearch --caller plugin --skill unity-pipeline --format json -- --file AgentScripts/Verification/VerifySearchPlayer.cs --timeout 35
```

Итоговый Player собирать с выключенным Pipeline Runtime. После локальной
сборки вернуть исходные настройки Editor и приложить уведомление о лицензии
рядом с исполняемым файлом.

## Проверка поясной сумки

[VerifyBagSelection.cs](../AgentScripts/Verification/VerifyBagSelection.cs) проходит I-020
виртуальным вводом на свежем Play Mode. [VerifySearchPrototype.cs](../AgentScripts/Verification/VerifySearchPrototype.cs)
учитывает подбор сумки при повторе маршрута I-010 в актуальной сцене.
Оба скрипта находятся вне `Assets/`.

~~~powershell
$projectPath = 'F:\UnityProjects\Trash-Hunter'
$pipeline = @('--caller','plugin','--skill','unity-pipeline','--project-path',$projectPath,'--format','json')
unity command script eval @pipeline -- --file AgentScripts/Verification/VerifyBagSelection.cs --timeout 55
unity command script eval --runtime TrashHunterBag --caller plugin --skill unity-pipeline --format json -- --file AgentScripts/Verification/VerifySearchPlayer.cs --timeout 55
~~~

Использовать свежую сессию для каждого маршрута. Player запускать с рабочей
папкой проекта. Управление, результаты и границы — в [отчёте I-020](sessions/2026-11-24-i020-bag-selection.md).

## Редактор сохранений

В Edit Mode откройте **Tools → Trash Hunter → Save Editor**. Кнопка
**Начать с нуля** создаёт отдельный тестовый слот и сразу запускает игру
со сцены `Startup`. То же действие доступно через
**Tools → Trash Hunter → Start From Scratch**.

- Список **Автослот** переключает обычное прохождение и тестовые слоты.
  Чтобы вернуться к прежней игре, выберите **Основное сохранение** и
  нажмите **Играть из этого слота**.
- **Создать копию** сохраняет контрольную точку и выбирает её для
  редактирования или запуска. Для частых тестов деньги и рюкзак вынесены
  в отдельные поля. Инвентарь, квесты, сюжет и остальные поля доступны
  в разделе **Данные автослота (JSON)**.
- **Записать правки** проверяет игровые ограничения и записывает новую
  ревизию штатной процедурой с резервным файлом. Если слот изменился на
  диске, перечитайте его перед повторной правкой. Поля `format`, `runId`,
  `revision` и `utcTicks` заполняет игра.

Тестовые слоты находятся в `Logs/SaveEditor/`. Выбор действует до закрытия
Unity, сами слоты остаются на диске. При явном `-trash-hunter-save-dir` или
`TRASH_HUNTER_EDITOR_SAVE_DIR` используется каталог тестового запуска.

## Проверка автослота и продажи

В I-030 [ContainerSearch](../Assets/TrashHunter/Scenes/ContainerSearch.unity)
получила отдельный выход со двора и вторую укладку. Экран дома, предложение,
пауза и продолжение находятся в [SearchHud](../Assets/TrashHunter/Content/Search/Prefabs/SearchHud.prefab).
Сцена и префаб сохранены через `CreateSearchPrototype.AddExpedition`.
Подробный маршрут сохраняет [VerifyExpedition.cs](../AgentScripts/Verification/VerifyExpedition.cs).

Обычный Windows Player хранит один слот в `prototype/` внутри
`Application.persistentDataPath`. В Editor используется `prototype-editor/`.
`slot.json` — последняя опубликованная запись, `slot.backup.json` —
предыдущая проверенная, `slot.pending` — временный файл перед публикацией.
`slot.lock` удерживается открытой игрой. Повреждённый основной файл
архивируется под именем `slot.damaged-*.json` перед его заменой.

Для тестов в Editor перед Play Mode задать переменные **в процессе Unity**
через `script eval`: абсолютный путь нового тестового каталога в
`TRASH_HUNTER_EDITOR_SAVE_DIR` и фазу `prepare` или `resume` в `TRASH_HUNTER_CHECK`.
Запустить `script eval -- --file AgentScripts/Verification/VerifyExpedition.cs --timeout 55`
с флагами проекта и Pipeline из предыдущего раздела. Между фазами выйти из
Play Mode и начать новый. После теста снять переменные. Для регрессии сумки
использовать свежий слот и `VerifyBagSelection.cs`.

При повторе исторических проверок I-030 на соответствующей ревизии собрать
Development Player `TrashHunterCycle.exe` и запустить с рабочей папкой проекта. Флаги
`-trash-hunter-save-dir <абсолютный-путь>` и `-trash-hunter-check <фаза>`
задают изолированный слот и маршрут. Фазы `prepare`, `resume` и `home`
используют тот же тестовый каталог и каждый раз новый процесс.

~~~powershell
unity command script eval --runtime TrashHunterCycle --caller plugin --skill unity-pipeline --format json -- --file AgentScripts/Verification/VerifySearchPlayer.cs --timeout 55
~~~

Фаза `recovery` читает ранее подготовленную копию при пропавшем или
повреждённом основном файле. Фаза `invalid` проверяет отказ загрузки и
повтор чтения. Менять файлы для таких проверок только в отдельном тестовом
каталоге. Сборка, снимки, результаты и замеры — в
[отчёте I-030](sessions/2026-11-25-i030-expedition-save.md).

## Проверка итоговой сборки и укладок

Итоговый Windows Player сохранён в `Builds/I-040/TrashHunterPrototype.exe`.
Он содержит одну сцену ContainerSearch, Pipeline Runtime выключен.
Для повторения проверки виртуальным вводом собрать Development Player
`TrashHunterPrototypeQA.exe`, временно включив Pipeline Runtime и фоновое
выполнение. Запускать QA Player с рабочей папкой проекта и изолированным
`-trash-hunter-save-dir <абсолютный-путь>`.

Маршрут [VerifyPlaytest.cs](../AgentScripts/Verification/VerifyPlaytest.cs) состоит из
`playtest-first` и `playtest-resume`. Каждая фаза запускается в отдельном
процессе QA Player с тем же тестовым каталогом. Передать имя фазы через
`-trash-hunter-check`. Первая фаза заканчивается обычным закрытием Unity,
вторая проверяет продолжение, две продажи и вход в третью укладку.
Для `playtest-legacy` использовать отдельную копию слота I-030 с повёрнутой
лампой и радио в руке.

~~~powershell
unity command script eval --runtime TrashHunterPrototypeQA --caller plugin --skill unity-pipeline --format json -- --file AgentScripts/Verification/VerifySearchPlayer.cs --timeout 65
~~~

Результаты сборок и фаз, полный маршрут, управление и ограничения сохранены
в [отчёте I-040](sessions/2026-11-25-i040-windows-playtest.md).


## Проверка переноса в сумке и локалей

[UiStrings](../Assets/TrashHunter/Runtime/Ui/UiStrings.cs) загружает ключи из
[таблиц RU и EN](../Assets/TrashHunter/Resources/Localization). Для новых
строк добавлять один ключ в обе таблицы. Подстановки в переводах задаются
как {0}, {1} и далее. Русские строки служат исходными и запасными.
При запуске Player `-trash-hunter-locale en` включает английский текст
сумки. В процессе Editor тот же выбор задаёт `TRASH_HUNTER_LOCALE=en`.
Для русской локали можно указать `ru` или использовать исходный выбор.

[VerifyBagRearrangement.cs](../AgentScripts/Verification/VerifyBagRearrangement.cs) работает
через тот же ввод сцены и пишет снимки в `Logs/I-060/`. Для каждой локали
указать новый абсолютный каталог автослота через
`TRASH_HUNTER_EDITOR_SAVE_DIR` в процессе Unity. Последовательно задать
`TRASH_HUNTER_CHECK` и выполнить скрипт в соответствующем режиме.

| Фаза | Режим и действие |
|---|---|
| `bag-seed` | Edit Mode. Создаёт старую тестовую раскладку в пустом каталоге. |
| `bag-move` | Play Mode. Подбирает рейку, проверяет отказы и отмену, переносит лампу и укладывает рейку. |
| `bag-resume` | Новый Play Mode с тем же автослотом. Проверяет раскладку и извлечение. |

~~~powershell
$projectPath = 'F:\UnityProjects\Trash-Hunter'
$pipeline = @('--caller','plugin','--skill','unity-pipeline','--project-path',$projectPath,'--format','json')
unity command script eval @pipeline -- --file AgentScripts/Verification/VerifyBagRearrangement.cs --timeout 50
~~~

После проверки восстановить прежние значения переменных и временные настройки
Editor. [Отчёт I-060](sessions/2026-11-25-i060-bag-rearrangement.md) содержит
результаты и снимки.

## Проверка перетаскивания с весом

[VerifyWeightedDrag.cs](../AgentScripts/Verification/VerifyWeightedDrag.cs) использует
виртуальную клавиатуру и мышь в сцене ContainerSearch. Выбрать пустой
каталог автослота через `TRASH_HUNTER_EDITOR_SAVE_DIR` и указать локаль
`TRASH_HUNTER_LOCALE` в процессе Editor. В фазе `drag` проверяются
контакты, разница в перемещении, выкладка, бросок, осмотр и перенос шкафа
за борт. Маршрут пишет позицию удерживаемого шкафа через F5. С тем же
автослотом начать новый Play Mode с фазой `drag-resume` и проверить
продолжение и освобождение шкафа.

~~~powershell
$projectPath = 'F:\UnityProjects\Trash-Hunter'
$pipeline = @('--caller','plugin','--skill','unity-pipeline','--project-path',$projectPath,'--format','json')
unity command script eval @pipeline -- --file AgentScripts/Verification/VerifyWeightedDrag.cs --timeout 48
~~~

Восстановить значения переменных и временные настройки Editor после прогона.

## Проверка прыжка и наведения

Для [VerifyJumpAndAim.cs](../AgentScripts/Verification/VerifyJumpAndAim.cs) открыть
ContainerSearch и задать пустой абсолютный каталог автослота через
`TRASH_HUNTER_EDITOR_SAVE_DIR` в процессе Editor. Задать
`TRASH_HUNTER_LOCALE` и начать новый Play Mode для каждой локали.
Скрипт проверяет подсказки, прыжки с пола и ящика, захват опоры, наведение,
перемещение шкафа, прыжок через борт и выход со двора. Снимки сохраняются
рядом с тестовым слотом.

~~~powershell
$projectPath = 'F:\UnityProjects\Trash-Hunter'
$pipeline = @('--caller','plugin','--skill','unity-pipeline','--project-path',$projectPath,'--format','json')
unity command script eval @pipeline -- --file AgentScripts/Verification/VerifyJumpAndAim.cs --timeout 48
~~~

Завершить тестовый Play Mode и восстановить переменные. Результат и
шаги ручной проверки сохранены в [отчёте I-080](sessions/2026-11-26-i080-jump-and-aim.md).


## Проверка генерации навала

Для маршрута `pile` открыть ContainerSearch на ревизии I-090 (`dd71e0f`).
На текущей ревизии проверка новой вылазки описана в следующем разделе.
Для остальных фаз этого маршрута брать соответствующий старый слот. В процессе Editor задать изолированный каталог
`TRASH_HUNTER_EDITOR_SAVE_DIR` и фазу `TRASH_HUNTER_CHECK`. Начинать новый
Play Mode после смены фазы. [VerifySearchPile.cs](../AgentScripts/Verification/VerifySearchPile.cs)
использует виртуальную клавиатуру и мышь.

| Фаза | Слот и ожидаемый результат |
|---|---|
| `pile` | Пустой каталог. Подбор сумки, три вылазки, извлечение шкафа и разбор кучи, выход через борт и сохранение сдвинутых предметов. |
| `pile-resume` | Слот фазы `pile` в новом Play Mode. Сверка 25 ID и поз до возобновления физики. Шкаф остаётся снаружи. |
| `pile-legacy` | Копия слота из сохранённого Player I-040 в отдельном каталоге. Загрузка 24 ID и поз, продолжение и переход через борт. |

~~~powershell
$projectPath = 'F:\UnityProjects\Trash-Hunter'
$pipeline = @('--caller','plugin','--skill','unity-pipeline','--project-path',$projectPath,'--format','json')
unity command script eval @pipeline -- --file AgentScripts/Verification/VerifySearchPile.cs --timeout 48
~~~

После прогона остановить тестовый Play Mode и восстановить переменные.
[Отчёт I-090](sessions/2026-11-27-i090-pile-generation.md) содержит результаты,
проверку геометрии и ручной сценарий.

## Проверка упаковок

[VerifyLootPackages.cs](../AgentScripts/Verification/VerifyLootPackages.cs) проверяет
упаковки виртуальным вводом в ContainerSearch. Перед каждой фазой начать
новый Play Mode. Задать переменные в процессе Editor.

| Переменная | Значение |
|---|---|
| `TRASH_HUNTER_EDITOR_SAVE_DIR` | Абсолютный путь изолированного тестового каталога |
| `TRASH_HUNTER_CHECK` | `packages` для пустого слота, `packages-resume` для его продолжения, `packages-legacy` для копии слота I-040 или I-090 |
| `TRASH_HUNTER_LOCALE` | `ru` или `en` |

~~~powershell
$projectPath = 'F:\UnityProjects\Trash-Hunter'
$pipeline = @('--caller','plugin','--skill','unity-pipeline','--project-path',$projectPath,'--format','json')
unity command script eval @pipeline -- --file AgentScripts/Verification/VerifyLootPackages.cs --timeout 40
~~~

Сценарий проверяет осмотр находок до обучения. После теста вернуть
переменные и настройки Editor. [Отчёт I-100](sessions/2026-11-27-i100-loot-packages.md)
сохраняет исторические результаты. Действующий маршрут обучения и проверки
тира описан в [I-430](sessions/2026-12-03-i430-tier-inspection.md).

## Замер навала в Editor

[MeasureSearchPile.cs](../AgentScripts/Verification/MeasureSearchPile.cs) измеряет три
отрезка на копии одного автослота с 23 активными телами и закрытыми
упаковками. Скопировать [тестовый автослот I-110](../AgentScripts/Fixtures/i110-pile-measurement.json)
с seed 706296053 под именем `slot.json` в новый каталог прогона.
Установить `TRASH_HUNTER_EDITOR_SAVE_DIR` на этот каталог в процессе Editor
и начать Play Mode в ContainerSearch.

~~~powershell
$projectPath = 'F:\UnityProjects\Trash-Hunter'
$pipeline = @('--caller','plugin','--skill','unity-pipeline','--project-path',$projectPath,'--format','json')
unity command script eval @pipeline -- --file AgentScripts/Verification/MeasureSearchPile.cs --timeout 45
~~~

Запись содержит размеры Game View, профиль, конфигурацию ПК, p50 и p95
времени кадра, число вызовов отрисовки и число бодрствующих тел. Скрипт
штатным вводом перетаскивает шкаф за борт и снимает кадры трёх состояний.
Для нового прогона снова копировать исходный слот. После проверки
остановить тестовый Play Mode и восстановить переменные Editor.
[Результаты I-110](sessions/2026-11-27-i110-pile-look.md#сравнение-кадров).


## Сквозная приёмка поиска в Windows Player

Итоговый Player I-120 запускается из `Builds/I-120/`. Русский используется
по умолчанию, для английского передать `-trash-hunter-locale en`.
`-trash-hunter-save-dir <абсолютный-путь>` изолирует автослот прогона.

Для инструментального повтора собрать `StandaloneWindows64` Development
Player `TrashHunterPileQA.exe` с одной сценой ContainerSearch и включённым
Pipeline Runtime. Для замеров сохранить условия стенда и настройки из
отчёта I-120. Скопировать [тестовый автослот I-120](../AgentScripts/Fixtures/i120-search-acceptance.json)
под именем `slot.json` в новый каталог для каждой локали. В обеих фазах
локали использовать этот же каталог. Запускать Player с рабочей папкой проекта.

~~~powershell
$projectPath = 'F:\UnityProjects\Trash-Hunter'
Set-Location $projectPath
# При запуске Player дополнительно передать -trash-hunter-locale ru или en,
# -trash-hunter-save-dir <каталог> и -trash-hunter-check i120-first.
unity command script eval --runtime TrashHunterPileQA --caller plugin --skill unity-pipeline --format json -- --file AgentScripts/Verification/VerifySearchPlayer.cs --timeout 60
# Дождаться штатного выхода, запустить новый процесс с i120-resume
# и повторить ту же команду eval.
~~~

[VerifySearchAcceptance.cs](../AgentScripts/Verification/VerifySearchAcceptance.cs)
управляет Player виртуальными клавиатурой и мышью. Результат содержит
проверки состояния, границы строк и замеры кадров игровой камеры.
Результаты обеих фаз, настройки замера, комплект Release и ограничения
описаны в [отчёте I-120](sessions/2026-11-27-i120-windows-acceptance.md).

## Проверка запуска прохождения

[VerifyRunStartup.cs](../AgentScripts/Verification/VerifyRunStartup.cs) проверяет холодный
старт на ревизии I-140 (`e23dae7`) с пустой сценой Editor. Для текущей ревизии
использовать проверку координатора ниже. Для каждого прогона назначить новый абсолютный каталог в
`TRASH_HUNTER_EDITOR_SAVE_DIR` в процессе Editor. Оставить каталог пустым
для новой игры или скопировать старый файл под именем `slot.json`.
После входа в Play Mode запустить проверку.

~~~powershell
$projectPath = 'F:\UnityProjects\Trash-Hunter'
$pipeline = @('--caller','plugin','--skill','unity-pipeline','--project-path',$projectPath,'--format','json')
unity command script eval @pipeline -- --file AgentScripts/Verification/VerifyRunStartup.cs --timeout 18
~~~

Скрипт сверяет состояние до появления объектов поиска и затем подключает
ContainerSearch к той же области прохождения. Для пустого слота он подбирает
сумку штатным вводом и записывает первый снимок. Остановить проверочный Play
Mode, восстановить исходную сцену, переменные и временные настройки Editor.
[Отчёт I-140](sessions/2026-11-27-i140-run-startup.md) перечисляет слоты и результаты.

Изменения общих определений вносить в
[`LootCatalog.json`](../Assets/TrashHunter/Resources/LootCatalog.json).
Представления ContainerSearch связываются с записями по `itemId`.
Поля прежнего авторинга сохраняют совместимость со сценариями создания
прототипа в Editor.

## Проверка координатора сцен

В Editor открыть одну сохранённую игровую сцену или Startup. Для каждого прогона
задать новый абсолютный каталог из Logs/I-160/ в переменной
TRASH_HUNTER_EDITOR_SAVE_DIR процесса Editor, фазу в TRASH_HUNTER_CHECK
и локаль в TRASH_HUNTER_LOCALE. Для загрузки положить копию старого файла
под именем slot.json. Запустить Play Mode и выполнить скрипт.

| Фаза | Исходный слот и проверка |
|---|---|
| route | Слот поиска с упакованными вещами. F5, возврат, поездка к старьёвщику, продажа, возвращение и новая вылазка. Скрипт сохраняет три копии слота для cold. |
| failures | Такой же исходный слот. Отказы записи возврата, поездки, продажи и отправления. Недоступная сцена с повтором загрузки. |
| cold | Копия формата 1 либо одна из копий route. Сверка зоны, точки входа, поз и имущества. |
| new | Пустой каталог. Первая вылазка и экипировка стартовой сумки. |

~~~powershell
$projectPath = 'F:\UnityProjects\Trash-Hunter'
$pipeline = @('--caller','plugin','--skill','unity-pipeline','--project-path',$projectPath,'--format','json')
unity command script eval @pipeline -- --file AgentScripts/Verification/VerifySceneTransitions.cs --timeout 50
~~~

После каждого прогона выйти из Play Mode. После серии вернуть переменные,
исходную сцену и временные параметры Editor. Для авторинга Home и Trader
открыть только сохранённый ContainerSearch в Edit Mode и вызвать
script run с файлом AgentScripts/Authoring/AuthorWorldScenes.cs и точкой
входа AuthorWorldScenes.Create.
[Результаты I-160](sessions/2026-11-27-i160-world-locations.md).

## Проверка квестов

Запустить в Edit Mode. [VerifyQuestJournal.cs](../AgentScripts/Verification/VerifyQuestJournal.cs)
создаёт изолированные слоты в Logs/I-170/, загружает [два определения](../AgentScripts/Fixtures/i170-quests.json)
и вызывает команды журнала, осмотра и торговли. Скрипт сам восстанавливает
переменную слота. Порядок полей и действий описан в
[архитектуре](ARCHITECTURE.md#квесты-i-170).

~~~powershell
$projectPath = 'F:\UnityProjects\Trash-Hunter'
$pipeline = @('--caller','plugin','--skill','unity-pipeline','--project-path',$projectPath,'--format','json')
unity command script eval @pipeline -- --file AgentScripts/Verification/VerifyQuestJournal.cs --timeout 30
~~~

### Игровой маршрут поручения старьёвщика

`VerifyTraderTurntable.cs` запускается через `script eval` в Play Mode на
изолированном слоте. Прогнать `offer` или `offer-early` из слота у старьёвщика
до первой продажи, `resume` после перезапуска из сохранённой четвёртой попытки
и `finished` после перезапуска из слота с завершённым квестом. Фаза выбирается
переменной `TRASH_HUNTER_CHECK`. Для `offer` подготовить seed с двумя пропусками,
для `offer-early` — с двумя появлениями. Команды, подготовка и результаты
для текущего входа через F даны в [отчёте I-280](sessions/2026-11-28-i280-turntable-dialogue.md).
Ранние варианты seed описаны в [отчёте I-180](sessions/2026-11-27-i180-trader-turntable.md).

## Проверка переходов и квеста в Windows Player

Для измерения в Editor открыть Startup через playModeStartScene. В свежий
каталог под `Logs/I-190/` скопировать
[слот I-110](../AgentScripts/Fixtures/i110-pile-measurement.json) как
`slot.json`. Установить `TRASH_HUNTER_EDITOR_SAVE_DIR` в процессе Editor
и проверить путь до входа в Play. Скрипт проходит F5 и шесть кругов через
поиск, дом и старьёвщика. Снять отдельный холодный захват до входа в Play и
захват маршрута через `diagnostics profiler_record` с CPU и Memory.
После проверки восстановить настройки Editor.

~~~powershell
$pipeline = @('--caller','plugin','--skill','unity-pipeline','--project-path','F:/UnityProjects/Trash-Hunter','--format','json')
unity command script eval @pipeline -- --file AgentScripts/Verification/MeasureWorldTransitions.cs --timeout 35
~~~

Для проверки квеста собрать отдельный StandaloneWindows64 Development
Player `TrashHunterWorldQA.exe` с Pipeline Runtime и четырьмя сценами
Startup, ContainerSearch, Home и Trader в указанном порядке. Поместить
[стартовый слот квеста](../AgentScripts/Fixtures/i190-trader-start.json) под
именем `slot.json` в свежий каталог. Запустить три отдельных процесса
из корня проекта с одним `-trash-hunter-save-dir <каталог>` и фазами
`-trash-hunter-check offer`, `resume`, `finished` по очереди.
После каждого запуска выполнить проверку, затем штатно закрыть процесс.

~~~powershell
unity command script eval @pipeline --runtime TrashHunterWorldQA -- --file AgentScripts/Verification/VerifySearchPlayer.cs --timeout 85
~~~

Итоговый Release сохраняется отдельно в `Builds/I-190/` с выключенным
Pipeline Runtime и копией уведомления о лицензии. Результаты и условия
замеров приведены в [отчёте I-190](sessions/2026-11-27-i190-world-acceptance.md).

## Проверка главы в Windows Player

Для исходного маршрута декабря использовать процедуру из [отчёта I-240](sessions/2026-11-28-i240-chapter-windows.md#воспроизведение). Два отдельных запуска Windows x64 Development Player проходят от новой игры до кассетника и продолжают во втором дворе. Для запуска нужен свежий изолированный слот в Logs/I-240/ и обычное окно Player.

## Редактор сюжетного эпизода

Основной рабочий процесс для ИИ-агента — [править файлы напрямую](#авторинг-через-файлы).
Окно Unity подходит для ручной работы.

### Авторинг через файлы

1. Менять темы в [TraderDialogue.json](../Assets/TrashHunter/Resources/TraderDialogue.json).
   Для новой темы с записью факта взять за образец `trader-home-tag`. Задать
   уникальный `id`, условие `condition` и ссылку `grantsFact` на существующий
   факт из [ChapterStory.json](../Assets/TrashHunter/Resources/ChapterStory.json).
   Определения фактов, правила вещдоков и условие доступа во двор мастерских
   править в `ChapterStory.json`. Сохранять занятые пары ID и `saveBit`.
   Для записи на ремонтируемом вещдоке используется поле `recordingFact`
   и ключ текста соответствующего факта. [Контракт I-450](ARCHITECTURE.md#изучение-записи-кассетника-i-450).
   Ключи реплик должны быть в таблицах [RU](../Assets/TrashHunter/Resources/Localization/ru.json)
   и [EN](../Assets/TrashHunter/Resources/Localization/en.json).
2. Сохранить JSON в UTF-8 и выполнить [диагностику главы](#диагностика-сюжетных-данных).
   Исправить ошибки и повторить команду до успешного результата.
3. Дождаться импорта ресурсов в Unity. Из терминала импорт изменённого
   каталога можно выполнить в подключённом Editor через Pipeline. Затем
   проверить изменённый шаг в новой Play-сессии на изолированном слоте.
   [Проверка правки JSON через Pipeline](sessions/2026-11-29-i300-chapter-story.md#свежие-проверки).

### Диагностика сюжетных данных

Запустить команду в PowerShell с подключённым Editor. Проверка читает
файлы с диска до импорта и до входа в Play Mode.

```powershell
$pipeline = @('--caller','plugin','--skill','unity-pipeline','--project-path','F:/UnityProjects/Trash-Hunter','--format','json')
unity command script eval @pipeline -- 'return TrashHunter.Authoring.StoryEpisodeDiagnostics.Check();'
```

Для проверки копии передать путь к папке ресурсов. В ней нужны
`ChapterStory.json`, `TraderDialogue.json`, `QuestCatalog.json`,
`LootCatalog.json`, `Localization/ru.json` и `Localization/en.json`.

```powershell
unity command script eval @pipeline -- 'return TrashHunter.Authoring.StoryEpisodeDiagnostics.Check(\"Logs/I-320/copy\");'
```

Код 0 означает, что проверка прошла. При ошибке данных CLI возвращает 6,
а сообщение указывает главу, каталог и проблемную запись. Если парсер
отклоняет каталог, сначала исправить указанную запись и повторить запуск.
При структурно целых данных проверка собирает ошибки доступности, текста
и пар ID с битами формата 6. Правила и ключи сюжетных целей для журнала
редактируются в `ChapterStory.json`. [Контракт целей](ARCHITECTURE.md#данные-журнала-i-330) ·
[Отчёт I-320](sessions/2026-11-29-i320-story-diagnostics.md).

После успешной проверки и при необходимости принудительного импорта
подставить путь изменённого в проекте каталога.

```powershell
$catalogPath = 'Assets/TrashHunter/Resources/TraderDialogue.json'
$import = 'AssetDatabase.ImportAsset(\"{0}\", ImportAssetOptions.ForceSynchronousImport); return AssetDatabase.LoadAssetAtPath<TextAsset>(\"{0}\").text == System.IO.File.ReadAllText(\"{0}\");' -f $catalogPath
unity command script eval @pipeline -- $import
```

### Работа через окно Unity

В Edit Mode открыть **Tools → Trash Hunter → Story Episode**. Окно меняет
темы разговора со старьёвщиком в [TraderDialogue.json](../Assets/TrashHunter/Resources/TraderDialogue.json).
Списки фактов и поручений берутся из [ChapterStory.json](../Assets/TrashHunter/Resources/ChapterStory.json)
и [QuestCatalog.json](../Assets/TrashHunter/Resources/QuestCatalog.json).
Для пробных правок заранее сохранить копию каталога тем и после выхода
из Play Mode восстановить её.

1. **Изменить условие.** Выбрать тему в верхней строке. В разделе «Условие»
   включить требование первой продажи, выбрать доступное поручение или
   отметить нужные факты. В «Требуются все факты» каждый отмеченный факт
   обязателен. «Скрыть, если известны все факты» срабатывает, когда известны
   все отмеченные факты.
   Пустой список не ограничивает тему.
2. **Добавить сюжетную тему.** Нажать «Добавить тему» и задать уникальный ID.
   Заполнить ключи названия, ответа после подтверждения, кнопки подтверждения
   и ошибки записи. Каждый ключ должен быть в таблицах [RU](../Assets/TrashHunter/Resources/Localization/ru.json)
   и [EN](../Assets/TrashHunter/Resources/Localization/en.json). В разделе
   «Подтверждение» выбрать факт, который запишется после нажатия кнопки.
   Поле «Факты в реплике до подтверждения» задаёт содержание ответа до записи.
   Если игрок должен сначала узнать эти сведения, указать их также в
   условии темы.
3. **Сохранить и проверить.** Нажать «Сохранить». Unity обновит каталог тем.
   Закрыть и снова открыть окно, сверить условие и подтверждаемый факт.
   В новой Play-сессии с изолированным слотом открыть разговор по F.
   Проверить появление темы при выполненном условии. После подтверждения тема доступна для
   перечитывания без новой записи. Для проверки скрытой темы взять слот,
   на котором условие не выполнено и подтверждаемый факт ещё неизвестен.

Окно показывает ошибку проверки при сохранении и оставляет черновик. Если
файл изменился на диске, скопировать нужные правки из черновика и снова
открыть окно, чтобы загрузить актуальный каталог. Существующие ID фактов и
`saveBit` нужны автослотам формата 6. Правила вещдоков, маршрута и сами
определения фактов находятся в [контракте данных](ARCHITECTURE.md#сюжетные-данные-первой-главы-i-300).

[Сценарий I-310](../AgentScripts/Verification/VerifyStoryEpisode.cs) показывает
пример под условия первой главы. Запуск и восстановление исходных данных
описаны в [отчёте](sessions/2026-11-29-i310-story-episode-editor.md#повтор).

## Структура проекта

| Путь от корня | Содержание |
|---|---|
| `Assets/TrashHunter/Scenes/` | Список сборки начинается с `Startup`, далее `ContainerSearch`, `Home`, `Trader`, `SecondYard` и `ResidentialYard`. |
| `Assets/TrashHunter/Content/Models/Environment/` | Модели дворов, строительные модули и мебель. |
| `Assets/TrashHunter/Content/Models/Items/` | Модели находок, упаковок и поясной сумки. |
| `Assets/TrashHunter/Content/Search/` | Общие материалы и текстуры поиска, меши кучи, префабы игрока и HUD. |
| `Assets/TrashHunter/Runtime/` | `World/` для загрузки и областей сцен, `Run/` для состояния и автослота, `Search/` для поиска и игрока, `Inventory/` для сумки и каталога, `Ui/` для представлений и строк. |
| `Assets/TrashHunter/Editor/` | Окна редактирования сюжетного эпизода и сохранений. |
| `Assets/TrashHunter/Resources/` | Каталоги добычи, квестов, фактов главы и тем старьёвщика, строки RU/EN. Пути относительно `Resources` используются при загрузке. |
| `Assets/Diagnostics/` | Техническая сцена `SetupCheck` для проверки установки. |
| `Assets/Settings/` | Профили рендера Unity, общий `PipelineVolumeProfile` и Input Actions в `Input/`. |
| `AgentScripts/` | `Authoring/` для авторинга, `Blender/` для экспорта моделей, `Diagnostics/` для диагностики, `Verification/` для проверок и замеров, `Fixtures/` для их входных данных. |

Во всех трёх дворах окружение лежит в `Environment`, свет в `Lighting`,
выход, точки входа и стартовая сумка в `Interaction Points`. Объекты
поиска лежат в `Search Items`, а сохранённые маркеры ручных укладок —
в `Layout Reference Poses`. В `Home` и `Trader` оболочка комнаты и дверь
сгруппированы в `Environment/Room Shell` и `Environment/Entrance`.
Точки входа остаются под областями своих сцен. Области сцен и
`EventSystem` находятся в корне, где их находит игровой код.
Перемещайте сцены и ассеты через Editor с сохранением GUID.

## Официальные инструкции

- [Unity CLI](https://docs.unity.com/en-us/unity-cli/use-unity-cli)
- [Установка и подключение Pipeline](https://docs.unity.com/en-us/unity-cli/unity-pipeline/unity-pipeline-package)
- [Команды Editor и проектов](https://docs.unity.com/en-us/unity-cli/reference/editor-project-commands)
- [Официальный Unity-плагин](https://github.com/Unity-Technologies/unity-agent-plugin)

Сверены 16 ноября 2026. Команды script run дополнительно сверены с локальной
документацией Pipeline 1.0.0 в Library/PackageCache/com.unity.pipeline@*/Documentation~.
