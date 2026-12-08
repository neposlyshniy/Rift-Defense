# Rift Defense 0.5.2 — iOS и повторная бесплатная сборка

Основной проект: `C:\Users\andre\Documents\Unity\Rift Defense`. Unity 6000.3.17f1; AR Foundation / ARKit / ARCore 6.5.0. Новых пакетов нет.

Версия 0.5.2 / build 7, `com.riftdefense.game`, iOS 15+, Metal, ARM64, IL2CPP Release. Обе горизонтальные ориентации, Safe Area, target 60 FPS на всех качествах, VSync=0, ARSession.matchFrameRateRequested=false. Камера/ARKit и разрешения не менялись. iPhone 15 Plus не требует LiDAR.

## Повторная сборка

1. Выполнить локальные проверки и сохранить SampleScene. Экспортировать через `Rift Defense > iOS > Export Xcode Project`; проверить `Builds/iOS/export-result.json` (Succeeded, правильная версия, 0 errors).
2. `Tools/iOS/Archive-RiftIOSExport.ps1` создаёт уникальный Xcode ZIP и SHA256. Это входные файлы сборки, не устанавливаемая игра.
3. До каждого запуска проверить GitHub Billing Overview и Budgets: хватает бесплатного compute/storage, billable=0, платный Actions budget=0 / Usage blocked. Не повышать бюджет.
4. Загрузить ZIP отдельным asset существующего PRIVATE release `ios-build-input` в `neposlyshniy/Rift-Defense`. Предыдущие входные файлы сохранить. Library/Temp/.codex и учётные данные не загружать.
5. В существующем workflow `Rift Defense iOS` указать request_id, sha256, export_asset, expected_version=0.5.2 и free_quota_confirmed=true только после проверки. Workflow только ручной, private guard, стандартный macos-15, тайм-аут 15 минут; unsigned Release без Apple ID.
6. Скачать artifact; сверить SHA256 внешнего ZIP и выполнить `Tools/iOS/Receive-RiftIOSArtifact.ps1 -ArtifactZip <путь>`. Проверить внутреннюю версию/build, checksum IPA и ARM64 Mach-O/UnityFramework.
7. После успешной проверки оставить в `Builds/iOS` только текущий `RiftDefense.ipa` и явно запрошенный предыдущий `RiftDefense-0.5.1-Backup.ipa`. Старую резервную 0.5.0 удалить только после успешной 0.5.2. ZIP/Xcode/log/JSON переместить в `Builds/iOS-Service/0.5.2`; исходники и Git не удалять.

## Установка

В Sideloadly открыть только `Builds/iOS/RiftDefense.ipa`, выбрать свой iPhone и выполнить обычную подпись/установку. Пароли в проект/CI не передаются. Резервная 0.5.1 нужна лишь для отката.

## Проверки и ограничения

Отчёт 0.5.2: `Builds/QA/RiftDefense-0.5.2-Report.txt`; свидетельства: `Builds/QA/052-Evidence`; служебные данные сборки: `Builds/iOS-Service/0.5.2`.
Локальные native XR Simulation/игровые прогоны и отдельная C# компиляция Android/iOS не заменяют реальный iPhone. Баланс проверяется автоматическим контроллером с ограниченными окнами прицеливания, без изменения здоровья/денег. Удобство управления, стабильные FPS, нагрев и качество ARKit проверяются на устройстве. Стены/LiDAR для порталов не требуются; виртуальные границы не доказывают отсутствие реальной мебели.
Исторический отчёт 0.5.1: `Builds/QA/RiftDefense-0.5.1-Report.txt`, данные её сборки: `Builds/iOS-Service/0.5.1`. История исходного кода сохраняется.
