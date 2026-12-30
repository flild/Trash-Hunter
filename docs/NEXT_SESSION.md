# Живые дворы · LY-160

Выполнить только LY-160 через `$relay`. Прочитать [AGENTS.md](../AGENTS.md),
[карту](README.md), [состояние](PROJECT_STATE.md), [передачу](relay/HANDOFF.md),
[план](relay/PLAN.md), [контекст](relay/CONTEXT.md), [учёт файлов](relay/FILES.md)
и [DEVELOPMENT](DEVELOPMENT.md). Сверить Git и сохранить посторонние правки.

Сверить [решения владельца](DECISIONS.md#живые-дворы-и-дальнейшая-игра),
[обустройство убежища](design/ART_DIRECTION.md#обустройство-убежища-gp-130)
и [дворовую трансляцию](design/ART_DIRECTION.md#трансляция-элт).
В Runtime проверить HomeAppliance, HomePlacement, GameState.HomeAppliances,
GameState.HomePlacement, SettlementSession и SearchSession. Согласовать
с владельцем включение и выключение поставленного ЭЛТ, поведение без
сигнала и сохранение состояния. Дождаться ответа по зависимым решениям.

В Editor проверить включение, выключение, осмотр, перестановку, продолжение
и сохранность SO-170 во дворе. Не начинать LY-170 и подключение
видеомагнитофона. Обновить документы, отчёт и передачу. Сделать отдельный
локальный коммит.
