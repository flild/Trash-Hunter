# B-090 — проигрыватель РП-07

01.12.2026 · `F:\UnityProjects\Trash-Hunter` · `main` · `11ac2a5`

Модель `RecordPlayerRP07` соответствует находке `turntable-rp07`. Размер
центрированного коллайдера из ContainerSearch — 430 × 160 × 350 мм по осям Unity.
Корпус и компоновка опираются на прототип поиска. Для дымчатой крышки выбран
отдельный шарнир. Маркировка «РП-07» на передней панели и шкала «33 / 45»
нарисованы в атласе. В Retro Office Pack проигрывателя нет. Поиск в Poly Haven
подходящую сборку не подтвердил. Геометрия и текстура созданы для проекта.

Файлы находятся в `F:\UnityProjects\Trash-Hunter\Assets\TrashHunter\Content\Models\Items\RecordPlayerRP07`.

| Путь внутри ассета | Содержимое |
|---|---|
| `Source/RecordPlayerRP07.blend` | Исходник с ориентирами коллизии и точками действия |
| `Export/RecordPlayerRP07.fbx` | Закрытая крышка, тонарм на опоре, диск неподвижен |
| `Materials/RecordPlayerRP07.materials.json` | Слоты, параметры прозрачности и оси деталей |
| `Textures/RP07_BaseColor.png` | Атлас 512 × 512 с маркировкой и локальным износом |

По осям Blender диск и тонарм поворачиваются вокруг Z, крышка — вокруг X,
переключатель скорости скользит вдоль X. Лицевая сторона направлена вдоль −Y.
Открытая крышка требует свободного места над корпусом.

## Проверка в Blender 5.3.0

```powershell
& 'F:\Games\Steam\steamapps\common\Blender\blender.exe' --background --factory-startup --python-exit-code 2 --python 'F:\UnityProjects\Trash-Hunter\Logs\B090\build_turntable.py'
& 'F:\Games\Steam\steamapps\common\Blender\blender.exe' --background --factory-startup --python-exit-code 2 --python 'F:\UnityProjects\Trash-Hunter\Logs\B090\check_turntable.py'
```

Получены `B-090 BUILD PASS` и `B-090 PASS`. После повторного импорта FBX
сохранились 35 мешей и 5 312 треугольников. Габарит закрытой модели составляет
426 × 347,1 × 155 мм по осям Blender и укладывается в коллайдер поиска.
Проверены UV, слоты, относительный путь к атласу, взаимное положение деталей
и пробное движение четырёх деталей отдельно от корпуса. На холодном кадре
читается табличка при закрытой крышке, на тёплом видны открытая крышка и органы
управления. Оба кадра лежат в `F:\UnityProjects\Trash-Hunter\Logs\B090`.

Создание `.meta` редактором, настройка материала крышки в Unity и проверка в
игре относятся к интеграции. Движения проверены в Blender без игровой анимации.