# EU4 WASD Camera 2.1.2

Компактный внешний помощник камеры для **Europa Universalis IV** на Windows.
**MIT License · открытый исходный код · без защиты, DRM и телеметрии.**

При запуске `EU4_WASD_Camera.exe` сразу открывается окно приложения с описанием,
горячими клавишами, справкой и лицензией, а затем автоматически запускается EU4.
Если игра уже работает, второй экземпляр не создаётся — просто откроется окно.
Это не мод: файлы, настройки и сохранения EU4 не изменяются.

---

## Русский

### Горячие клавиши

| Клавиша | Действие |
|---|---|
| `W` | камера вверх (стрелка ↑) |
| `A` | камера влево (стрелка ←) |
| `S` | камера вниз (стрелка ↓) |
| `D` | камера вправо (стрелка →) |
| `F8` | пауза / продолжить маппинг, только когда активно окно EU4 |

Удерживайте направление для движения, отпустите — стрелка освобождается.
Одновременные `W+D`, `W+A`, `S+D`, `S+A` дают диагональ. `Shift+W/A/S/D` тоже
маппятся. Сочетания с `Ctrl`, `Alt` или `Win` передаются игре без изменений.
Автоповтор зажатой `F8` не переключает режим повторно: одно нажатие — одно
переключение. В других приложениях клавиатура не меняется.

### Окно приложения и трей

- При запуске exe открывается главное окно: статус, горячие клавиши, разделы
  «Назначение», «Как работает», «Права Windows», «Лицензия».
- **Внизу слева два флага-переключателя 🇷🇺 / 🇬🇧**: русский и английский
  переключаются сразу, без перезапуска. Язык интерфейса, документов и трея общий.
- **Внизу справа оранжевый значок Boosty**: клик открывает страницу автора
  https://boosty.to/gridka в браузере по умолчанию. При наведении появляется
  подсказка «Поддержать автора на Boosty». Это единственное внешнее действие и
  только по явному клику; поддержка добровольная.
- **Левый клик по значку в трее** открывает/возвращает окно.
- **Правая кнопка по значку в трее**: статус, «Пауза (F8)» / «Продолжить (F8)»,
  «Открыть окно», «Выход».
- Кнопка **«Пауза (F8)»** в окне работает и без EU4; повторное нажатие —
  «Продолжить (F8)».
- **Крестик окна полностью закрывает помощника:** удерживаемые синтетические
  стрелки освобождаются, значок трея скрывается и освобождается, хук снимается,
  процесс завершается. Кнопка **«Выход»** и пункт трея «Выход» делают то же.
  EU4 и другие процессы не закрываются и не затрагиваются.
- Кнопка «Свернуть» лишь убирает окно с глаз, пока помощник работает; вернуть его
  можно левым кликом по значку в трее или повторным запуском exe. Повторный запуск
  не создаёт второй хук. Если exe лежит в Low-папке, запуск сначала проходит UAC.

### Запуск EU4

`EU4_WASD_Camera.exe` открывает окно и сам запускает игру (один раз за запуск
помощника, если `eu4.exe` ещё не работает). Источник запуска выбирается так:

1. первый аргумент командной строки — путь к `.url` или `steam://…`;
2. переменная среды `EU4_GAME_URL`;
3. первая строка файла `EU4_Game.url.txt` рядом с exe;
4. `Europa Universalis IV.url` в Desktop, Common Desktop, Start Menu, Public;
5. стандартная общедоступная ссылка `steam://rungameid/236850`.

Кнопка **«Запустить EU4»** в окне запускает игру вручную той же логикой.
Если EU4 уже запущена, сообщается об этом без второго запуска.
В комплекте остался тонкий совместимый `Start_EU4_with_WASD.cmd`: он только
передаёт аргументы новому exe. `Create_Desktop_Shortcut.cmd` создаёт ярлык на exe;
без аргументов — с автопоиском игры, с перетащенным `.url` — с закреплённым путём.

### Как это работает

Помощник ставит глобальный низкоуровневый клавиатурный хук
`SetWindowsHookEx(WH_KEYBOARD_LL)`. Для каждого события он проверяет
`GetForegroundWindow` → PID → имя процесса. Только если foreground-процесс —
`eu4` и не удерживаются `Ctrl`/`Alt`/левая или правая `Win`, события `W/A/S/D`
подавляются, а вместо них через `keybd_event` отправляются соответствующие
стрелки с флагом extended-key. `Shift` не блокирует маппинг. На отпускании
исходной клавиши отправляется arrow-up. При паузе или выходе все удерживаемые
синтетические стрелки освобождаются, в том числе в `finally`.

Всё состояние — в оперативной памяти. Сама программа не использует сеть,
телеметрию, логи, реестр, автозагрузку, службы, драйверы, установщик, updater,
скрытые файлы; не читает содержимое окон, ввод текста, буфер обмена или пароли.
Клик по значку Boosty лишь передаёт HTTPS-ссылку системному браузеру; сетевых
запросов или телеметрии внутри помощника нет.
Исходник `WASD_Camera.cs` полный, без обфускации; в архиве также сборочный
скрипт. Никакой активации, лицензионной проверки, DRM или закрытых компонентов
нет.

### Права Windows (UIPI) и UAC

Windows не разрешает процессу с уровнем целостности **Low** инжектировать ввод в
**Medium**-процесс EU4. Если exe запущен из папки, чьи файлы имеют Low-метку
(например, рабочая папка DSH), помощник показывает штатный UAC и после
подтверждения перезапускается с High-правами. Отказ от UAC — код возврата 3,
хук и мьютекс Low-процесс не занимает. Обычный архив, распакованный Проводником
в `Desktop`/`Documents`, работает с Medium без запроса UAC. Повышение нужно
только для обхода UIPI и не является защитой программы.

### Файлы архива

| Файл | Назначение |
|---|---|
| `EU4_WASD_Camera.exe` | Единственный исполняемый файл: окно, трей, хук, автозапуск EU4 |
| `wasd_camera.ico` | Компактная иконка 16/24/32/48 px для пересборки |
| `boosty.png` | Официальный значок Boosty 64×64; встроен в exe ресурсом для кнопки-ссылки |
| `WASD_Camera.cs` | Полный открытый исходник C# (.NET Framework 4 WinForms) |
| `build_wasd_camera.cmd` | Сборка встроенным `csc.exe` .NET Framework 4 |
| `LICENSE.txt` | Полный текст MIT License |
| `BOOSTY_NOTICE.txt` | Происхождение логотипа Boosty и товарный знак (Boosty не под MIT) |
| `README.md` | Эта двуязычная инструкция |
| `TECHNICAL_ru.md` | Техническое описание архитектуры, сборки и проверок |
| `Start_EU4_with_WASD.cmd` | Тонкая обёртка совместимости для старых ярлыков |
| `Create_Desktop_Shortcut.cmd` | Создать ярлык на exe с автопоиском или закреплённым `.url` |
| `create_desktop_shortcut.ps1` | Скрипт, вызываемый предыдущим `.cmd` |
| `SHA256SUMS.txt` | SHA-256 всех файлов комплекта |

### Сборка и лицензия

Требования: Windows x64 и встроенный компилятор .NET Framework 4
`%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`. В папке с исходником:

```bat
build_wasd_camera.cmd
```

Скрипт компилирует `WASD_Camera.cs` в `EU4_WASD_Camera.exe` с `/optimize+`,
`/target:winexe`, `/codepage:65001`, встроенной иконкой и PNG-ресурсом Boosty
`/resource:boosty.png,Eu4WasdCamera.boosty.png`. Пересборка иконки
через `tools/build_wasd_icon.py` (репозиторий) требует Python 3 + Pillow и
Cambria Bold; в пользовательский ZIP генератор не входит.

Лицензия — **MIT** (полный текст в `LICENSE.txt`), Copyright (c) 2026 EU4 WASD
Camera contributors. Разрешено использовать, изучать, копировать, изменять,
объединять, публиковать, распространять и продавать копии при сохранении
уведомления об авторстве и текста лицензии. ПО предоставляется «как есть», без
гарантий. Иконка приложения, исходник и документация покрыты той же лицензией,
если не указано иное. Логотип Boosty — товарный знак Boosty, не покрыт MIT и
используется только как ссылка на страницу автора (`BOOSTY_NOTICE.txt`).
.NET Framework — компонент Microsoft по своим условиям и в архив не входит.

---

## English

A tiny external camera helper for **Europa Universalis IV** on Windows.
**MIT License · open source · no protection, DRM or telemetry.**

Launching `EU4_WASD_Camera.exe` immediately opens the application window with the
purpose, hotkeys, user guide and licence, then starts EU4 automatically. If the
game is already running it is not started twice; the window just opens. This is
not a mod: game files, settings and saves are not changed.

### Hotkeys

| Key | Action |
|---|---|
| `W` | camera up (↑) |
| `A` | camera left (←) |
| `S` | camera down (↓) |
| `D` | camera right (→) |
| `F8` | pause / resume mapping, only while the EU4 window is active |

Hold a direction to keep moving; releasing it releases the synthetic arrow.
Holding two directions (`W+D`, `W+A`, `S+D`, `S+A`) gives diagonal movement.
`Shift+W/A/S/D` also maps. `Ctrl`, `Alt` and `Win` shortcuts pass through
unchanged. Holding `F8` does not toggle repeatedly: one press, one toggle.
Other applications and paused mapping are untouched.

### Window and tray

- The main window shows the current status, hotkeys and sections: Purpose,
  How it works, Windows privilege, Licence.
- **Two flag switches at the bottom left 🇷🇺 / 🇬🇧** switch Russian and English
  instantly, without restarting. Window, documents and tray use the same language.
- **Orange Boosty icon at the bottom right**: a click opens
  https://boosty.to/gridka in the default browser. Hovering shows
  “Support the author on Boosty”. This is the only external action, only on an
  explicit click; support is voluntary.
- **Left-click the tray icon** opens or restores the window.
- **Right-click the tray icon** gives status, Pause/Resume (F8), Open window, Exit.
- The window **Pause (F8)** button also works outside EU4.
- **The window Close (X) button stops the helper completely:** held synthetic arrows
  are released, the tray icon is hidden and disposed, the hook is removed and the
  process exits. The **Exit** button and tray item do the same. EU4 and other
  processes are not closed or otherwise touched.
- The Minimize button only hides the window while the helper keeps running; restore
  it by left-clicking the tray icon or launching the exe again. A second launch does
  not add another hook. From a Low-labelled folder it asks for UAC first.

### Starting EU4

The exe opens its window and launches the game once on start if `eu4.exe` is not
already running. Target resolution: first command-line argument (`.url` path or
`steam://…`) → `EU4_GAME_URL` → first line of `EU4_Game.url.txt` next to the exe
→ `Europa Universalis IV.url` in Desktop, Common Desktop, Start Menu or Public →
`steam://rungameid/236850`. The **Launch EU4** button repeats this logic and
refuses to start a duplicate when EU4 is already running.

The thin `Start_EU4_with_WASD.cmd` remains for old shortcuts and only forwards its
arguments to the exe. `Create_Desktop_Shortcut.cmd` creates a desktop shortcut to
the exe: without arguments the game is auto-detected; drop a `.url` on it to pin
that exact path.

### How it works

A session-wide low-level keyboard hook (`SetWindowsHookEx(WH_KEYBOARD_LL)`)
receives key events. For each event the helper checks `GetForegroundWindow` →
PID → process name. Only when the foreground process is `eu4` and neither Ctrl,
Alt nor either Win key is held does it suppress W/A/S/D and send the matching
extended arrow through `keybd_event`. Shift does not block mapping. Releasing the
original key sends arrow-up. Pausing or exiting releases every synthetic arrow
still held, including in a `finally` block.

All state is held in memory. The helper itself uses no network, telemetry, logging, registry
access, autostart, service, driver, installer, updater or hidden file; no window
text, typed input, clipboard or password is read. `WASD_Camera.cs` is complete,
unobfuscated source and the build script is included. There is no activation,
licence check, DRM or closed component. The Boosty icon only hands an HTTPS link
to the system browser on click; the helper sends no requests.

### Windows privilege (UIPI) and UAC

Windows blocks a **Low**-integrity process from injecting input into a
**Medium**-integrity EU4. When the exe starts from a folder carrying the Low label
(such as the DSH workspace), the helper shows the standard UAC prompt and restarts
itself with High integrity after approval. Declining UAC returns code 3; the Low
process does not take the mutex or install the hook. A normal release extracted by
Explorer into Desktop or Documents runs at Medium with no prompt. Elevation is
only the standard UIPI workaround, not software protection.

### Licence and source

MIT License, Copyright (c) 2026 EU4 WASD Camera contributors; full text in
`LICENSE.txt`. You may use, study, copy, modify, merge, publish, distribute and
sell copies provided the copyright and permission notice are preserved. The
software is provided “as is”, without warranty. The source, application icon and
docs are covered by the same licence unless stated otherwise. The Boosty logo is
a Boosty trademark, not covered by MIT, and is used only to link to the author's
page (`BOOSTY_NOTICE.txt`). .NET Framework is a Microsoft component under its own
terms and is not bundled. Rebuild with
`build_wasd_camera.cmd` (built-in .NET Framework 4 C# compiler, x64).
