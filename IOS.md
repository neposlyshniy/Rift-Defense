# Rift Defense 0.5.1 — iOS и повторная бесплатная сборка

Unity 6000.3.17f1, AR Foundation / ARKit / ARCore 6.5.0. Основной проект: `C:\Users\andre\Documents\Unity\Rift Defense`. iOS Build Support установлен. Новых Unity-пакетов нет.

## Настройки и AR

Версия 0.5.1 / build 6; `com.riftdefense.game`; iPhone, минимум iOS 15, Metal, ARM64, IL2CPP Release. Обе горизонтальные ориентации, `Screen.safeArea`, 60 FPS на всех качествах, VSync=0, ARSession.matchFrameRateRequested=false. Частота нативной камеры не меняется. ARKit world tracking Required, без LiDAR, face tracking, environment depth и scene reconstruction.

AR начинается после «Играть». Обязательного этапа сканирования нет: пол/стол → ядро и жесты → подтверждение. H/V обнаружение и нативные границы обновляются в фоне, включая объединение. Предпросмотр подсвечивает выбранную плоскость около объекта, а не всю комнату. Основание полностью проверяется по native polygon, высоте, наклону и Tracking. Преобразования модели не двигают native Anchor. Во время паузы и настроек редактирование ядра блокируется, но AR tracking сохраняется.

Ложная проверка `Application.HasUserAuthorization(WebCam)` для ARKit удалена. Нативный `Assets/Plugins/iOS/RiftCameraPermission.mm` читает AVFoundation status; свежие AR-кадры подтверждают работающий доступ. Pending prompt не считается отказом, реальный Denied/Restricted без свежих кадров сохраняет предупреждение. Android продолжает использовать свою CAMERA permission; iOS bridge исключён из Android и Editor. В Xcode явно линкуется AVFoundation.

«Диагностика AR» выключена по умолчанию в настройках. Включает FPS/время кадра и нативную панель провайдера; обычные предупреждения tracking/освещения не скрываются этой настройкой. `ARKitSessionSubsystem.worldMappingStatus` показывается только реальным ARKit-провайдером. Результаты XR Simulation не выдаются за iPhone.

## Подготовка следующей сборки

1. Выполнить локальные проверки, сохранить `Assets/Scenes/SampleScene.unity`. Меню должно запускаться с выключенными AR roots.
2. Unity: `Rift Defense > iOS > Validate Setup`, затем `Export Xcode Project`. Проверить `Builds/iOS/export-result.json`: Succeeded / 0 errors и правильная версия.
3. Выполнить `Tools/iOS/Archive-RiftIOSExport.ps1`. Он создаёт уникальный `RiftDefense-Xcode-<version>-<UTC timestamp>.zip` с Unix-разделителями путей и сохраняет SHA256 в `Builds/iOS/archive-result.json`.
4. Проверить GitHub Billing Overview и Budgets: хватает включённой бесплатной compute/storage квоты, billable=0, account-wide Actions paid budget=0 со статусом Usage blocked. Не повышать бюджет.
5. В существующем PRIVATE `neposlyshniy/Rift-Defense`, release `ios-build-input`, прикрепить новый ZIP как отдельный asset. Старые ZIP/IPA не удалять. Не менять видимость и не загружать Unity Library/Temp/.codex, учётные данные или Apple ID.
6. Запустить существующий workflow `Rift Defense iOS` вручную: request_id, SHA256, точное export_asset, expected_version, free_quota_confirmed=true только после проверки квоты. Workflow защищён private guard и тайм-аутом 15 минут; по push не запускается. Использует стандартный macos-15, Release, без подписи/Apple credentials; проверяет версию, ARM64, camera usage, icon и landscape.
7. Скачать artifact `RiftDefense-iOS-<request_id>`, проверить его SHA256 и выполнить `Tools/iOS/Receive-RiftIOSArtifact.ps1 -ArtifactZip <путь>`. Он проверяет внутреннюю IPA SHA256, Payload, скомпилированные ARM64 Mach-O и UnityFramework, уведомления об авторах, после чего заменяет `Builds/iOS/RiftDefense.ipa`.

`Publish-RiftIOSExport.ps1` по умолчанию только показывает подготовленные данные; удалённые действия требуют AllowRemoteChanges и FreeQuotaConfirmed и существующей авторизации Git Credential Manager. Если noninteractive credential недоступен, использовать авторизованный веб-интерфейс GitHub. Экспорт и unsigned IPA не требуют Apple ID в CI.

## Установка

Резервная 0.5.0: `Builds/iOS/RiftDefense-0.5.0-Backup.ipa` (SHA256 A8D9C0D86716117F41C6F28FDE63A497D34C1A0D289274BB650CE4CA83E48E2B). После успешной проверки 0.5.1 устаревшие локальные IPA удаляются по запросу владельца; история Git и исходники сохраняются.

Открыть новый `Builds/iOS/RiftDefense.ipa` в Sideloadly, выбрать свой iPhone и выполнить обычную подпись/установку своим аккаунтом. Подпись и установку выполняет владелец, пароли в проект/CI не передаются. Затем проверить реальный ARKit, разрешение камеры, обе ориентации, Safe Area, жесты/anchors, порталы, пять волн/босса, громкости/сворачивание и 10–15 минут FPS/нагрева в трёх качествах.

Пределы: ARKit без LiDAR не гарантирует контуры мебели и отсутствие физических препятствий внутри оценки пола. Native tracking и игровые тесты в Editor не доказывают качество на iPhone. Android C# проверяется отдельно; APK 0.5.0 этим iOS-заданием не собирается.

Историческая сборка 0.5.0 (данные до выпуска исправления): [GitHub Actions 47928655589](https://github.com/neposlyshniy/Rift-Defense/actions/runs/47928655589), SUCCESS за 3 мин 13 с. `Builds/iOS/RiftDefense.ipa`: 69 591 168 байт, SHA256 `A8D9C0D86716117F41C6F28FDE63A497D34C1A0D289274BB650CE4CA83E48E2B`. Контрольные суммы, ARM64 Mach-O и UnityFramework проверены до замены файла. Итоговые ограничения и проверки: `Builds/QA/RiftDefense-0.5.0-Report.txt`, `Builds/iOS-Service/0.5.1/ipa-verification.json`. После сборки GitHub показывает billable $0, включённый остаток $11,50 из $12; платный бюджет Actions $0 / Usage blocked. Учёт GitHub может запаздывать.


Исправление 0.5.1 / build 6: https://github.com/neposlyshniy/Rift-Defense/actions/runs/48100417089 — SUCCESS. Текущая IPA Builds/iOS/RiftDefense.ipa, 69592198 байт, SHA256 528C3F8E079218E3DCEEC783759E7070348D33D019C7208FDC5096047792BD2D. Внутренняя версия 0.5.1/6 проверена. Резервная Builds/iOS/RiftDefense-0.5.0-Backup.ipa сохранена; устаревшая 0.4.0 и дубликат 0.5.0 удалены по запросу. История Git сохранена. Отчёт: Builds/QA/RiftDefense-0.5.1-Report.txt.


Папка для установки очищена: Builds/iOS содержит только RiftDefense.ipa (актуальная 0.5.1 / build 6) и RiftDefense-0.5.0-Backup.ipa (резерв 0.5.0). Все служебные ZIP, JSON, логи и Xcode-проекты перенесены в Builds/iOS-Service/0.5.1. Они не нужны для установки. Для следующей версии workflow сохраняется: новый Xcode export и архив создаются штатными инструментами, а после получения проверенной IPA служебные результаты снова убираются из папки установки. Если нужно повторно использовать сохранённый экспорт именно 0.5.1, его путь находится в служебной папке; нельзя считать старые пути в архивных JSON актуальными без переноса/обновления метаданных.
