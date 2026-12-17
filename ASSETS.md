# Rift Defense — происхождение ассетов

Проверено 30 ноября 2026. Платные ассеты и дополнительные runtime-пакеты не использованы. Исходная геометрия импортирована в обычные Unity Mesh/Prefab редакторным конвертером GLB; загрузчика GLB в APK нет. Материалы переработаны под единую голубую/бирюзовую и тёмную/красную палитру. Наличие ассета в зеркале не использовалось как единственное доказательство лицензии: проверены официальные страницы Kenney и имеющийся исходный текст лицензии.

## Kenney Space Kit

- Автор: **Kenney**.
- Оригинал: https://kenney.nl/assets/space-kit
- Лицензия: **Creative Commons Zero / CC0 1.0**, https://creativecommons.org/publicdomain/zero/1.0/ . Обязательное указание авторства не требуется.
- Доступные зеркала исходных моделей: https://github.com/chandlercv/simpit-game/tree/main/assets/cc0/kenney-space-kit и https://github.com/npmiaman/game-forge/tree/main/assets/models/space-kit . В проект не импортирован код этих игр.
- Исходный текст лицензии: `Assets/RiftDefense/ThirdParty/Kenney/SpaceKit-LICENSE.txt` (сохранён из первого зеркала).

| Исходная модель | Использование |
|---|---|
| `barrel.glb` | Металлические блоки собственного энергетического ядра |
| `craft_speederA.glb` | Летающий разведчик |
| `craft_speederB.glb` | Летающий штурмовик |
| `craft_miner.glb` | Тяжёлый робот |
| `craft_cargoB.glb` | Корпус финального босса с дополнительными боевыми модулями |
| `turret_single.glb` | Пулемётная турель и дополнительные модули тяжёлых роботов |
| `satelliteDish.glb` | Фокусирующая головка лазерной турели |
| `turret_double.glb` | Ракетная турель с дополнительными пусковыми элементами |

## Kenney Blaster Kit

- Автор: **Kenney**.
- Оригинал: https://kenney.nl/assets/blaster-kit
- Лицензия: **CC0 1.0**. Обязательное указание авторства не требуется.
- Зеркало: https://github.com/npmiaman/game-forge/tree/main/assets/models/blaster-kit
- Использован `blaster-e.glb`: бластер игрока от первого лица, с собственной энергетической ячейкой и анимацией отдачи.

## Kenney Sci-fi Sounds

- Автор: **Kenney**.
- Оригинал: https://kenney.nl/assets/sci-fi-sounds
- Лицензия: **CC0 1.0**. Обязательное указание авторства не требуется.
- Зеркало: https://github.com/npmiaman/game-forge/tree/main/assets/sounds/sci-fi-sounds

| Файл | Назначение |
|---|---|
| `lasersmall_000.ogg` | Выстрел бластера |
| `laserretro_000.ogg` | Пулемётная турель |
| `laserlarge_000.ogg` | Лазерная турель, энергетические атаки роботов |
| `dooropen_000.ogg` | Пуск ракеты, улучшение турели |
| `doorclose_000.ogg` | Перезарядка, закрытие портала |
| `enginecircular_000.ogg` | Тихий цикл работы ядра |
| `forcefield_000.ogg` | Открытие портала, установка и ремонт турели |
| `impactmetal_000.ogg` | Попадание, получение урона ядром |
| `explosioncrunch_000.ogg` | Взрыв ракеты, уничтожение объектов |

Звуки переиспользованы и адаптированы по громкости/пространственности; уникальные студийные записи для каждого действия не создавались. Для мировых событий используются отдельные пространственные AudioSource, фиксированные в координатах комнаты. Число одновременно играющих голосов ограничено.

## Liberation Sans / унаследованный шрифт интерфейса

- Исходный файл: `Assets/TextMesh Pro/Fonts/LiberationSans.ttf` из уже установленного TMP Essential Resources.
- Правообладатели согласно комплектному тексту: Google Corporation (2010), Red Hat, Inc. (2012); зарезервированные имена перечислены в лицензии.
- Проект шрифта: https://github.com/liberationfonts/liberation-fonts
- Лицензия: **SIL Open Font License 1.1**. Полный текст сохранён в `Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt`.
- Использование: существующий `RiftCyrillicSDF.asset` и интерфейс игры. Сохраняются уведомления и лицензия; пользовательский кредит в игровом интерфейсе не требуется.

## Собственные элементы Rift Defense

Созданы для этого проекта: композиция ядра и его магнитных колец, силовые элементы и модули моделей, геометрия порталов, анимированный shader мембраны, эффекты лучей/попаданий/разрушения, сетка технического меню и интерфейс. Внешних текстур для этих элементов нет.

Музыка меню `Menu ambient.wav`, музыка игры `Defense pulse.wav`, короткие сигналы `Interface`, `Wave start`, `Wave complete`, `Victory`, `Defeat` синтезированы собственным редакторным генератором. Это простые оригинальные электронные петли и сигналы, а не сторонние музыкальные треки. Чужие мелодии/записи для них не использовались.

Все необходимые выбранные ассеты включены в проект. Ручное скачивание для запуска и сборки не требуется. Прямые старые ZIP-ссылки Kenney перенаправляли на страницу набора, а официальный механизм загрузки не предоставил архив автоматическому клиенту; поэтому использованы открытые зеркала с указанным происхождением.


## Обновление 0.5.0 — 7 декабря 2026

Rift Defense 0.5.0 — third-party audio

Menu: Out There — yd, CC0 1.0
https://opengameart.org/content/space-music-out-there
https://opengameart.org/sites/default/files/OutThere_0.ogg

Preparation: Space / Scifi Ambient — Ted Kerr (Wolfgang_), CC BY 3.0
https://opengameart.org/content/space-scifi-ambient
https://opengameart.org/sites/default/files/scifiambient.wav
https://creativecommons.org/licenses/by/3.0/
Used with attribution. Imported with Vorbis compression and mixed/crossfaded for the game; composition unchanged.

Combat: Space Battle — MintoDog, CC0 1.0
https://opengameart.org/content/space-battle
https://opengameart.org/sites/default/files/space_battle_bpm130_0.ogg

Boss: Boss Battle — Alex McCulloch (Pro Sensory), CC0 1.0
https://opengameart.org/content/boss-battle-3
https://opengameart.org/sites/default/files/Boss%20Space%20Battle.wav

Interface Sounds — Kenney.nl, CC0 1.0
https://kenney.nl/assets/interface-sounds
https://opengameart.org/content/interface-sounds
https://opengameart.org/sites/default/files/kenney_interfaceSounds.zip

Sci-fi Sounds — Kenney.nl, CC0 1.0
https://kenney.nl/assets/sci-fi-sounds
https://opengameart.org/content/sci-fi-sounds
https://opengameart.org/sites/default/files/sci-fi_sounds.zip

CC0: https://creativecommons.org/publicdomain/zero/1.0/
Selected files and mappings are documented in ASSETS.md and RiftAudio050.cs.
No generated melodies are referenced by the 0.5.0 catalog.

Иконка и оформление меню созданы imagegen по оригинальному описанию Rift Defense. Исходная генерация: Assets/RiftDefense/Game/Art/Source/RiftDefense-Icon-Source.png. Непрозрачный RGB PNG 1024×1024: Assets/RiftDefense/Game/Art/RiftDefenseIcon.png; нативная текстура для всех слотов платформ: RiftDefenseIcon.asset. Геометрия UI, иконки управления, формы разлома и шейдеры написаны для проекта. Скругление углов не запечено.

Маршрутизация эффектов: laserSmall_002 → бластер; laserRetro_002 → пулемёт; laserLarge_003 → лазер; lowFrequency_explosion_001 → ракета; doorClose_001 → перезарядка; impactMetal_002 → попадание/урон ядра; explosionCrunch_003 → уничтожение; forceField_002 → открытие портала; doorOpen_002 → закрытие портала; spaceEngineLow_002 → фон ядра. UI: click_003; строительство: maximize_004; улучшение: confirmation_002; ремонт: drop_004; волны: open_002/close_002; победа: confirmation_004; поражение: error_003.

Старые синтезированные WAV больше не используются каталогом игры, генератор удалён из редакторного сборщика. Музыка импортируется потоково (Vorbis, 44,1 кГц, stereo), короткие эффекты — mono 22,05 кГц. Все выбранные файлы и NOTICE находятся в Game/Audio050; уведомление об авторах также включено в StreamingAssets и экран настроек.

Финальное сведение 0.5.0: уровни фаз музыки выровнены по измеренным PCM-выборкам, переходы и циклы используют затухание 1,5 с. Master оставляет запас -9 dB, сумма амплитуд пространственных эффектов автоматически ограничивается до 0,9 с плавным восстановлением. Это не меняет FPS и параметры AR-камеры.

## Интерфейс 0.6.0

Угловые рамки, круглые боевые кнопки, энергетическая сетка фона и пиктограммы нарисованы собственным кодом Unity UI (RiftFrameGraphic, RiftBackdropGraphic, RiftGlyph). Изображения в Game/Art/UI060 — редакторные снимки существующих prefab турелей и противников этого проекта, включая перечисленные выше модели Kenney CC0. Игровые модели и их материалы не заменялись. Чужие логотипы и изображения игровых интерфейсов в сборку не добавлялись; внешние пакеты, шрифты, музыка и платные ресурсы не добавлены.
