# DrownedTalcum: прототип в Unity

Unity 6000.3.0b4, рендер URP.

1. Unity Hub: `Add → Add project from disk`, выбрать эту папку `DrownedTalcum`.
2. Дождаться импорта. Тестовая комната соберётся сама. Если нет: меню `Тальк → Собрать тестовую комнату`.
3. Play.

WASD ходьба, Shift бег, Ctrl присед, Space прыжок, ЛКМ огонь, ПКМ прицел, R перезарядка, E взять, F1 админ-меню.

- `Assets/_Talc/Runtime`: код игры.
- `Assets/_Talc/Runtime/DynamicFps`: процедурная анимация рук `MotionController`.
- `Assets/_Talc/Editor`: сборщик комнаты.
- `Assets/_Talc/Models`, `Textures`: руки, предметы, PBR-текстуры. Авторы: `Assets/_Talc/CREDITS.md`.
- `Assets/_Talc/Local`: пистолет X13, в git не попадает.
- `Assets/_Talc/Generated`: префабы и сцена, появляются после сборки. Пересборка их перезаписывает.
