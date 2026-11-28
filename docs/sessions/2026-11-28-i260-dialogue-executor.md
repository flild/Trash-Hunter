# I-260 · Исполнитель действий диалога

28 ноября 2026. База этапа — `ef7eb74` в ветке `main`. Рабочее дерево на старте чистое.

На действующих экранах J и G нажатие Enter передаёт ID темы в
[DialogueExecutor](../../Assets/TrashHunter/Runtime/World/DialogueExecutor.cs).
Исполнитель получает доступные темы из каталога в момент подтверждения.
Предложение РП-07 вызывает `QuestJournal.Accept` с ID из ресурса.
Вопрос о метке вызывает `GameState.AskAboutBatch`. Успех каждой команды
подтверждает существующая запись через `GameState.Publish`. Формат автослота — 6.

## Свежие проверки

- В Unity Editor 6000.6.9f1 перекомпиляция завершилась без ошибок. В итоговой консоли 0 ошибок и 0 предупреждений, курсор остался 13.
- [VerifyDialogueExecutor](../../AgentScripts/Verification/VerifyDialogueExecutor.cs) прошёл 13 проверок в Play Mode на RU и 5 на том же слоте при новом запуске Play Mode. Сценарий передаёт игровые клавиши через Input System. Слот начинается у старьёвщика после первой продажи и чтения обеих сторон метки.
- Открытие обеих тем, Escape, блокировка `slot.pending`, а также повтор недоступной темы, пустой и неизвестный ID сохранили снимок в памяти и содержимое основного и резервного файлов. После освобождения файла повторное подтверждение каждой темы меняло только ожидаемые поля и добавляло одну ревизию. Новый Play Mode восстановил шаг `show-turntable` и факт наводки.
- Движение игрового кадра подтверждено перед каждой фазой. Play Mode остановлен, параметры ввода и переменные слота и локали восстановлены. Изолированные файлы остались в `Logs/I-260/`.
- Повторный сценарий `VerifyDialogueCatalog.Run` из I-250 прошёл 33 проверки в Edit Mode, включая одновременную доступность тем и ключи RU/EN. Историческая сквозная Windows-приёмка относится к [I-240](2026-11-28-i240-chapter-windows.md).

Свежая игровая проверка охватывает текущие экраны на RU в Unity Editor.
За её пределами — Windows Player, полный перезапуск Editor и ручной проход.
Для ручной сверки после первой продажи и чтения обеих сторон метки открыть J
и G у старьёвщика. Escape возвращает к вещам. Enter принимает поручение
в J или показывает наводку в G. После продолжения обе отметки сохраняются.

## Повтор

Локальные справочники Unity CLI/Pipeline: `integration-advanced.md`,
`playmode-verification-loop.md`, `scripts.md`, `build-and-compilation.md`,
`editor-lifecycle-and-observability.md` и `runtime.md`.

```powershell
$pipeline = @('--caller', 'plugin', '--skill', 'unity-pipeline',
    '--project-path', 'F:\UnityProjects\Trash-Hunter', '--format', 'json')
$probe = 'AgentScripts/Verification/VerifyDialogueExecutor.cs'
unity command script recompile_status @pipeline
unity command script run @pipeline -- --file $probe --entry VerifyDialogueExecutor.Prepare
```

Запустить Play Mode и дождаться движения кадров по [процедуре Unity](../DEVELOPMENT.md#подключение-и-запуск-editor).
Выполнить `script run` с `--file $probe --entry VerifyDialogueExecutor.Run --args '[false]'`.
Остановить Play Mode, запустить его снова на том же слоте и повторить Run с
`--args '[true]'`. После остановки вызвать `VerifyDialogueExecutor.Restore`
через `script run` с тем же файлом и проверить `console status`.
