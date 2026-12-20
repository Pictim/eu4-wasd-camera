# EU4 WASD Camera

[![Latest release](https://img.shields.io/github/v/release/Pictim/eu4-wasd-camera)](https://github.com/Pictim/eu4-wasd-camera/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE.txt)
[![Boosty — поддержать автора](tools/boosty.png)](https://boosty.to/gridka)

**Компактный открытый помощник камеры для Europa Universalis IV на Windows.**
Один exe, окно с описанием и справкой RU/EN, трей, автоматический запуск EU4.
**MIT · открытый исходный код · без защиты, DRM, рекламы и телеметрии.**

[Скачать последний релиз](https://github.com/Pictim/eu4-wasd-camera/releases/latest)

![Окно EU4 WASD Camera 2.1.2 на русском](docs/screenshot-ru.png)

## Что умеет

- `W / A / S / D` двигают камеру EU4: вверх, влево, вниз, вправо. Работают
  удержание, диагонали и автоповтор. Только пока активно окно `eu4.exe`.
- `F8` — пауза/продолжить маппинг только в EU4. Удержание F8 не переключает
  режим повторно.
- `Shift+W/A/S/D` маппятся. Сочетания с `Ctrl`, `Alt`, `Win` передаются игре
  без изменений. В других приложениях клавиатура не меняется.
- Запуск `EU4_WASD_Camera.exe` сразу открывает окно приложения и автоматически
  запускает EU4 (если она ещё не работает).
- В окне: статус, горячие клавиши, справка, описание принципа работы, права
  Windows, MIT-лицензия. **Два флага 🇷🇺 / 🇬🇧 внизу слева** переключают весь
  интерфейс и документацию между русским и английским без перезапуска.
- Трей: левый клик — вернуть окно, правый — меню (статус, пауза, открыть,
  выход). **Крестик окна полностью закрывает помощник:** стрелки освобождаются,
  значок трея и хук снимаются, процесс EU4_WASD_Camera.exe завершается. Кнопка
  «Выход» делает то же. EU4 и другие процессы не затрагиваются.
- **Оранжевый значок Boosty внизу справа** — кликабельная картинка: открывает
  [boosty.to/gridka](https://boosty.to/gridka) в браузере по умолчанию.
  Подсказка при наведении: «Поддержать автора на Boosty». Поддержка добровольная;
  сам помощник сетевых запросов не делает.
- Пока окно свёрнуто, помощник продолжает работать; повторный запуск exe или
  левый клик по значку трея возвращает окно и не создаёт второй хук.

## Запуск без установки

Устанавливать программу не нужно: у неё нет установщика, служб, драйверов или
записей в реестре. Это портативный exe: достаточно распаковать архив в папку и
запустить файл. Права администратора для обычной папки не требуются.

1. Открой [последний релиз](https://github.com/Pictim/eu4-wasd-camera/releases/latest)
   и скачай `WASD_Camera_for_EU4-2.1.2.zip` (рядом лежит `.sha256`).
2. Распакуй ZIP **обычным Проводником Windows** в обычную папку, например
   `Desktop\EU4 WASD Camera` или `Documents\EU4 WASD Camera`.
3. Запусти `EU4_WASD_Camera.exe`. Откроется окно приложения, затем EU4.
4. Переведи фокус в игру и удерживай `W/A/S/D`. `F8` — пауза/продолжить.

Проверено в Windows с **EU4 1.37.5.0 Inca**: окно, оба языка, автозапуск EU4,
движение камеры от W, пауза/возобновление и выход.

### Если запускать из папки с меткой Low

Windows UIPI не позволяет Low-процессу отправлять ввод в Medium-процесс EU4.
Если файлы лежат в папке с NTFS-меткой Low (например, рабочая папка DSH),
помощник покажет штатный UAC и после подтверждения перезапустится с High-правами.
Отказ от UAC — код возврата 3, хук не устанавливается. В обычной папке,
распакованной Проводником в Desktop/Documents, используется Medium без UAC.
Повышение прав — обход ограничения Windows, а не защита программы.

## Приватность и открытость

Помощник ставит `WH_KEYBOARD_LL`, читает только `vkCode`/тип события, проверяет
имя foreground-процесса и модификаторы. Только для активной EU4 он подавляет
W/A/S/D и отправляет соответствующие стрелки через `keybd_event`; отпускание
всегда освобождает синтетическую стрелку. Всё состояние хранится в памяти.
Нет сети, телеметрии, логов, реестра, автозагрузки, служб, драйверов,
установщика, скрытых файлов; текст окон и буфер обмена не читаются.

`tools/WASD_Camera.cs` — полный исходник C# без обфускации. В репозитории также
лежат сборочный скрипт, генератор иконки, упаковщик и документация. Бинарник в
историю git не коммитится: готовый exe и ZIP приложены к GitHub Release.

## Структура

```text
tools/WASD_Camera.cs               исходник .NET Framework 4 WinForms
tools/build_wasd_camera.cmd         сборка встроенным csc.exe
tools/build_wasd_icon.py            генератор компактной иконки (Pillow)
tools/package_wasd_release.py       упаковка ZIP + SHA-256
tools/wasd_camera.ico               иконка 16/24/32/48 px (7 721 байт)
tools/boosty.png                    официальный Boosty 64×64, встроен в exe PNG-ресурсом
tools/LICENSE.txt                   MIT для исходников/сборки
tools/BOOSTY_NOTICE.txt             Boosty — товарный знак, логотип не под MIT
docs/wasd-camera-README.md          полная двуязычная инструкция (в ZIP = README.md)
docs/wasd-camera.md                 техническая документация (в ZIP = TECHNICAL_ru.md)
docs/screenshot-ru.png, -en.png     скриншоты окна с кнопкой Boosty
LICENSE.txt                         MIT для репозитория, иконки и документации
```

## Сборка из исходников

Требования: Windows x64, .NET Framework 4 (встроенный компилятор
`%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`). Из корня репозитория:

```bat
tools\build_wasd_camera.cmd
```

Скрипт компилирует `tools\EU4_WASD_Camera.exe` с `/optimize+`, `/target:winexe`,
`/codepage:65001` (UTF-8 исходник с русскими строками), `/win32icon` и
`/resource:boosty.png,Eu4WasdCamera.boosty.png`.
Пересборка иконки (нужны Python 3 + Pillow и Cambria Bold из Windows):

```powershell
python tools\build_wasd_icon.py
```

Упаковка пользовательского релиза (создаёт `dist\WASD_Camera_for_EU4-2.1.1\`,
`.zip`, `SHA256SUMS.txt` и `.zip.sha256`):

```powershell
python tools\package_wasd_release.py
```

Версия **2.1.2**: exe **56 320 байт**. Крестик окна теперь полностью завершает
только процесс помощника: освобождает синтетические стрелки, удаляет значок
трея и снимает клавиатурный хук; EU4 и другие процессы не затрагиваются. Внутри
тот же встроенный PNG Boosty 3 403 байта и окно RU/EN. Иконка приложения
7 721 байт использует PNG-кадры 16/24/32/48 px; мастер 1024×1024 остался превью
разработчиков. ZIP 2.1.2 — **73 957 байт** — включает exe, исходник, сборку,
документацию, лицензию и `BOOSTY_NOTICE.txt`.

## Документация и лицензия

- [Двуязычная инструкция пользователя](docs/wasd-camera-README.md)
- [Техническая документация](docs/wasd-camera.md)
- [История версий](CHANGELOG.md)
- [MIT License](LICENSE.txt) · Copyright (c) 2026 EU4 WASD Camera contributors

MIT разрешает использовать, изучать, копировать, изменять, распространять и
продавать копии при сохранении авторства и текста лицензии. ПО предоставляется
«как есть», без гарантий. Оно не является официальным продуктом Paradox
Interactive или Valve; Europa Universalis IV — товарный знак соответствующего
правообладателя. .NET Framework — компонент Microsoft по своим условиям и в
архив не входит. **Логотип Boosty — товарный знак Boosty, не покрыт MIT** и
используется только как ссылка на страницу автора; подробности в
[`BOOSTY_NOTICE.txt`](tools/BOOSTY_NOTICE.txt).

---

## English

**EU4 WASD Camera** is a tiny open-source Windows helper that lets W/A/S/D move
the camera of Europa Universalis IV while its window is active. Launching
`EU4_WASD_Camera.exe` opens a compact bilingual window and starts EU4 itself.
In the window, the two flags at the bottom left switch Russian/English instantly.
Tray: left-click opens the window, right-click gives pause/open/exit. F8 pauses
and resumes mapping in EU4; other applications are untouched.
**The window Close (X) button now stops the helper completely:** synthetic arrows
are released, the tray icon and keyboard hook are removed, and only the helper's
own process exits. EU4 and other processes are untouched. The Exit button does
the same; Minimize keeps the helper running and can be restored from the tray.
The orange Boosty icon at the bottom right is clickable and opens
https://boosty.to/gridka in the default browser; support is voluntary.

No installation is needed: there is no installer, service, driver or registry entry.
Download `WASD_Camera_for_EU4-2.1.2.zip` from
[Releases](https://github.com/Pictim/eu4-wasd-camera/releases/latest), extract it
with Windows Explorer into an ordinary folder and run `EU4_WASD_Camera.exe`.
If launched from a Low-integrity-labelled folder, Windows shows a UAC prompt and
the helper restarts with High integrity to bypass UIPI. No network, telemetry,
logs, registry writes, auto-start, installer, DRM or obfuscation. Full source is
in [`tools/WASD_Camera.cs`](tools/WASD_Camera.cs); build with
`tools\build_wasd_camera.cmd`. Licensed under **MIT**; see [`LICENSE.txt`](LICENSE.txt).
Detailed guide: [`docs/wasd-camera-README.md`](docs/wasd-camera-README.md).
The Boosty logo is a third-party trademark excluded from MIT; see
[`tools/BOOSTY_NOTICE.txt`](tools/BOOSTY_NOTICE.txt).
