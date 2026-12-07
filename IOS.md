# Rift Defense 0.4.0 — iOS / iPhone 15 Plus

Проверено 7 декабря 2026. Проект: `C:\Users\andre\Documents\Unity\Rift Defense`, Unity 6000.3.17f1. Terra Drive не изменялся.

## Текущее состояние

- iOS Build Support уже установлен. Дополнительная установка модулей не потребовалась.
- AR Foundation, ARCore и ARKit 6.5.0 уже присутствовали. Новых Unity-пакетов не установлено.
- iOS C# компиляция и локальный экспорт **Xcode-проекта выполнены успешно**, ошибок экспорта 0.
- Экспорт: `Builds/iOS/Xcode/Unity-iPhone.xcodeproj`.
- Архив входных данных облачной сборки: `Builds/iOS/RiftDefense-Xcode.zip`. Контрольная сумма и размер записываются в `Builds/iOS/archive-result.json`.
- Готовый compiled unsigned IPA: `Builds/iOS/RiftDefense.ipa`, 48 916 762 байт (46.65 MiB). SHA-256 `AC247FFF66ED0A32EAD6712DBBE03AB3D5EC7E3F947D15694EC0F1C72277D705`. Нативная сборка macOS/Xcode и все этапы workflow завершились успешно.
- Новые репозитории не создавались. После разрешения владельца workflow сохранён через GitHub API в существующем приватном neposlyshniy/Rift-Defense (commit 0581db739282f15290cf70c6066b0ad1ebe27fb1), экспорт загружен в private release ios-build-input и запущен manual Actions run 47851727800. Платежей и платных подписок нет.

Разрешение владельца на приватную облачную сборку получено. Видимость репозитория не менялась. Входной Xcode-архив содержит сгенерированный C++ и игровые данные; материалы доступны только внутри существующего приватного репозитория. Workflow запускается только вручную.

## Настройки iOS

- Bundle ID `com.riftdefense.game`, версия 0.4.0 / build 4.
- iPhone, ARM64, IL2CPP Release, Metal; минимум iOS 15.0.
- ARKit Required, автоматическая инициализация загрузчика включена, world tracking PositionAndRotation, задняя камера.
- Настоящее обнаружение Horizontal + Vertical. Face tracking, scene reconstruction, environment depth и обязательный LiDAR не добавлены. iPhone 15 Plus работает через обычное визуально-инерциальное world tracking.
- Русский `NSCameraUsageDescription`, обе landscape-ориентации, full-screen. Unity UI учитывает `Screen.safeArea` на каждом изменении размера/поворота, включая область Dynamic Island и home indicator.
- Автоматическая подпись выключена; Apple ID, Team ID и сертификаты в проект/CI не включаются. Кнопка выхода скрывается на iPhone, где завершением приложения управляет iOS. На Android остаётся прежнее поведение.
- Android ARCore loader, application ID, OpenGLES3, ARM64 и разрешения сохранены отдельно от iOS.

## Изменения AR

Исходная AR-система сохранена. Размещение по PlaneWithinPolygon, полное основание с отступом, проверка пересечений, асинхронные native anchors, жесты над дочерней моделью, фоновые обновления и остановка боя при потере tracking не заменялись.

Исправлена связь между логикой и визуализацией: `IsTrackedSurface` теперь проверяет актуальные native tracking/polygon, без зависимости от кэша renderer. Кэш пригодной площади хранит геометрию, а состояние tracking проверяется отдельно при каждом запросе. Счётчики и сетки могут показывать реальные Limited-плоскости; для размещения по-прежнему требуется Tracking и подходящее основание. None/subsumed/невалидные polygons исключаются. Это не создаёт вымышленных поверхностей и не ослабляет границы.

Недостаток освещения/ориентиров, excessive motion и relocalization берутся из AR Foundation `ARSession.notTrackingReason`, предоставленного текущим провайдером. Android ARCore API на iOS не вызываются. ARKit не обязан предоставлять все причины ARCore; отсутствующие данные не выдумываются. Отказ камеры на iOS определяется через реальное разрешение WebCam; Android использует своё разрешение CAMERA. Сообщения Unsupported/установка разделены по платформам. Просмотр текущей конфигурации камеры работает и на iOS без принудительного переключения её частоты/разрешения.

## Диагностика первого запуска

Кнопка **«Данные AR»** открывает закрываемую панель:

- ID настоящего plane subsystem; состояние сессии и native причина;
- requested/current detection mode и running/enabled managers;
- сырое число trackables, H/V, Tracking/Limited/None, объединённые и невалидные polygons;
- количество пригодных поверхностей под ядро и реально включённых сеток;
- работа camera subsystem, поступление и возраст camera frames;
- фактический FPS/пик кадра, текущий graphics API/качество, разрешение и Safe Area;
- память, учитываемая Unity, и managed heap — **не полная память процесса iOS**;
- `ARKitSessionSubsystem.worldMappingStatus` только при реально активном ARKit. Это статус карты, не LiDAR и не гарантия точности поверхности.

Обновление данных не чаще 2 Hz, короткая запись в лог во время сканирования раз в 10 секунд. После меню/сворачивания native AR не сбрасывается ради телеметрии. Закрытая панель не занимает экран, FPS-счётчик сохранён.

Если Xiaomi 17T не обнаруживает поверхности, отличать случаи по панели:

1. `От провайдера: 0`: приложение не получает плоскости; проверять permission, SessionTracking, current detection mode, работающий subsystem и Google Play Services for AR.
2. Trackables есть, но Limited/None: плоскости наблюдались, полного tracking пока нет.
3. Tracking есть, но `без polygon` или `под ядро: 0`: посмотреть границы и размер свободной площадки. Это не отсутствие обнаружения.
4. Валидные плоскости есть, но сеток 0: после подтверждения ядра это штатно; во время сканирования проверить состояние визуализации и материалы.

Xiaomi 17T указан в официальном списке ARCore: https://developers.google.com/ar/devices/ . Причину конкретного физического сбоя без device log установить нельзя; исправление на этом телефоне не заявлено проверенным.

## Производительность

Сохранены три существующих уровня качества: Render Scale 0.85/0.95/1.0, MSAA 1/2/4, прежние настройки света/теней. Дополнительного снижения графики для iPhone не введено. На всех уровнях targetFrameRate=60, VSync=0, ARSession.matchFrameRateRequested=false. Автоматического 30 FPS ограничения по модели нет.

Сохранены ARBackgroundRendererFeature, отключённые HDR/postprocessing/ненужные depth/opaque textures и light estimation, object pools, ограничение снарядов/эффектов и редкие поиски целей/UI-обновления. Экспорт и облачная native-компиляция используют Release; Development Build/автоподключение Profiler не включены. Изображение камеры используется через ARKit/AR Foundation без чтения CPU camera textures в каждом кадре.

Доступный KitWright snapshot в Windows Editor показал CPU frame 16.02 ms / GPU frame 3.30 ms в одном из спокойных кадров. Другой snapshot во время команд/перезапуска показал CPU 648.20 ms и недоступный GPU: Editor и команды MCP вносят большие паузы. Метрики памяти также включают Editor, симулятор, Roslyn и пакетные инструменты. **Эти результаты не являются измерением A16, бюджета приложения iOS, нагрева или устойчивых 60 FPS.** До физического прогона оптимизацию энергопотребления/терморежима нельзя считать доказанной.

## Проверки

- C# с активными Android и iOS target: успешная компиляция после правок; платформенные API ограждены директивами.
- 24 проверки диагностической политики, 11 геометрических и 3 проверки пригодной площади — пройдены.
- iOS-target XR Simulation: запустилось меню, затем SessionTracking/SimulationLoader; обнаружены горизонтальные и вертикальные native плоскости, сетки не выходили за их polygon.
- Ядро размещено native raycast/anchor API; поворот 25° и масштаб 1.05 не изменили transform самого anchor. После подтверждения сетки скрыты, plane subsystem продолжал работать.
- Турель установлена на настоящую плоскость симулятора, списано 90 энергии; начальная отвергнутая тестовая точка у границы не учитывается как успех.
- Повторный полный игровой цикл: пять волн, 76 kills, босс и его вторая фаза, 224 shots / 182 hits, ядро 552/600 HP, одна турель уровня 3, 2 ремонта и 2 улучшения; pool создал 18 переиспользуемых экземпляров. Здоровье и баланс не подменялись. Тестовый driver двигал SimulationCamera и вызывал обычные команды игры.
- Возврат из победы в меню и чистая новая сессия; контролируемое поражение через обычный Damage API и повторный запуск — пройдены.
- Обработчик OnApplicationPause перевёл игру в паузу; отключение ARSession заблокировало бой; после включения восстановились SessionTracking и возможность продолжить. Это проверка обработчиков/симуляции, не реального lifecycle iOS.
- 18 проверок UI при 2796×1290 и synthetic Safe Area 2442×1227 / 2442×1164: без overflow/выхода за проверяемые границы. Реальный Dynamic Island проверяется на телефоне.
- Все три качества сохранялись, target 60/VSync0 сохранялись; назначенные audio clips и единственный AudioListener проверены, музыка играла по состоянию AudioSource. Акустическое качество физически не оценивалось.
- Ошибок назначенных игровых материалов/шейдеров в редакторе нет. Нативная компиляция Xcode 16.4 завершена успешно; реальная работа Metal/ARKit на iPhone ещё не проверена.
- Xcode export: Succeeded, 0 ошибок, 2 предупреждения об отсутствующем xcrun для baking XRReferenceImageLibrary. Игра не использует image tracking; plane/anchor подсистемы не заменяют его и от такого baking не зависят. Пробные XR image libraries находятся в установленных пакетах. При нативной сборке проверять её отдельный лог.
- При первом переимпорте встречались предупреждения URP TraceVirtualOffset о снижении точности в d3d11 и XR Management package-list timeout. Это сообщения Windows Editor/пакетов, не подтверждённые ошибки iOS runtime.
- В финальной Editor-консоли также есть предупреждение об изменённом immutable package asset `Packages/com.unity.xr.arfoundation/Assets/Materials/SimulationLitGray.mat` после XR Simulation. PackageCache вручную не редактировался; это материал симулятора. В отчёте самого Xcode export остаются два предупреждения xcrun. Финальная консоль сохранена в `Builds/iOS/editor-console.json`, ошибок/Exception в ней нет.

## MacLess Builder — аудит и выбранный путь

Источник: https://github.com/ImHorROr/MacLessBuilder , просмотренный commit `9c8a6fe2c1c8bc8fd087cd3ce0cb59119125992c`, MIT. Проверены PipelineRunner, GitHubClient/Auth/CredentialStore, WorkflowInstaller, UsageEstimator, обе части окна, template workflow, SideloadHelper и Rust main/Cargo.toml.

Он экспортирует Xcode-проект из Windows, загружает ZIP в GitHub release, создаёт/использует приватный репозиторий, записывает workflow через Contents API и запускает macos-15. Затем получает unsigned IPA. Это технически соответствует Unity 6.3, но всё равно требует настоящего Xcode в облаке. В исходном template выбрана Debug-конфигурация; подготовленный здесь workflow использует Release.

Прямой сторонней backend-передачи проекта в просмотренном build-коде не обнаружено; экспорт передаётся GitHub. Доступ `repo workflow` широк, используется Git Credential Manager/Windows Credential Manager. Install-helper отдельно обращается к Apple и удалённому anisette provider; пароль передаётся через stdin. Приложенный EXE и транзитивные зависимости полностью не аттестованы, соответствие EXE исходникам не доказано. Поэтому пакет/helper не устанавливались и не запускались: существующего Sideloadly достаточно. Статический просмотр выбранных файлов не является гарантией безопасности всего проекта.

## Подготовленный облачный процесс

Файлы уже локально подготовлены:

- `.github/workflows/rift-ios-build.yml`: только manual workflow_dispatch, только private repo, macos-15, timeout 30 минут, contents:read; upload-artifact закреплён на SHA `ea165f8d65b6e75b540449e92b4886f43607fa02`.
- `Tools/iOS/Archive-RiftIOSExport.ps1`: архивирует только Xcode export, сохраняет Unix-style пути и пустые каталоги, выдаёт SHA-256.
- `Tools/iOS/Publish-RiftIOSExport.ps1`: без специальных флагов только проверяет локальный архив. С обоими `-AllowRemoteChanges -FreeQuotaConfirmed` может записать workflow в существующий private repo, создать private input release, заменить только собственный ZIP и запустить job. Не создаёт repo и не выполняет Git Push; создание workflow через API всё же создаёт remote commit и требует разрешения.
- `Tools/iOS/Verify-RiftIPA.py`: проверяет Payload, настоящий ARM64 Mach-O, UnityFramework, Bundle ID, camera description, ARKit capability и обе landscape-ориентации. Архив Xcode с расширением .ipa такую проверку не пройдёт.

Job скачивает только выбранный приватный release asset, сверяет SHA-256, запускает xcodebuild Release для iphoneos без credentials/signing, упаковывает ровно одну `.app` в Payload и выдаёт артефакт `RiftDefense-iOS-<request_id>` на один день. После скачивания извлечь `RiftDefense.ipa` в `Builds/iOS/` и выполнить `python Tools/iOS/Verify-RiftIPA.py Builds/iOS/RiftDefense.ipa`.

В приватных репозиториях GitHub Actions ограничен квотой аккаунта и может тарифицироваться после её исчерпания. Автоматический запуск без подтверждённого бесплатного остатка и блокировки платного перерасхода не выполняется. Проверить owner billing/Actions usage и spending budget; если бесплатно недоступно — остановиться, не подключать оплату и не делать проект публичным.

## Установка и физическая проверка

После получения compiled IPA подключить разблокированный iPhone к Sideloadly, выбрать устройство, перетащить `RiftDefense.ipa` и подписать своим Apple ID локально. При необходимости самостоятельно включить Developer Mode и доверие разработчику на iPhone. Пароль/2FA не передавать агенту. Использовать обычную подпись без tweak/dylib injection и без обхода min iOS/ARKit capability.

Разрешить камеру в приложении. В «Данные AR» должен быть ARKit provider, Metal, SessionTracking, camera frames и реальные trackables. Медленно пройти с параллаксом возле пола/стола/стен, проверить сетки и края, ядро/турели/gestures/anchors, порталы, пять волн и результат. В обоих landscape проверить Dynamic Island и нижний жест; затем сворачивание/возврат, denied permission, loss/relocalization, звук, 15–20 минут игры на трёх качествах. Записать FPS/пики, нагрев и изменение плавности после прогрева.

Первичные источники: [Unity iOS setup](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/iphone/getting-started/ios-environment-setup), [Apple plane tracking](https://developer.apple.com/documentation/arkit/tracking-and-visualizing-planes), [GitHub Actions billing](https://docs.github.com/en/billing/concepts/product-billing/github-actions), [Sideloadly](https://sideloadly.io/).


## Проверка бесплатной квоты перед первым запуском

7 декабря 2026 после входа владельца в GitHub Billing UI подтверждены GitHub Free, compute: 0 USD из 12 USD included, storage: 0 GB из 0.5 GB. На странице Budgets для Actions: account-wide бюджет 0 USD, status Usage blocked. Ограничения не повышались, настройки оплаты не изменялись. Это блокирует платный перерасход; доступная included quota используется workflow. Сборка: https://github.com/neposlyshniy/Rift-Defense/actions/runs/47851727800 .


## Итог нативной сборки и проверка IPA

GitHub Actions run [47851727800](https://github.com/neposlyshniy/Rift-Defense/actions/runs/47851727800), macos-15, Xcode 16.4 (16F6), ARM64 Release: **BUILD SUCCEEDED**. Этапы проверки и упаковки завершились успешно. Архив артефакта GitHub SHA-256 `7e58c6ce107384933ff3461944bd04504297bb2be8b8e4fb7e63a802c1d3e8ad` совпал при загрузке. Контрольная сумма вложенного IPA совпала с рассчитанной на macOS. На Windows подтверждены Payload с одним приложением, настоящий ARM64 Mach-O executable, UnityFramework и включённые ThirdPartyNotices. Проверки bundle ID, разрешения камеры и landscape выполнены в job до упаковки. Отчёт: `Builds/iOS/ipa-verification.json`. Приложение не подписывалось и не устанавливалось на iPhone.

В native xcodebuild.log 23 warning-строки: устаревшие API/одна неиспользуемая переменная в Unity/ARKit bridge, отсутствующие исходные PCH/PCM пути производителя при обработке debug symbols статической ARKit-библиотеки, предупреждения повторного запуска build scripts и отсутствующая 1024×1024 App Store icon. Ошибок компиляции/линковки нет. Это тестовый Sideloadly IPA, не App Store archive; перед будущей публикацией потребуется иконка и отдельная подготовка distribution. Пакеты/engine code ради подавления этих предупреждений не редактировались. Журнал сохранён в `Builds/iOS/xcodebuild.log`.

После сборки Billing UI показал consumed usage $0.25 и included discounts $0.25, **Total billable usage $0**. Из бесплатных $12 осталось $11.75. Бюджет платных Actions остаётся $0, лимиты не повышались, способ оплаты не добавлялся.

## Следующая версия без повторной настройки

1. Открыть Rift Defense, выбрать iOS, сохранить сцену. Меню **Rift Defense → iOS → Validate Setup → Export Xcode Project**.
2. Выполнить локальный `Tools/iOS/Archive-RiftIOSExport.ps1`. Он создаст `Builds/iOS/RiftDefense-Xcode.zip` и выведет новую SHA-256.
3. Проверить включённую квоту Actions и сохранённый нулевой платный бюджет. Репозиторий оставить приватным.
4. Обновить только входной ZIP в существующем private release `ios-build-input`. Затем открыть **Actions → Rift Defense iOS → Run workflow**, выбрать main, указать новый request_id и SHA-256 нового архива. Создавать repo или настраивать Xcode заново не нужно.
5. После зелёного результата скачать artifact `RiftDefense-iOS-<request_id>`. Для проверки/извлечения на Windows без Python запустить `Tools/iOS/Receive-RiftIOSArtifact.ps1 -ArtifactZip <полный путь к скачанному ZIP>`. Он перезапишет постоянный `Builds/iOS/RiftDefense.ipa` только после проверки cloud checksum и проверит compiled ARM64 executable/UnityFramework.

`Publish-RiftIOSExport.ps1` остаётся дополнительным вариантом автоматизации через уже авторизованный Git Credential Manager. На текущем компьютере noninteractive Git credential не найден, поэтому первый запуск сделан через авторизованный браузер и GitHub-коннектор. Для обычного повторного запуска через веб-интерфейс новый токен/OAuth app не требуется. Артефакт на GitHub хранится один день, локальный IPA не зависит от этого срока.
