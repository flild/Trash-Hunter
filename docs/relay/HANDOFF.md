# Передача «Живых дворов»

`F:\UnityProjects\Trash-Hunter`, ветка `main`. [План](PLAN.md) · [контекст](CONTEXT.md)
· [учёт файлов](FILES.md).

## LY-090 · done

30.12.2026 · База abb94a7. В Pawnshop.unity под Service counter установлен
Broker. Модель и цикл Count в Assets/TrashHunter/Content/Models/Broker.
[Выбор владельца C-222](../design/ART_DIRECTION.md#владелец-ломбарда-ly-090)
реализован в SettlementSession. В помещении свободная ходьба. ЛКМ по окошку
или E у прилавка открывают меню с фиксированным видом на лоток. CounterDisplay
раскладывает вещи. DealerReaction переключает внимание со счётов на игрока
и на выбранный товар, при закрытии хозяин возвращается к работе.

[Отчёт и результаты](../sessions/2026-12-30-ly090-broker.md) · [команды](../DEVELOPMENT.md#проверка-владельца-ломбарда-ly-090).
Unity 6000.6.9f1, CheckSO090.Sample, 241 положение. Через RunItemRoute.ps1
пройдены CheckSO080, CheckSO090, CheckSO130 и CheckSO130English с продолжением,
CheckLY060 с фазой route. Проверены подход, отмена, отказ записи, однократная
продажа РП-07 за 310 ₽ и сдача SV-17 за 430 ₽, продолжение с активным
и завершённым тестовым заказом. В конце Play остановлен, настройки возвращены,
консоль без ошибок и предупреждений. Без ручного прохождения, перезапуска
Editor, других разрешений, полного регресса предметов и сборки.

Вопросов и незавершённых правок LY-090 нет. До этапа изменены
`Assets/TrashHunter/Resources/CacheFinds/Note ink.mat`, `Notes.mat`, `Paper band.mat`.
Оставлены вне коммита. Сохранить исходные 13 FBX в Mixamo/ вне Git.

## Далее LY-100 · todo

[Старт и обязательные документы](../NEXT_SESSION.md). Сначала осмотреть верстак
в RepairShop.unity и сверить взаимодействия с SettlementSession, TradeCounter,
[CheckSO100](../../AgentScripts/Verification/CheckSO100.cs) и
[CheckSO120](../../AgentScripts/Verification/CheckSO120.cs).
Проверить актуальные цены и вход в лавку с учётом LY-070. До импорта
проверить права. Существенные открытые решения обсудить с владельцем.
LY-100 ещё не начат.
