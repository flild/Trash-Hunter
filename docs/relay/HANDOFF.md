# Передача «Живых дворов»

`F:\UnityProjects\Trash-Hunter`, ветка `main`. [План](PLAN.md) · [контекст](CONTEXT.md)
· [учёт файлов](FILES.md).

## LY-080 · done

30.12.2026 · База 081e8b6. Продавец в Home.unity под Grocery kiosk/Vendor
протирает прилавок. Модель и Wipe в Assets/TrashHunter/Content/Models/Vendor.
DealerReaction приостанавливает движение и поворачивает голову к покупателю.
[Выбор владельца C-221](../design/ART_DIRECTION.md#продавец-киоска-ly-080)
реализован в SettlementSession и ExpeditionView. В Shop и ShopTickets вид
фиксирован, меню слева, при выходе возвращается прежняя камера.

[Отчёт, команды и результаты](../sessions/2026-12-30-ly080-vendor.md).
В Unity 6000.6.9f1 CheckSO050.Sample проверил 241 положение. Через
`AgentScripts/Verification/RunItemRoute.ps1 -Check` выполнены CheckSO050
и CheckFD130Kiosk с продолжением, CheckSO050English и CheckLY060 с фазой route.
191 проверка, включая подход, повтор, покупку, отказы и выплаты. В тестах
актуализированы цены по C-209. После правки света повторён CheckSO050 на RU.
В конце Play остановлен, настройки восстановлены, ошибок и предупреждений нет.
Без ручного прохождения, других разрешений, перезапуска Editor, полного
регресса предметов и сборки.

Открытых вопросов и незавершённых правок LY-080 нет. До этапа изменены
`Assets/TrashHunter/Resources/CacheFinds/Note ink.mat`, `Notes.mat`, `Paper band.mat`.
Оставлены вне коммита. Сохранить 13 исходных FBX владельца в Mixamo/ вне Git.

## Далее LY-090 · todo

[Старт и обязательные документы](../NEXT_SESSION.md). Сначала осмотреть
прилавок Pawnshop.unity с уровня игрока, сверить продажу и заказ с
SettlementSession, TradeCounter и [CheckSO090](../../AgentScripts/Verification/CheckSO090.cs).
Перед импортом проверить права на выбранные материалы. Существенные решения
обсудить с владельцем. LY-090 ещё не начат.
