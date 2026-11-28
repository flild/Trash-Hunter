# I-270 · Окно разговора

28 ноября 2026. Основа этапа — `cc40643` в ветке `main`. Рабочее дерево на старте чистое.

F в списке вещей старьёвщика открывает окно uGUI до и после первой продажи.
Две справочные темы объясняют продажу и рюкзак. Стрелки перемещают фокус,
Enter или щелчок открывает ответ. Кнопка «К темам» и Escape возвращают
фокус на выбранный вопрос. Из списка тем «Закончить разговор» или Escape
возвращает игрока к вещам. Длинный ответ переносится по ширине, при
переполнении доступна прокрутка. Сюжетные действия подключаются в I-280 и I-290.

Окно использует [общий SearchHud](../../Assets/TrashHunter/Content/Search/Prefabs/SearchHud.prefab),
цвета и шрифт игрового интерфейса. [TraderDialogueView](../../Assets/TrashHunter/Runtime/Ui/TraderDialogueView.cs)
показывает темы и ответы, [SettlementSession](../../Assets/TrashHunter/Runtime/World/SettlementSession.cs)
переключает режим встречи. В [сцене Trader](../../Assets/TrashHunter/Scenes/Trader.unity)
один EventSystem с Input System UI Input Module. Состав prefab и сцена
сохранены через Unity Editor по [сценарию авторинга](../../AgentScripts/Authoring/AuthorTraderDialogue.cs).

## Свежие проверки

- Unity Editor 6000.6.9f1, перекомпиляция завершена без ошибок. После прогона
  в консоли 0 ошибок и 0 предупреждений. Play Mode остановлен. Стартовая
  сцена, переменные слота и локали, параметры ввода и auto tick восстановлены.
- [VerifyTraderDialogue](../../AgentScripts/Verification/VerifyTraderDialogue.cs)
  прошёл по 21 проверке на RU и EN с отдельными слотами. В каждом прогоне
  подтверждено движение кадров. Сценарий подаёт реальные события Input System
  для клавиатуры и мыши. Проверены скрытое окно до продолжения, F, фокус,
  выбор обеих тем, возврат двумя способами, выход по Escape, мышью и Enter,
  отдельное открытие прилавка после выхода и повторное открытие окна.
  Команда перехода домой блокируется в разговоре. Основной и резервный файлы
  слота сохраняют содержимое.
- При размере Game View 1009 × 567 высота ответа по замеру uGUI — 190,3 на RU
  и 142,1 на EN при высоте области просмотра 312,7. Проверены перенос строк,
  границы длинного ответа, надпись кнопки и подсказка клавиатуры. При
  временном уменьшении области до 80 единиц Page Down и Page Up перемещают
  текст, затем исходная высота восстанавливается.
- В первом визуальном проходе просмотрена длинная реплика RU. Затем панель тем
  стала ниже, добавилась подсказка клавиатуры. Повторный просмотр в сцене Trader
  подтвердил читаемый фокус в RU и полный длинный ответ в EN. Кадры сохранены
  в `Logs/I-270/`.

Свежий прогон выполнен в Editor. Windows Player, ручной проход и проверка
на других разрешениях за рамками этого прогона. Для ручной проверки у
старьёвщика нажать F и открыть «Как продать находку?». После прочтения
нажать Escape дважды. Список вещей снова принимает Enter, который открывает
прилавок для выбранного предмета. Историческая Windows-приёмка относится к
[I-240](2026-11-28-i240-chapter-windows.md).

## Повтор

Справочники установленного uGUI 2.6.0: Canvas, Rect Transform,
Designing UI for Multiple Resolutions, Auto Layout, Vertical Layout Group,
Content Size Fitter, Layout Element, Scroll Rect, Event System, Input Modules,
Graphic Raycaster, Button, Selectable Navigation и TextMeshPro. Проверка
выполняется по [процедуре CLI/Pipeline](../DEVELOPMENT.md#подключение-и-запуск-editor).

~~~powershell
$p = @('--caller', 'plugin', '--skill', 'unity-pipeline',
    '--project-path', 'F:\UnityProjects\Trash-Hunter', '--format', 'json')
$probe = 'AgentScripts/Verification/VerifyTraderDialogue.cs'
unity command script recompile_status @p
unity command script run @p -- --file $probe --entry VerifyTraderDialogue.Prepare --args '[\"ru\"]'
unity command editor set_auto_tick @p -- --enabled true
unity command editor.playmode start @p
unity command job wait @p -- --condition '{\"member\":\"UnityEngine.Time.frameCount\",\"op\":\"changed\"}' --timeout 12
unity command script run @p -- --file $probe --entry VerifyTraderDialogue.Run --args '[\"topics\"]'
unity command capture game_view @p -- --source screen --output-path Logs/I-270/ru-topics.png
unity command editor.playmode stop @p
~~~

Для EN повторить с `Prepare` и аргументом `'[\"en\"]'`, для снимка ответа
передать `Run` аргумент `'[\"reply\"]'`. После остановки вызвать
`VerifyTraderDialogue.Restore` тем же `script run`, вернуть прежнюю настройку
auto tick и проверить `console status`.
