# STL Finder — STL Gallery 2.2

CNC TECH LLC Armenia • Windows Forms • C#

Просмотр STL-моделей с сортировкой по размеру файла, дате создания или изменения.

## Быстрый старт

В Windows откройте папку с моделями кнопкой «Открыть папку». Введите часть имени в поле «Поиск». Щелчок по миниатюре выделяет файл в Проводнике.

Для поиска одинаковых моделей нажмите «Найти дубликаты». Проверьте выбранные копии перед переносом. Корзина галереи находится в исходной папке или на выбранном диске. Перед массовым переименованием и переносом сохраните резервную копию.

## English

A Windows desktop browser for STL models with thumbnail previews, search, duplicate detection and batch renaming. The interface is in Russian. Choose **Открыть папку** to select a folder. Click a thumbnail to locate the file in Explorer. Back up your models before bulk operations.

Build with Visual Studio 2022 and the .NET Framework 4.8 Developer Pack. Open STLGallery.csproj and press F5.

[MIT License](LICENSE) · © 2026 CNC TECH LLC Armenia

## Сборка в Windows

Установите Visual Studio 2022 с компонентами для разработки классических приложений .NET и пакетом разработчика .NET Framework 4.8. Откройте STLGallery.csproj и нажмите F5 для отладки.

Для сборки из Developer PowerShell выполните `msbuild STLGallery.csproj /restore /p:Configuration=Release`. Результат — `bin/Release/net48/STLGallery22.exe`.

## Проверка изменений

На копиях моделей проверьте просмотр, сортировку в обоих направлениях и удаление выбранной модели. Проверьте, что соседние файлы сохранились.

Исходный код версии 2.2 и атрибуты сборки находятся в STLGallery22.cs. Значок приложения — CNC.ico. Готовые EXE распространяйте отдельно через GitHub Releases.
