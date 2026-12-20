// SPDX-License-Identifier: MIT
// Copyright (c) 2026 EU4 WASD Camera contributors
// EU4 window-scoped WASD camera helper. Open source: tools/LICENSE.txt.
// Maps W/A/S/D to arrow keys only while the foreground process is eu4.
// Ctrl/Alt/Win combinations are passed through untouched.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("EU4 WASD Camera")]
[assembly: System.Reflection.AssemblyDescription("Optional WASD to arrow-key camera helper for Europa Universalis IV")]
[assembly: System.Reflection.AssemblyProduct("EU4 WASD Camera")]
[assembly: System.Reflection.AssemblyVersion("2.1.2.0")]
[assembly: System.Reflection.AssemblyFileVersion("2.1.2.0")]

namespace Eu4WasdCamera
{
    internal static class Program
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;
        private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const int VK_LEFT = 0x25;
        private const int VK_UP = 0x26;
        private const int VK_RIGHT = 0x27;
        private const int VK_DOWN = 0x28;
        private const string WindowTitle = "EU4 WASD Camera";
        private const string Version = "2.1.2";
        private const string BoostyUrl = "https://boosty.to/gridka";
        private static readonly Color Navy = Color.FromArgb(14, 27, 44);
        private static readonly Color Gold = Color.FromArgb(232, 215, 165);

        private delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);
        private static HookProc proc = HookProcImpl;
        private static IntPtr hookId = IntPtr.Zero;
        private static readonly bool[] mappedDown = new bool[4];
        private static readonly int[] ArrowOrder = new int[] { VK_UP, VK_LEFT, VK_DOWN, VK_RIGHT };
        private static bool mappingEnabled = true;
        private static bool f8Held = false;
        private static bool english = false;
        private static bool exiting = false;
        private static NotifyIcon tray;
        private static ToolStripMenuItem statusItem;
        private static ToolStripMenuItem toggleItem;
        private static ToolStripMenuItem openItem;
        private static ToolStripMenuItem exitItem;
        private static MainWindow mainWindow;

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public UIntPtr dwExtraInfo;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("user32.dll")]
        private static extern uint MapVirtualKey(uint uCode, uint uMapType);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool OpenProcessToken(IntPtr processHandle, uint desiredAccess, out IntPtr tokenHandle);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool GetTokenInformation(IntPtr tokenHandle, int tokenInformationClass, IntPtr tokenInformation, int tokenInformationLength, out int returnLength);

        [DllImport("advapi32.dll")]
        private static extern IntPtr GetSidSubAuthority(IntPtr pSid, uint nSubAuthority);

        [DllImport("advapi32.dll")]
        private static extern IntPtr GetSidSubAuthorityCount(IntPtr pSid);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr ShellExecute(IntPtr hwnd, string lpOperation, string lpFile, string lpParameters, string lpDirectory, int nShowCmd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        private static string T(string ru, string en)
        {
            return english ? en : ru;
        }

        private static int ArrowFor(int vk)
        {
            switch (vk)
            {
                case 0x57: return VK_UP;    // W
                case 0x41: return VK_LEFT;  // A
                case 0x53: return VK_DOWN;  // S
                case 0x44: return VK_RIGHT; // D
                default: return 0;
            }
        }

        private static int SlotFor(int vk)
        {
            switch (vk)
            {
                case 0x57: return 0;
                case 0x41: return 1;
                case 0x53: return 2;
                case 0x44: return 3;
                default: return -1;
            }
        }

        private static bool ModifierHeld()
        {
            return (GetAsyncKeyState(0x11) & 0x8000) != 0
                || (GetAsyncKeyState(0x12) & 0x8000) != 0
                || (GetAsyncKeyState(0x5B) & 0x8000) != 0
                || (GetAsyncKeyState(0x5C) & 0x8000) != 0;
        }

        private static bool IsEu4Active()
        {
            IntPtr hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return false;
            uint pid;
            GetWindowThreadProcessId(hwnd, out pid);
            if (pid == 0) return false;
            try
            {
                using (Process p = Process.GetProcessById((int)pid))
                    return string.Equals(p.ProcessName, "eu4", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private static void SendArrow(int vk, bool keyUp)
        {
            byte scan = (byte)MapVirtualKey((uint)vk, 0);
            uint flags = KEYEVENTF_EXTENDEDKEY | (keyUp ? KEYEVENTF_KEYUP : 0);
            keybd_event((byte)vk, scan, flags, UIntPtr.Zero);
        }

        private static void ReleaseMappedKeys()
        {
            for (int i = 0; i < mappedDown.Length; i++)
            {
                if (mappedDown[i])
                {
                    mappedDown[i] = false;
                    SendArrow(ArrowOrder[i], true);
                }
            }
        }

        private static int GetCurrentIntegrityRid()
        {
            IntPtr token;
            if (!OpenProcessToken(GetCurrentProcess(), 0x0008, out token)) return -1;
            try
            {
                int needed;
                GetTokenInformation(token, 25, IntPtr.Zero, 0, out needed);
                if (needed <= 0) return -1;
                IntPtr buffer = Marshal.AllocHGlobal(needed);
                try
                {
                    if (!GetTokenInformation(token, 25, buffer, needed, out needed)) return -1;
                    IntPtr sid = Marshal.ReadIntPtr(buffer);
                    byte count = Marshal.ReadByte(GetSidSubAuthorityCount(sid));
                    if (count == 0) return -1;
                    return Marshal.ReadInt32(GetSidSubAuthority(sid, (uint)(count - 1)));
                }
                finally
                {
                    Marshal.FreeHGlobal(buffer);
                }
            }
            finally
            {
                CloseHandle(token);
            }
        }

        private static string QuoteArgument(string value)
        {
            if (value.Length > 0 && value.IndexOfAny(new char[] { ' ', '\t', '"' }) < 0) return value;
            StringBuilder b = new StringBuilder();
            b.Append('"');
            int slashes = 0;
            foreach (char c in value)
            {
                if (c == '\\') { slashes++; continue; }
                if (c == '"') { b.Append('\\', slashes * 2 + 1); b.Append('"'); slashes = 0; continue; }
                if (slashes > 0) { b.Append('\\', slashes); slashes = 0; }
                b.Append(c);
            }
            b.Append('\\', slashes * 2);
            b.Append('"');
            return b.ToString();
        }

        private static string BuildArguments()
        {
            string[] args = Environment.GetCommandLineArgs();
            List<string> parts = new List<string>();
            for (int i = 1; i < args.Length; i++) parts.Add(QuoteArgument(args[i]));
            return string.Join(" ", parts.ToArray());
        }

        private static bool RelaunchElevated()
        {
            try
            {
                string exe = Application.ExecutablePath;
                string directory = Path.GetDirectoryName(exe);
                string args = BuildArguments();
                IntPtr result = ShellExecute(IntPtr.Zero, "runas", exe, args.Length == 0 ? null : args, directory, 1);
                return result.ToInt64() > 32;
            }
            catch
            {
                return false;
            }
        }

        private static Icon AppIcon()
        {
            try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application; }
            catch { return SystemIcons.Application; }
        }

        private static Bitmap BoostyLogo()
        {
            try
            {
                using (Stream stream = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("Eu4WasdCamera.boosty.png"))
                {
                    if (stream == null) return null;
                    using (Image image = Image.FromStream(stream)) return new Bitmap(image);
                }
            }
            catch { return null; }
        }

        private static void OpenBoosty()
        {
            try
            {
                Process.Start(new ProcessStartInfo(BoostyUrl) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    T("Не удалось открыть браузер: ", "Could not open the browser: ") + ex.Message,
                    WindowTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static void RefreshText()
        {
            if (statusItem != null)
                statusItem.Text = mappingEnabled
                    ? T("Статус: АКТИВЕН — только в окне EU4", "Status: ACTIVE — only while EU4 is focused")
                    : T("Статус: ПАУЗА", "Status: PAUSED");
            if (toggleItem != null)
                toggleItem.Text = mappingEnabled ? T("Пауза (F8)", "Pause (F8)") : T("Продолжить (F8)", "Resume (F8)");
            if (openItem != null) openItem.Text = T("Открыть окно", "Open window");
            if (exitItem != null) exitItem.Text = T("Выход", "Exit");
            if (tray != null) tray.Text = mappingEnabled ? "EU4 WASD Camera — active" : "EU4 WASD Camera — paused";
            if (mainWindow != null) mainWindow.ApplyLanguage();
        }

        private static void SetEnabled(bool enabled)
        {
            mappingEnabled = enabled;
            if (!enabled) ReleaseMappedKeys();
            RefreshText();
        }

        private static void SetLanguage(bool useEnglish)
        {
            english = useEnglish;
            RefreshText();
        }

        private static void ShowMainWindow()
        {
            if (mainWindow == null) return;
            if (!mainWindow.Visible) mainWindow.Show();
            if (mainWindow.WindowState == FormWindowState.Minimized) mainWindow.WindowState = FormWindowState.Normal;
            mainWindow.Activate();
            mainWindow.BringToFront();
            SetForegroundWindow(mainWindow.Handle);
        }

        private static bool BringExistingWindowToFront()
        {
            IntPtr hwnd = FindWindow(null, WindowTitle);
            if (hwnd == IntPtr.Zero) return false;
            ShowWindow(hwnd, 9);
            // A Low-integrity caller cannot show a window owned by the
            // elevated instance (UIPI). Report failure instead of silently
            // pretending that the hidden window was restored.
            if (!IsWindowVisible(hwnd)) return false;
            SetForegroundWindow(hwnd);
            return true;
        }

        private static void ExitApplication()
        {
            exiting = true;
            SetEnabled(false);
            if (tray != null) tray.Visible = false;
            Application.Exit();
        }

        private static bool IsGameRunning()
        {
            try
            {
                Process[] all = Process.GetProcessesByName("eu4");
                bool found = all.Length > 0;
                foreach (Process p in all) p.Dispose();
                return found;
            }
            catch { return false; }
        }

        private static string ExistingTarget(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            string s = raw.Trim().Trim('"').Trim();
            if (s.Length == 0) return null;
            if (s.StartsWith("steam://", StringComparison.OrdinalIgnoreCase)) return s;
            try { if (File.Exists(s)) return s; } catch { }
            return null;
        }

        private static string FindGameTarget()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (args.Length > 1)
            {
                string fromArg = ExistingTarget(args[1]);
                if (fromArg != null) return fromArg;
            }
            string fromEnv = ExistingTarget(Environment.GetEnvironmentVariable("EU4_GAME_URL"));
            if (fromEnv != null) return fromEnv;
            string dir = Path.GetDirectoryName(Application.ExecutablePath);
            string cfg = Path.Combine(dir, "EU4_Game.url.txt");
            if (File.Exists(cfg))
            {
                try
                {
                    string line = File.ReadAllLines(cfg)[0];
                    string fromFile = ExistingTarget(line);
                    if (fromFile != null) return fromFile;
                }
                catch { }
            }
            string[] fileNames = new string[] { "Europa Universalis IV.url", @"Programs\Europa Universalis IV.url" };
            List<string> folders = new List<string>();
            foreach (Environment.SpecialFolder id in new Environment.SpecialFolder[] {
                Environment.SpecialFolder.Desktop, Environment.SpecialFolder.CommonDesktopDirectory,
                Environment.SpecialFolder.StartMenu, Environment.SpecialFolder.CommonStartMenu })
            {
                try { string f = Environment.GetFolderPath(id); if (!string.IsNullOrEmpty(f)) folders.Add(f); } catch { }
            }
            try { if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("PUBLIC"))) folders.Add(Environment.GetEnvironmentVariable("PUBLIC")); } catch { }
            foreach (string folder in folders)
            {
                foreach (string name in fileNames)
                {
                    try
                    {
                        string candidate = Path.Combine(folder, name);
                        if (File.Exists(candidate)) return candidate;
                    }
                    catch { }
                }
            }
            return "steam://rungameid/236850";
        }

        private static bool LaunchGame(bool interactive)
        {
            if (IsGameRunning())
            {
                if (interactive && mainWindow != null)
                    MessageBox.Show(mainWindow, T("EU4 уже запущена. Переключитесь в её окно.", "EU4 is already running. Switch to its window."), WindowTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            string target = FindGameTarget();
            try
            {
                Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
                return true;
            }
            catch (Exception ex)
            {
                if (interactive && mainWindow != null)
                    MessageBox.Show(mainWindow, T("Не удалось запустить EU4: ", "Could not launch EU4: ") + ex.Message, WindowTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }

        private static IntPtr HookProcImpl(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                KBDLLHOOKSTRUCT k = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
                int vk = (int)k.vkCode;
                int arrow = ArrowFor(vk);
                int slot = SlotFor(vk);
                bool isDown = wParam == new IntPtr(WM_KEYDOWN) || wParam == new IntPtr(WM_SYSKEYDOWN);
                bool isUp = wParam == new IntPtr(WM_KEYUP) || wParam == new IntPtr(WM_SYSKEYUP);
                if (vk == 0x77)
                {
                    if (isDown)
                    {
                        bool firstPress = !f8Held;
                        f8Held = true;
                        if (IsEu4Active())
                        {
                            if (firstPress) SetEnabled(!mappingEnabled);
                            return new IntPtr(1);
                        }
                    }
                    else if (isUp)
                    {
                        f8Held = false;
                    }
                }
                if (arrow != 0 && isDown && mappingEnabled)
                {
                    if (!ModifierHeld() && IsEu4Active())
                    {
                        mappedDown[slot] = true;
                        SendArrow(arrow, false);
                        return new IntPtr(1);
                    }
                }
                else if (arrow != 0 && isUp && mappedDown[slot])
                {
                    mappedDown[slot] = false;
                    SendArrow(arrow, true);
                    return new IntPtr(1);
                }
            }
            return CallNextHookEx(hookId, nCode, wParam, lParam);
        }

        [STAThread]
        public static int Main()
        {
            int integrityRid = GetCurrentIntegrityRid();
            if (integrityRid >= 0 && integrityRid < 0x2000)
            {
                if (RelaunchElevated()) return 0;
                MessageBox.Show(
                    "EU4 WASD Camera: недостаточно прав Windows (Low).\n"
                    + "Approve the UAC prompt to restart, or extract the release to a normal folder.\n\n"
                    + "Подтвердите UAC для перезапуска либо распакуйте программу в обычную папку.",
                    WindowTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return 3;
            }
            // Restore an existing window only after the integrity check:
            // a Low helper cannot show the hidden window of an elevated one.
            if (BringExistingWindowToFront()) return 0;
            bool created;
            using (Mutex mutex = new Mutex(true, "Local\\EU4WASDCameraHook", out created))
            {
                if (!created)
                {
                    for (int i = 0; i < 25 && !BringExistingWindowToFront(); i++) Thread.Sleep(100);
                    return 2;
                }
                hookId = SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle(null), 0);
                if (hookId == IntPtr.Zero) return 1;
                try
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    ContextMenuStrip menu = new ContextMenuStrip();
                    statusItem = new ToolStripMenuItem();
                    statusItem.Enabled = false;
                    toggleItem = new ToolStripMenuItem();
                    toggleItem.Click += delegate { SetEnabled(!mappingEnabled); };
                    openItem = new ToolStripMenuItem();
                    openItem.Click += delegate { ShowMainWindow(); };
                    exitItem = new ToolStripMenuItem();
                    exitItem.Click += delegate { ExitApplication(); };
                    menu.Items.Add(statusItem);
                    menu.Items.Add(toggleItem);
                    menu.Items.Add(new ToolStripSeparator());
                    menu.Items.Add(openItem);
                    menu.Items.Add(new ToolStripSeparator());
                    menu.Items.Add(exitItem);
                    tray = new NotifyIcon();
                    tray.Icon = AppIcon();
                    tray.ContextMenuStrip = menu;
                    tray.MouseClick += delegate(object s, MouseEventArgs e)
                    {
                        if (e.Button == MouseButtons.Left) ShowMainWindow();
                    };
                    mainWindow = new MainWindow();
                    RefreshText();
                    tray.Visible = true;
                    mainWindow.Shown += delegate { LaunchGame(false); };
                    Application.Run(mainWindow);
                }
                finally
                {
                    ReleaseMappedKeys();
                    if (tray != null)
                    {
                        tray.Visible = false;
                        tray.Dispose();
                        tray = null;
                    }
                    if (hookId != IntPtr.Zero)
                    {
                        UnhookWindowsHookEx(hookId);
                        hookId = IntPtr.Zero;
                    }
                }
            }
            return 0;
        }

        private sealed class MainWindow : Form
        {
            private const string DocRu = @"EU4 WASD CAMERA 2.1.2 · ПОЛЬЗОВАТЕЛЬСКАЯ СПРАВКА

НАЗНАЧЕНИЕ
Небольшой внешний помощник камеры для Europa Universalis IV (Windows). W/A/S/D двигают камеру, пока активно окно EU4. Это не мод: файлы, настройки и сохранения игры не изменяются.

ГОРЯЧИЕ КЛАВИШИ
W / A / S / D — камера вверх / влево / вниз / вправо.
Удерживайте клавишу для движения, отпустите — движение остановится. Одновременные W+D, W+A, S+D, S+A дают диагональ.
F8 — пауза / продолжить. Работает только при активном окне EU4; автоповтор удерживаемой F8 не переключает режим многократно.
Shift+W/A/S/D тоже маппятся. Сочетания с Ctrl, Alt или Win передаются игре без изменений.

ЗАПУСК И ТРЕЙ
Запуск EU4_WASD_Camera.exe открывает это окно и сразу запускает EU4 (уже работающая игра не дублируется).
Значок в трее: левый клик — вернуть окно, правый — меню. Пункт «Пауза (F8)» выключает маппинг. Крестик окна и «Выход» полностью закрывают помощник: стрелки освобождаются, значок трея и хук снимаются, процесс завершается. EU4 и другие процессы не затрагиваются.

КАК РАБОТАЕТ
Глобальный низкоуровневый хук WH_KEYBOARD_LL получает события клавиатуры. Только когда foreground-процесс называется eu4 и не удерживаются Ctrl/Alt/Win, исходные W/A/S/D подавляются, а вместо них отправляются стрелки (keybd_event). При отпускании стрелка всегда освобождается. В других программах и на паузе клавиатура не изменяется.
Всё состояние хранится в памяти: нет сети, телеметрии, логов, реестра, автозагрузки, скрытых файлов и чтения текста окон или буфера обмена.

ПРАВА WINDOWS
Low-процесс не может отправлять ввод в Medium-EU4 (UIPI). Если exe запущен из папки с Low-меткой, Windows покажет UAC; подтвердите его. В обычной папке (Desktop, Documents) запрос не появляется.

ПОДДЕРЖАТЬ АВТОРА
Оранжевый значок Boosty внизу справа открывает https://boosty.to/gridka в браузере по умолчанию. Это единственное внешнее действие, только по явному клику; сам помощник сеть не использует. Поддержка добровольная и не влияет на функции и лицензию.

ЛИЦЕНЗИЯ · ОТКРЫТЫЙ ИСХОДНЫЙ КОД
MIT License · Copyright (c) 2026 EU4 WASD Camera contributors. Разрешено использовать, копировать, изменять и распространять программу при сохранении copyright и текста лицензии. Полный текст — LICENSE.txt. Защита, активация, DRM и закрытые компоненты отсутствуют. Полный исходник — WASD_Camera.cs. Логотип Boosty — товарный знак Boosty и не покрыт MIT.";

            private const string DocEn = @"EU4 WASD CAMERA 2.1.2 · USER GUIDE

PURPOSE
A tiny external camera helper for Europa Universalis IV (Windows). W/A/S/D move the camera while the EU4 window is active. It is not a mod and does not change game files, settings or saves.

HOTKEYS
W / A / S / D — camera up / left / down / right.
Hold a key to keep moving; release it to stop. Two held directions (for example W+D) give diagonal movement.
F8 — pause / resume mapping. Works only while the EU4 window is active; holding F8 does not toggle repeatedly.
Shift+W/A/S/D also maps. Ctrl, Alt and Win shortcuts pass through unchanged.

START AND TRAY
Launching EU4_WASD_Camera.exe opens this window and starts EU4 right away (an already running game is not duplicated).
Tray icon: left-click restores this window; right-click opens its menu. Pause (F8) disables mapping. The window Close button and Exit both stop the helper completely: synthetic arrows are released, the tray icon and hook are removed, and the process terminates. EU4 and other processes are not touched.

HOW IT WORKS
A session-wide low-level keyboard hook (WH_KEYBOARD_LL) receives key events. Only when the foreground process is eu4 and Ctrl/Alt/Win are not held does it suppress W/A/S/D and send the matching arrow through keybd_event. A key release always releases the synthetic arrow. Other apps and paused mapping are untouched.
All state is held in memory: no network, telemetry, logs, registry changes, startup entries, hidden files, window-text reading or clipboard access.

WINDOWS PRIVILEGE
A Low-integrity process cannot inject input into Medium-integrity EU4 (UIPI). If launched from a Low-labelled folder, Windows shows a UAC prompt; approve it. An ordinary folder such as Desktop or Documents needs no prompt.

SUPPORT THE AUTHOR
The orange Boosty icon at the bottom right opens https://boosty.to/gridka in your default browser. This external action happens only on an explicit click; the helper itself makes no network requests. Support is voluntary and does not affect features or licence terms.

LICENSE · OPEN SOURCE
MIT License · Copyright (c) 2026 EU4 WASD Camera contributors. Permission is granted to use, copy, modify and redistribute the software provided the copyright and licence notice are kept. Full text: LICENSE.txt. No protection, activation, DRM or closed parts. Complete source: WASD_Camera.cs. The Boosty logo is a Boosty trademark and is not covered by MIT.";

            private readonly Label _tagline;
            private readonly Label _status;
            private readonly Label _footer;
            private readonly TextBox _docs;
            private readonly Button _pause;
            private readonly Button _launch;
            private readonly Button _exit;
            private readonly LanguageSwitch _flags;
            private readonly PictureBox _boosty;
            private readonly ToolTip _tips;

            public MainWindow()
            {
                Text = WindowTitle;
                ClientSize = new Size(600, 672);
                BackColor = Navy;
                ForeColor = Gold;
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
                FormBorderStyle = FormBorderStyle.FixedSingle;
                MaximizeBox = false;
                StartPosition = FormStartPosition.CenterScreen;
                AutoScaleMode = AutoScaleMode.Dpi;
                DoubleBuffered = true;
                Icon icon = AppIcon();
                Icon = icon;
                PictureBox picture = new PictureBox();
                picture.Location = new Point(24, 22);
                picture.Size = new Size(56, 56);
                picture.Image = icon.ToBitmap();
                picture.SizeMode = PictureBoxSizeMode.CenterImage;
                picture.BackColor = Navy;
                Controls.Add(picture);
                Label title = new Label();
                title.Text = WindowTitle;
                title.Font = new Font("Segoe UI", 20f, FontStyle.Bold, GraphicsUnit.Point);
                title.ForeColor = Gold;
                title.AutoSize = true;
                title.Location = new Point(94, 14);
                title.BackColor = Navy;
                Controls.Add(title);
                _tagline = new Label();
                _tagline.AutoSize = true;
                _tagline.Location = new Point(97, 52);
                _tagline.ForeColor = Color.FromArgb(185, 202, 220);
                Controls.Add(_tagline);
                _status = new Label();
                _status.AutoSize = true;
                _status.Location = new Point(97, 78);
                _status.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold, GraphicsUnit.Point);
                Controls.Add(_status);
                _docs = new TextBox();
                _docs.Location = new Point(24, 122);
                _docs.Size = new Size(552, 432);
                _docs.Multiline = true;
                _docs.ReadOnly = true;
                _docs.WordWrap = true;
                _docs.ScrollBars = ScrollBars.Vertical;
                _docs.BorderStyle = BorderStyle.FixedSingle;
                _docs.BackColor = Color.FromArgb(22, 40, 63);
                _docs.ForeColor = Color.FromArgb(229, 237, 245);
                _docs.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
                _docs.TabStop = false;
                Controls.Add(_docs);
                _pause = MakeButton("", new Point(24, 570), new Size(188, 40), false);
                _pause.Click += delegate { SetEnabled(!mappingEnabled); };
                Controls.Add(_pause);
                _launch = MakeButton("", new Point(224, 570), new Size(180, 40), true);
                _launch.Click += delegate { LaunchGame(true); };
                Controls.Add(_launch);
                _exit = MakeButton("", new Point(416, 570), new Size(160, 40), false);
                _exit.Click += delegate { ExitApplication(); };
                Controls.Add(_exit);
                _flags = new LanguageSwitch();
                _flags.Location = new Point(24, 632);
                _flags.Changed += delegate { SetLanguage(_flags.English); };
                Controls.Add(_flags);
                _footer = new Label();
                _footer.AutoSize = true;
                _footer.Location = new Point(118, 636);
                _footer.ForeColor = Color.FromArgb(146, 166, 188);
                Controls.Add(_footer);
                _boosty = new PictureBox();
                _boosty.Location = new Point(544, 630);
                _boosty.Size = new Size(32, 32);
                _boosty.Image = BoostyLogo();
                _boosty.SizeMode = PictureBoxSizeMode.Zoom;
                _boosty.BackColor = Navy;
                _boosty.Cursor = Cursors.Hand;
                _boosty.TabStop = false;
                _boosty.Click += delegate { OpenBoosty(); };
                _tips = new ToolTip();
                _tips.SetToolTip(_boosty, T("Поддержать автора на Boosty: boosty.to/gridka", "Support the author on Boosty: boosty.to/gridka"));
                Controls.Add(_boosty);
                ApplyLanguage();
            }

            private static Button MakeButton(string text, Point location, Size size, bool accent)
            {
                Button b = new Button();
                b.Text = text;
                b.Location = location;
                b.Size = size;
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderColor = accent ? Gold : Color.FromArgb(93, 122, 153);
                b.FlatAppearance.BorderSize = 1;
                b.BackColor = accent ? Gold : Color.FromArgb(24, 48, 76);
                b.ForeColor = accent ? Navy : Color.FromArgb(232, 238, 244);
                b.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold, GraphicsUnit.Point);
                b.Cursor = Cursors.Hand;
                b.UseVisualStyleBackColor = false;
                return b;
            }

            public void ApplyLanguage()
            {
                _tagline.Text = T("WASD → стрелки камеры · только когда активно окно EU4", "WASD → camera arrows · only while the EU4 window is active");
                // WinForms TextBox needs CRLF to show paragraph breaks.
                _docs.Text = (english ? DocEn : DocRu).Replace("\r\n", "\n").Replace("\n", "\r\n");
                _docs.SelectionStart = 0;
                _docs.SelectionLength = 0;
                _launch.Text = T("Запустить EU4", "Launch EU4");
                _exit.Text = T("Выход", "Exit");
                _footer.Text = T("MIT · открытый исходный код · v" + Version, "MIT · open source · v" + Version);
                _flags.English = english;
                _tips.SetToolTip(_boosty, T("Поддержать автора на Boosty: boosty.to/gridka", "Support the author on Boosty: boosty.to/gridka"));
                _boosty.AccessibleName = T("Boosty — поддержать автора", "Boosty — support the author");
                UpdateStatus();
            }

            private void UpdateStatus()
            {
                _status.Text = mappingEnabled
                    ? T("● Активно — только в окне EU4", "● Active — only while EU4 is focused")
                    : T("● Пауза — маппинг выключен", "● Paused — mapping is off");
                _status.ForeColor = mappingEnabled ? Color.FromArgb(127, 211, 155) : Color.FromArgb(240, 179, 90);
                _pause.Text = mappingEnabled ? T("Пауза (F8)", "Pause (F8)") : T("Продолжить (F8)", "Resume (F8)");
            }

            protected override void OnFormClosing(FormClosingEventArgs e)
            {
                if (!exiting && e.CloseReason == CloseReason.UserClosing)
                {
                    // The window X closes only this helper: release held
                    // synthetic arrows and let Application.Run return. Its
                    // finally block removes the tray icon and keyboard hook.
                    exiting = true;
                    SetEnabled(false);
                    if (tray != null) tray.Visible = false;
                }
                base.OnFormClosing(e);
            }
        }

        private sealed class LanguageSwitch : Control
        {
            private bool _english;

            public event EventHandler Changed;

            public bool English
            {
                get { return _english; }
                set { if (_english != value) { _english = value; Invalidate(); } }
            }

            public LanguageSwitch()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
                Size = new Size(84, 28);
                BackColor = Navy;
                Cursor = Cursors.Hand;
                TabStop = false;
                AccessibleName = "RU / EN language";
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);
                if (e.Button != MouseButtons.Left) return;
                bool wantEnglish = e.X >= Width / 2;
                if (wantEnglish == _english) return;
                _english = wantEnglish;
                Invalidate();
                EventHandler handler = Changed;
                if (handler != null) handler(this, EventArgs.Empty);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle ru = new Rectangle(4, 3, 36, 22);
                Rectangle en = new Rectangle(44, 3, 36, 22);
                DrawRussianFlag(g, ru);
                DrawUnionJack(g, en);
                using (Pen inactive = new Pen(Color.FromArgb(83, 111, 143), 1f))
                using (Pen active = new Pen(Gold, 2f))
                {
                    g.DrawRectangle(inactive, ru);
                    g.DrawRectangle(inactive, en);
                    g.DrawRectangle(active, _english ? en : ru);
                }
            }

            private static void DrawRussianFlag(Graphics g, Rectangle r)
            {
                int h = r.Height / 3;
                using (SolidBrush white = new SolidBrush(Color.White))
                using (SolidBrush blue = new SolidBrush(Color.FromArgb(0, 57, 166)))
                using (SolidBrush red = new SolidBrush(Color.FromArgb(213, 43, 30)))
                {
                    g.FillRectangle(white, r.Left, r.Top, r.Width, h);
                    g.FillRectangle(blue, r.Left, r.Top + h, r.Width, h);
                    g.FillRectangle(red, r.Left, r.Top + 2 * h, r.Width, r.Height - 2 * h);
                }
            }

            private static void DrawUnionJack(Graphics g, Rectangle r)
            {
                GraphicsState state = g.Save();
                try
                {
                    g.SetClip(r);
                    using (SolidBrush navy = new SolidBrush(Color.FromArgb(1, 33, 105))) g.FillRectangle(navy, r);
                    float l = r.Left, t = r.Top, rr = r.Right, b = r.Bottom, h = r.Height;
                    using (Pen white = new Pen(Color.White, Math.Max(2f, h * 0.20f)))
                    using (Pen red = new Pen(Color.FromArgb(200, 16, 46), Math.Max(1f, h * 0.09f)))
                    {
                        g.DrawLine(white, l, t, rr, b);
                        g.DrawLine(white, l, b, rr, t);
                        g.DrawLine(red, l, t, rr, b);
                        g.DrawLine(red, l, b, rr, t);
                    }
                    using (Pen whiteCross = new Pen(Color.White, Math.Max(4f, h * 0.34f)))
                    using (Pen redCross = new Pen(Color.FromArgb(200, 16, 46), Math.Max(2f, h * 0.19f)))
                    {
                        float cx = (l + rr) / 2f, cy = (t + b) / 2f;
                        g.DrawLine(whiteCross, cx, t, cx, b);
                        g.DrawLine(whiteCross, l, cy, rr, cy);
                        g.DrawLine(redCross, cx, t, cx, b);
                        g.DrawLine(redCross, l, cy, rr, cy);
                    }
                }
                finally
                {
                    g.Restore(state);
                }
            }
        }
    }
}
