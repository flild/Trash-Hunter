# B-010 — экспорт Blender → Unity

Дата: 01.12.2026  
Корень проекта: `F:\UnityProjects\Trash-Hunter`  
Ветка: `main`

## Результат

Подготовлен повторяемый экспортный пайплайн без создания первой модели.
Инструмент: `F:\UnityProjects\Trash-Hunter\AgentScripts\Blender\export_asset.py`.

Для `Radio` результатом будут:

```text
Assets/TrashHunter/Content/Models/Items/Radio/Source/Radio.blend
Assets/TrashHunter/Content/Models/Items/Radio/Export/Radio.fbx
Assets/TrashHunter/Content/Models/Items/Radio/Materials/Radio.materials.json
Assets/TrashHunter/Content/Models/Items/Radio/Textures/<использованные изображения>
```

Скрипт экспортирует видимые меши текущей сцены или коллекции, копирует внешние
изображения текстур, переводит ссылки на относительные проектные пути и записывает
список Blender-материалов. Unity `.mat` намеренно остаётся задачей будущих U-*.

## Проверки и ограничения

- Корень проверяется как точный абсолютный путь `F:\UnityProjects\Trash-Hunter`.
- Идентификатор ограничен буквами, цифрами, `_` и `-`, с буквы.
- Вычисленный выход проверяется на нахождение внутри корня проекта.
- Скрипт не создаёт меши; пустая сцена даёт ожидаемую ошибку.
- `git diff --check` прошёл; до изменений `main...origin/main`, дерево чистое.
- Новая ветка `Content/Models` не создавалась, тестовые ассеты не создавались.
- `blender`/`blender.exe` не найден в PATH: фактический Blender-запуск, сохранение
  `.blend`, FBX-экспорт и импорт в Unity не проверялись.
- Unity Editor, Unity-код, сцены, префабы и Unity-эстафета не изменялись.

Повторный запуск:

```powershell
Set-Location 'F:\UnityProjects\Trash-Hunter'
blender --background --python AgentScripts/Blender/export_asset.py -- --asset-id Radio --project-root 'F:\UnityProjects\Trash-Hunter'
```

Только проверка конфигурации: добавить `--validate-only`.