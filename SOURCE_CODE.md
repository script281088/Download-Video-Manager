# Исходный код Download Video Manager 1.4.3 и поставляемых утилит

Здесь перечислены версии из исходного установщика Windows x64. Обновления из настроек могут заменить их другими сборками. Контрольные суммы внизу относятся к извлечённым EXE.

## Download Video Manager

- [Страница выпуска и ссылка на исходники](https://github.com/script281088/Download-Video-Manager/releases/tag/v1.4.3) · [Сборка и тестирование](BUILD.md) · [MIT](LICENSE).
- Для сборки интерфейса и упаковки готовых утилит используйте Windows x64, .NET Framework 4.8 и PowerShell. Поместите оригинальный проверенный установщик 1.3.2 в корень рабочей копии. Выполните `.\ExtractPackages.ps1`, затем `.\Build.ps1`.
- Извлечение пакетов возвращает готовые утилиты. Для сборки самих утилит из исходного кода используйте материалы ниже.

## yt-dlp 2026.12.12

[Архив исходников выпуска](https://github.com/yt-dlp/yt-dlp/releases/download/2026.12.12/yt-dlp.tar.gz) · [Исходное дерево](https://github.com/yt-dlp/yt-dlp/tree/86991dfea6bcfd83eb25c29579026f60460aed13) · [Сценарии выпуска](https://github.com/yt-dlp/yt-dlp/tree/2026.12.12/.github/workflows) · [Уведомления и источники зависимостей](licenses/yt-dlp-THIRD_PARTY_LICENSES.txt)

Для самостоятельной сборки EXE запустите в корне исходного дерева yt-dlp в отдельном окружении Python x64 под Windows команды из [инструкции PyInstaller](https://github.com/yt-dlp/yt-dlp/tree/2026.12.12#standalone-pyinstaller-builds).

```powershell
python devscripts/install_deps.py --include-group pyinstaller
python devscripts/make_lazy_extractors.py
python -m bundle.pyinstaller
```

Список зависимостей и адреса проектов содержатся в уведомлениях из самого EXE. Для труднодоступных исходников зависимостей команда yt-dlp указывает в этом файле контакт maintainers@yt-dlp.org.

## FFmpeg и FFprobe

Сборка `N-130574-gcd228d5f72-20261222`, целевая платформа `win64`, вариант `gpl`, статическая компоновка.

- [Исходники FFmpeg (ZIP)](https://github.com/FFmpeg/FFmpeg/archive/cd228d5f72cef86e0a2991a0a4ec654af6308697.zip) · [Коммит FFmpeg](https://github.com/FFmpeg/FFmpeg/commit/cd228d5f72cef86e0a2991a0a4ec654af6308697)
- [Сценарии сборки (ZIP)](https://github.com/yt-dlp/FFmpeg-Builds/archive/26f41ff99b1adcc7f3050ac599bf80200d1aa27c.zip) · [Рецепты и зависимости](https://github.com/yt-dlp/FFmpeg-Builds/tree/26f41ff99b1adcc7f3050ac599bf80200d1aa27c) · [Задания CI](https://github.com/yt-dlp/FFmpeg-Builds/tree/26f41ff99b1adcc7f3050ac599bf80200d1aa27c/.github/workflows)
- [Параметры из ffmpeg -buildconf](licenses/FFmpeg-buildconf.txt) · [Архивная страница выпуска](https://github.com/yt-dlp/FFmpeg-Builds/releases/tag/autobuild-2026-12-22-20-29)

Для сборки используйте Bash и Docker в Linux. Разверните сценарии по указанному коммиту, подготовьте образы и зависимости согласно заданиям CI для `win64` и `gpl`. В [build.sh](https://github.com/yt-dlp/FFmpeg-Builds/blob/26f41ff99b1adcc7f3050ac599bf80200d1aa27c/build.sh) после клонирования FFmpeg и до конфигурации зафиксируйте исходное дерево на коммите `cd228d5f72cef86e0a2991a0a4ec654af6308697`. Запустите `./build.sh win64 gpl`. Сравните результат `ffmpeg -buildconf` с приложенной конфигурацией.

Сценарии используют изменяемые ветки и образы. Для воспроизведения исторической сборки потребуются версии зависимостей на момент выпуска. Ссылки на основные исходники и сценарии проверены. Полнота исходников всех статически включённых библиотек и побайтовая воспроизводимость сборки не подтверждены.

## Deno 2.9.10

[Исходники выпуска](https://github.com/denoland/deno/releases/download/v2.9.10/deno_src.tar.gz) · [Сборка из исходников](https://github.com/denoland/deno/blob/v2.9.10/.github/CONTRIBUTING.md#building-from-source) · [Версии зависимостей](https://github.com/denoland/deno/blob/v2.9.10/Cargo.lock) · [Лицензия](licenses/Deno-MIT.txt)

Установите инструменты Rust для версии из репозитория и инструменты сборки MSVC для x64 согласно инструкции Deno. В корне исходного дерева выполните `cargo build --release --locked --bin deno`. Для сборки V8 из исходников см. раздел о `V8_FROM_SOURCE` в инструкции Deno.

## Контрольные суммы SHA-256

| Файл | SHA-256 |
| --- | --- |
| yt-dlp.exe | `4ECF269CF8D492DF9A1E5C8B52658A2B531BB18CB7739045229707FA3D8C76B6` |
| ffmpeg.exe | `E596FC8C1B35D163671D1CEF7173FCCF847E5A2A1BB9FEABDA1C7986B637AF4D` |
| ffprobe.exe | `54E3C7049356B6655D656CD500DEE93DB26D1AA6E31D0FA0A67595D4188150F4` |
| deno.exe | `428008EA031E5DE664A50D321E1F628BDE45D6D40D333E861868B1AF412340B2` |

[Условия распространения](THIRD_PARTY_NOTICES.md) · [Сообщить об отсутствующем исходнике](https://github.com/script281088/Download-Video-Manager/issues/new)
