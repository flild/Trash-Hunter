# B-110 — Старый мобильный телефон RetroMobile

02.12.2026 · `F:\UnityProjects\Trash-Hunter` · `main` · `11ac2a5`

Retro Phone из Retro Office Pack адаптирован для коллекции «На связи».
Сохранены высокий корпус, кнопки и выключенный экран. Антенна укорочена
относительно исходной модели. Добавлена отдельная крышка батарейного отсека
с наклейкой «Дворовая мастерская» и обведённым условным номером 01-47.
Точный размер и номер выбраны для этого ассета. [Лицензия CC0 и исходные файлы](../THIRD_PARTY_NOTICES.md).

Ассет лежит в `F:\UnityProjects\Trash-Hunter\Assets\TrashHunter\Content\Models\Items\RetroMobile`.

| Путь внутри ассета | Содержимое |
|---|---|
| `Source/RetroMobile.blend` | Модель, ориентиры коллизии и осмотра |
| `Export/RetroMobile.fbx` | Статическая поза с закрытой крышкой и выдвинутой антенной |
| `Materials/RetroMobile.materials.json` | Слоты, ориентация, параметры материалов, коллизии и деталей |
| `Textures/RetroPhone_texture.png` | Атлас автора, 256 × 256 |
| `Textures/RetroMobile_RepairLabel.png` | Собственная наклейка, 256 × 256 |

Габарит с антенной — 46,8 × 52,1 × 251,6 мм по осям Blender. Лицевая
сторона направлена вдоль −Y. Ориентир коллизии 48 × 54 × 198 мм охватывает
корпус с крышкой и кнопками. Антенна находится за его пределами. Отдельные
кнопки, антенна и крышка имеют свои начала координат. Наклейка привязана к крышке.

## Проверка в Blender 5.3.0

```powershell
& 'F:\Games\Steam\steamapps\common\Blender\blender.exe' -b -t 4 --factory-startup --python-exit-code 2 --python 'F:\UnityProjects\Trash-Hunter\Logs\B110\build_mobile.py'
& 'F:\Games\Steam\steamapps\common\Blender\blender.exe' -b -t 4 --factory-startup --python-exit-code 2 --python 'F:\UnityProjects\Trash-Hunter\Logs\B110\check_mobile.py'
```

Получены `B-110 BUILD PASS`, `B-110 FBX PASS` и `B-110 PASS`. При повторном
импорте FBX проверены 24 меша и 434 треугольника, положения вершин, начала
координат, UV без вырожденных граней и слоты материалов. Повторный импорт
сохранил привязку наклейки к крышке. В исходнике проверены относительные
пути к двум текстурам и попадание корпуса в ориентир коллизии. На холодном
кадре различимы силуэт, экран и клавиатура. На тёплом крупном плане читаются
штамп и номер. Кадры лежат в `F:\UnityProjects\Trash-Hunter\Logs\B110`.

Импорт Unity, материалы URP, коллайдер, префаб и проверка в игре относятся
к интеграции. Следующий этап очереди — U-010.
