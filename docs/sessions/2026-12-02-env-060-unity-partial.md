# ENV-090 — Unity-интеграция ENV-060 (частичный результат)

## Проверено

Подключённый Editor: Unity 6000.6.9f1, Pipeline 1.0.0. Исходный read-only аудит
сцен выполнен через `script run`. Историческая версия скрипта есть в
Git (`c2d41ef`, класс `InspectSettlementScenes`). Сцены загружались additive, закрывались без сохранения;
`dirty=false`.

| FBX | Renderers / slots | Unity bounds X × Y × Z, м |
|---|---:|---:|
| `HomeWorkbench` | 12 / 4 | 2,35 × 0,85 × 0,90 |
| `HomeStorageCabinet` | 11 / 4 | 2,00 × 1,80 × 0,80 |
| `TraderCounter` | 7 / 5 | 3,20 × 0,95 × 0,95 |
| `TraderStockCabinet` | 11 / 5 | 1,50 × 2,00 × 0,65 |

В Unity вертикальна ось Y; размеры Blender отчёта были XYZ с вертикалью Z,
поэтому значения преобразованы в Unity X/Y/Z без изменения геометрии. У всех
18 импортированных материалов API Editor подтвердил shader
`Universal Render Pipeline/Lit`.

Подтверждены ссылки: Home `SearchSceneScope.entry → Home Entry`,
`SettlementSession.workbench → Workbench Display`; Trader
`SearchSceneScope.entry → Trader Entry`, `SettlementSession.counter → Counter Display`.
У блока `Storage Cabinet` старый рендерер и BoxCollider имеют bounds
2,00 × 1,80 × 0,80 м в позиции (-2,4; 0,9; 3,8). У `Stock Cabinet` bounds
1,50 × 2,00 × 0,65 м, BoxCollider и позиция (-2,8; 1,0; 4,35).

## Не завершено

Сцены не изменялись и не сохранялись. Итоговая проверка по каждой отдельной части
мебели и безопасному размещению не завершена; поэтому ENV-090 остаётся частичным.
Не удалять `Storage Top` или `Counter Top`, пока отдельное сопоставление с FBX
не докажет замену. Не изменять `Counter Display`: `SettlementSession.counter`
ссылается на него; в поддереве есть интерактивный RadioSV17 и коллайдеры.
Перед авторингом получить компактный полный вывод по точным root-объектам и
компонентам. Авторинг выполнять отдельным Editor-скриптом в
`AgentScripts/Authoring/`, с Undo, проверкой ссылок и размеров до сохранения.

## Console и сохранность

При чтении Console: `compilationFailed=false`, 9 ошибок и 5 предупреждений в
счётчиках. Ошибки, прочитанные через `console get`, содержат прежние сообщения
Windows `Blender could not be found` от открытия `.blend` через файловую
ассоциацию; новых ошибок компиляции или от аудита не замечено. До завершения
проверить baseline Console ещё раз.

Не откатывать изменение `ProjectSettings/URPProjectSettings.asset`
(`m_ProjectSettingFolderPath: URPDefaultResources`). Не удалять чужие untracked
`WorkshopFacade`, `ENV060_Furniture` и прочие ENV-файлы. Итоговая проверка сохранённых сцен и расстановки
описана в [завершённом ENV-090](2026-12-02-env-090-settlement-furniture.md).

## Свежие проверки

- `InspectSettlementScenes.Summary`: выполнен, без diagnostics; сцены после чтения
  не dirty.
- `InspectSettlementScenes.ValidateMaterials`: все 18 материалов используют URP/Lit.
- `editor status`: Editor ready, compilation не выполняется, Play Mode stopped.
- `git diff --check`: выполнен; итоговую проверку документации выполнить перед
  закрытием следующего этапа.