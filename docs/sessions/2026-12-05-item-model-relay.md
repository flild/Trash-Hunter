# Подготовка эстафеты готовых моделей

5 декабря 2026 года · `F:\UnityProjects\Trash-Hunter` · `main`

Подготовлены 50 этапов, по одному предмету на этап. Среди них переносимая
электроника, инструменты, бытовые приборы, простая добыча, упаковка и крупные
сценические предметы. Для повторов типа выбран один корпус на роль. Платные
выпуски наборов остаются источниками для отдельного обсуждения. Подборка
отталкивается от [первого исследования](2026-12-05-ready-item-models.md).

Ранее адаптированные `RetroMobile` и `VintageCRT` включены в очередь именно
для подключения к игре. Вместе с переносным радио они составляют выбранную
серию «На связи». Места их появления и роль телевизора уточняются перед
зависимыми этапами. Остальные предметы используют существующие дворы,
осмотр, мойку, ремонт и торговлю в пределах возможностей своего типа.
[Дизайн серии](../design/ART_DIRECTION.md#коллекция-бытовой-электроники) ·
[Интеграция моделей](2026-12-02-blender-gameplay-integration.md).

## Источники

Состав, форматы и условия ниже сверены по публичным страницам на дату
подготовки. Пакеты перечислены как источники отдельных моделей. Перед
включением конкретного файла сверить фактическое содержимое, лицензию
архива, атрибуцию и версию или SHA-256. Итоговый учёт уже использованных файлов
ведётся в [уведомлениях проекта](../THIRD_PARTY_NOTICES.md).

[CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) позволяет
коммерческое использование, изменение и распространение, атрибуция
добровольна. [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)
позволяет те же действия с указанием автора и источника, ссылкой на лицензию
и указанием сделанных правок. Индивидуальные условия наборов указаны явно.

| Источник в плане | Точный пакет или модель | Форматы и условия |
|---|---|---|
| Retro Office | RetroBlockStudio, `Retro_Assets_Pack.zip`. [Retro Office Pack](https://retroblockstudio.itch.io/retro-office-pack) | OBJ/MTL, Blockbench, текстуры. CC0. Для ТВ и телефона уже зафиксирован архив, для остальных файлов сверить скачанную версию. |
| Horror Items | 3Dexter3D, `HorrorKit-V2.0.zip`. [Horror Items](https://3dexter.itch.io/retrohorrorkit) | CC0. Текстуры 256–1024 px. Формат выбранных мешей уточнить в архиве. |
| draws4kids | `vhs_CAMERA.glb` и `VHS_camera_256x256.jpg`, без номера версии на странице. [VHS Camera Retro PS1 Asset](https://draws4kids.itch.io/vhs-camera-retro-low-poly-asset) | GLB и JPG. CC BY 4.0. |
| Retro Kitchen | GodNacha, `FREE_RetroKitchenProps.zip`. [Retro Kitchen Props](https://godnacha0.itch.io/retro-kitchen-props) | FBX, текстуры и пакет Unity. Коммерческое использование и правки разрешены, требуется указание автора. Распространение и перепродажа исходных ассетов запрещены. |
| Lewie | `retro_props.zip`. [PSX Retro Props Pack](https://lewie-kowalski.itch.io/psx-retro-props-pack) | FBX, OBJ, `.blend`, PNG. CC0. Страница явно перечисляет дрель, колонку, ключи, ножницы, пилу, ленту, CCTV, огнетушитель и генератор. |
| Poly Haven Cassette | Mateusz Sadek, `portable_cassette_player`. [Portable Cassette Player](https://polyhaven.com/a/portable_cassette_player) | Blender, glTF, FBX. CC0. Исходная геометрия и карты рассчитаны на более детальный вид, чем наш. |
| Vinish Retro Tech | vinish.dev, Rotary Phone, VCR and Tape, Boombox, Typewriter. [Retro Tech](https://vinish.dev/free-3d-models/retro-tech) | GLB и OBJ. CC BY 4.0. Телефон имеет отдельную трубку, кассета видеомагнитофона — отдельный узел. |
| Dimon Wolf | `DimonWolf_PSX_VHS_Tape.zip`. [PSX VHS Tape](https://dimon-wolf.itch.io/psx-vhs-tape) | FBX, GLB, текстуры 256 × 256. CC0. |
| Industrial Props | Big Fat Caracal, `psx-industrial-props-v1.0.0-cc0.zip`. [PSX Industrial Props Vol. 1](https://bigfatcaracal.itch.io/psx-industrial-props-vol-1) | GLB, OBJ/MTL, PNG. CC0. В очереди монитор, ящик, коробка предохранителей и канистра. |
| Ghinem | `PSX_Old_Objects_90s_TV_Room_FREE.zip`. [PSX Free Pack](https://ghinem.itch.io/psx-free-pack) | Пульт, настенные часы и эмалированная лампа перечислены на странице. Коммерческое использование и правки разрешены, указание автора добровольно. Отдельная перепродажа или перераспространение моделей запрещены. [Точный GLB пульта](../THIRD_PARTY_NOTICES.md#пульт-телевизора-из-psx---free-pack) · [Точный GLB часов](../THIRD_PARTY_NOTICES.md#настенные-часы-из-psx---free-pack) · [Точный GLB лампы](../THIRD_PARTY_NOTICES.md#настольная-лампа-из-psx---free-pack). |
| Table Clock Kit | Free Game 3D Assets, `room-table-clock-kit`, v001. [Room Table Clock Kit](https://3d.freegameui.net/en/models/room-table-clock-kit) | FBX/GLB. CC0. В ITM-190 использованы аналоговый будильник и его цветовой атлас. [Точный GLB и лицензия](../THIRD_PARTY_NOTICES.md#будильник-из-room-table-clock-kit). |
| Electric Fan Kit | Free Game 3D Assets, `room-electric-fan-kit`, v001. [Room Electric Fan Kit](https://3d.freegameui.net/en/models/room-electric-fan-kit) | FBX/GLB. CC0. Взят компактный вариант `CR_*`. [Точный GLB и лицензия](../THIRD_PARTY_NOTICES.md#настольный-вентилятор-из-room-electric-fan-kit). |
| Household Goods | mastjie, `household_goods.zip`. [Low Poly Household Goods](https://mastjie.itch.io/low-poly-household-goods) | FBX, glTF. CC0. Подбирать формы чайника, тостера, блендера и стиральной машины, затем дорабатывать материалы. |
| Vinish Kitchen | vinish.dev, Espresso Machine. [Kitchen](https://vinish.dev/free-3d-models/kitchen) | GLB и OBJ. CC BY 4.0. |
| Grab3D | Lava Lamp. [Lava Lamp](https://grab3d.com/models/furniture/lava-lamp/) | Blender, FBX, GLB и OBJ. CC0, есть отдельные `LICENSE.txt` и манифест. Предварительно оценить объём упрощения геометрии и материала. |
| Small Tools | Amos, `PSX_Tools_FBX.zip` или `PSX_Tools_GLTF.zip`. [PSX Small Tools Pack](https://amos-makes.itch.io/psx-tools) | FBX/glTF. CC0. Из набора выбран молоток. |
| Poly Haven Spray | James Ray Cock, `spray_paint_bottles`. [Spray Paint Bottles](https://polyhaven.com/a/spray_paint_bottles) | Blender, glTF, FBX. CC0. Выделить один баллончик, пересобрать карты под игру. |
| Soviet Apartment | Flipperside, `PSXgraphics-SovietApartment-CC0-v1.1.zip`. [PSX Soviet Apartment Props](https://flipperside.itch.io/psx-soviet-apartment-props) | Blender, FBX, GLB, OBJ/MTL. CC0. Выбраны банка, кружка, неваляшка и пружинка. |
| Lowbit Lab | `PSX_90s_House_Interior_FREE_Sample.zip`, Teddy Bear. [PSX 90s House Free Sampler](https://lowbitlab.itch.io/free-psx-90s-house-sampler) | Бесплатный архив, обновлённый 11.12.2026, — CC0 1.0. [Файлы и хеши](../THIRD_PARTY_NOTICES.md#плюшевый-медведь-из-psx-90s-house-free-sampler). |
| 3DAssets.dev | 3D Assets, Shoe box with lid off, `25392/v1`. [Shoe Box](https://3dassets.dev/assets/retail-store-fixtures-and-mall-shoe-box-open-36d5b45c) | GLB, CC0. Страница указывает применение AI-инструментов. Крышка в открытой позе рядом с коробкой. |

В резерве [PSX Electronics Asset Pack от Animimo Studios](https://animimostudios.itch.io/psx-electronics-asset-pack-free),
CC0, `.blend` и общий GLB. Для электроники из него сначала выделить нужную
модель и проверить геометрию, текстуры и отсутствие дублирования выбранного
корпуса. Для фонаря есть запасной корпус в Horror Items. Источник Everyday
Clutter не вошёл в очередь после ответа 404 при прямой проверке страницы.

## Проверки подготовки

Сверены заметки после P-013, правила арта, версии Unity и URP, каталог,
существующая обработка состояния и публичные страницы моделей. Показанные
в предыдущем исследовании фонарь, видеокамера и кухонная техника сравнивались
по рекламным кадрам с сохранённым кадром SV-17. Проверка исходных файлов,
материалов и поведения каждого нового предмета в Editor относится к этапу
интеграции. Первым идёт `ITM-010`, пробный игровой фонарь.

Проверены 50 уникальных ID, соответствие ссылок на источники, порядок
зависимостей, относительные Markdown-ссылки, UTF-8 и список временных файлов.
В очереди 47 этапов `todo` и три `blocked` до уточнения появления серии.
Проверка Git diff для изменённых документов и индекса прошла.
