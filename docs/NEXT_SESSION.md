# I-400 · Установка крепления SV-04

Взять I-400 по [передаче](relay/HANDOFF.md). Сверить
[инструкции проекта](../AGENTS.md), Git, [бэклог декабря](BACKLOG.md#декабрь-2026)
и [контекст](relay/CONTEXT.md).

Прочитать [контракт I-390](ARCHITECTURE.md#диагностика-крепления-sv-04-i-390)
и правила C-048–C-051 в [реестре решений](DECISIONS.md). Начать с
[SettlementSession](../Assets/TrashHunter/Runtime/World/SettlementSession.cs),
[Workbench](../Assets/TrashHunter/Runtime/World/Workbench.cs) и
[GameState](../Assets/TrashHunter/Runtime/Run/GameState.cs). Сверить с
владельцем жест совмещения и закрепления, если решение ещё открыто.

Довести подготовленный подбор до установки выбранной рейки. Промах и
отмена сохраняют материал в запасе, успешная установка видна при повторном
осмотре. Общая приёмка ремонта, мойки, цены и автослота относится к I-410.
