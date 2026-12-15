using Microsoft.Win32;
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace BestAppearance
{
    internal class Program
    {
        private const uint SPIF_UPDATEINIFILE = 0x01;
        private const uint SPIF_SENDCHANGE = 0x02;

        private const uint SPI_SETDRAGFULLWINDOWS = 0x0025;
        private const uint SPI_SETFONTSMOOTHING = 0x004B;
        private const uint SPI_SETFONTSMOOTHINGTYPE = 0x200B;
        private const uint FE_FONTSMOOTHINGCLEARTYPE = 0x0002;
        private const uint SPI_SETMENUANIMATION = 0x1003;
        private const uint SPI_SETCOMBOBOXANIMATION = 0x1005;
        private const uint SPI_SETLISTBOXSMOOTHSCROLLING = 0x1007;
        private const uint SPI_SETGRADIENTCAPTIONS = 0x1009;
        private const uint SPI_SETANIMATION = 0x0049;
        private const uint SPI_SETDROPSHADOW = 0x1025;
        private const uint SPI_SETHOTTRACKING = 0x100F;
        private const uint SPI_SETMENUFADE = 0x1013;
        private const uint SPI_SETSELECTIONFADE = 0x1015;
        private const uint SPI_SETTOOLTIPANIMATION = 0x1017;
        private const uint SPI_SETTOOLTIPFADE = 0x1019;
        private const uint SPI_SETCURSORSHADOW = 0x101B;
        private const uint SPI_SETUIEFFECTS = 0x103F;
        private const uint SPI_SETDISABLEOVERLAPPEDCONTENT = 0x1041;
        private const uint SPI_SETCLIENTAREAANIMATION = 0x1043;

        private const int HWND_BROADCAST = 0xffff;
        private const uint WM_SETTINGCHANGE = 0x001A;
        private const uint SMTO_ABORTIFHUNG = 0x0002;

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SystemParametersInfo(
            uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr SendMessageTimeout(
            IntPtr hWnd, uint msg, IntPtr wParam, string lParam,
            uint flags, uint timeout, out IntPtr result);

        [STAThread]
        private static void Main()
        {
            // These are the persisted values used by Performance Options.
            using (RegistryKey visualEffects = Registry.CurrentUser.CreateSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects"))
            {
                visualEffects.SetValue("VisualFXSetting", 1, RegistryValueKind.DWord);
            }

            using (RegistryKey desktop = Registry.CurrentUser.OpenSubKey(
                @"Control Panel\Desktop", true))
            {
                desktop.SetValue("DragFullWindows", "1", RegistryValueKind.String);
                desktop.SetValue("FontSmoothing", "2", RegistryValueKind.String);
                desktop.SetValue("FontSmoothingType", 2, RegistryValueKind.DWord);
            }

            using (RegistryKey metrics = Registry.CurrentUser.OpenSubKey(
                @"Control Panel\Desktop\WindowMetrics", true))
            {
                metrics.SetValue("MinAnimate", "1", RegistryValueKind.String);
            }

            // Performance Options checkboxes that are stored by Explorer, not SystemParametersInfo.
            using (RegistryKey advanced = Registry.CurrentUser.CreateSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced"))
            {
                advanced.SetValue("TaskbarAnimations", 1, RegistryValueKind.DWord);   // Animations in the taskbar
                advanced.SetValue("IconsOnly", 0, RegistryValueKind.DWord);           // Show thumbnails instead of icons
                advanced.SetValue("ListviewAlphaSelect", 1, RegistryValueKind.DWord); // Show translucent selection rectangle
                advanced.SetValue("ListviewShadow", 1, RegistryValueKind.DWord);      // Drop shadows for icon labels on the desktop
            }

            // Performance Options checkboxes that are stored by DWM.
            using (RegistryKey dwm = Registry.CurrentUser.CreateSubKey(
                @"Software\Microsoft\Windows\DWM"))
            {
                dwm.SetValue("EnableAeroPeek", 1, RegistryValueKind.DWord);            // Enable Peek
                dwm.SetValue("AlwaysHibernateThumbnails", 1, RegistryValueKind.DWord); // Save taskbar thumbnail previews
            }

            // Settings > Accessibility > Visual effects > Transparency effects.
            using (RegistryKey personalize = Registry.CurrentUser.CreateSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
            {
                personalize.SetValue("EnableTransparency", 1, RegistryValueKind.DWord);
            }

            // Some SPI_SET actions take the BOOL in uiParam (Set), others in pvParam (SetPvBool).
            SetPvBool(SPI_SETUIEFFECTS, true);                    // Master switch for UI effects
            SetPvBool(SPI_SETCLIENTAREAANIMATION, true);          // Animate controls and elements inside windows / Animation effects
            SetMinimizeAnimation(true);                           // Animate windows when minimizing and maximizing
            Set(SPI_SETDRAGFULLWINDOWS, true);                    // Show window contents while dragging
            Set(SPI_SETFONTSMOOTHING, true);                      // Smooth edges of screen fonts
            SetValue(SPI_SETFONTSMOOTHINGTYPE, FE_FONTSMOOTHINGCLEARTYPE);
            SetPvBool(SPI_SETMENUANIMATION, true);                // Fade or slide menus into view
            SetPvBool(SPI_SETMENUFADE, true);
            SetPvBool(SPI_SETTOOLTIPANIMATION, true);             // Fade or slide ToolTips into view
            SetPvBool(SPI_SETTOOLTIPFADE, true);
            SetPvBool(SPI_SETSELECTIONFADE, true);                // Fade out menu items after clicking
            SetPvBool(SPI_SETCOMBOBOXANIMATION, true);            // Slide open combo boxes
            SetPvBool(SPI_SETLISTBOXSMOOTHSCROLLING, true);       // Smooth-scroll list boxes
            SetPvBool(SPI_SETCURSORSHADOW, true);                 // Show shadows under mouse pointer
            SetPvBool(SPI_SETDROPSHADOW, true);                   // Show shadows under windows
            SetPvBool(SPI_SETGRADIENTCAPTIONS, true);
            SetPvBool(SPI_SETHOTTRACKING, true);
            SetPvBool(SPI_SETDISABLEOVERLAPPEDCONTENT, false);    // Ease of Access: keep desktop background images

            Broadcast(@"Control Panel\Desktop");
            Broadcast("WindowMetrics");
            Broadcast("ImmersiveColorSet"); // Transparency
            Broadcast("TraySettings");      // Taskbar animations
            Broadcast(null);
        }

        private static void Broadcast(string area)
        {
            IntPtr ignored;
            SendMessageTimeout(
                new IntPtr(HWND_BROADCAST), WM_SETTINGCHANGE, IntPtr.Zero,
                area, SMTO_ABORTIFHUNG, 5000, out ignored);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ANIMATIONINFO
        {
            public uint cbSize;
            public int iMinAnimate;
        }

        private static void SetMinimizeAnimation(bool enabled)
        {
            ANIMATIONINFO info = new ANIMATIONINFO
            {
                cbSize = (uint)Marshal.SizeOf(typeof(ANIMATIONINFO)),
                iMinAnimate = enabled ? 1 : 0
            };
            IntPtr pointer = Marshal.AllocHGlobal((int)info.cbSize);

            try
            {
                Marshal.StructureToPtr(info, pointer, false);

                // SPI_SETANIMATION genuinely takes a pointer to ANIMATIONINFO, with its size in uiParam.
                if (!SystemParametersInfo(
                    SPI_SETANIMATION,
                    info.cbSize,
                    pointer,
                    SPIF_UPDATEINIFILE | SPIF_SENDCHANGE))
                {
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                }
            }
            finally
            {
                Marshal.FreeHGlobal(pointer);
            }
        }

        private static void Set(uint action, bool enabled)
        {
            if (!SystemParametersInfo(
                action,
                enabled ? 1u : 0u,
                IntPtr.Zero,
                SPIF_UPDATEINIFILE | SPIF_SENDCHANGE))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }
        }

        private static void SetValue(uint action, uint value)
        {
            if (!SystemParametersInfo(
                action,
                0,
                new IntPtr(value),
                SPIF_UPDATEINIFILE | SPIF_SENDCHANGE))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }
        }
        // For these SPI_SET actions the BOOL itself is passed in pvParam (cast to a pointer),
        // NOT a pointer to a BOOL. Passing an allocated pointer would always be read as TRUE,
        // which e.g. turned SPI_SETDISABLEOVERLAPPEDCONTENT ("Remove background images") on.
        private static void SetPvBool(uint action, bool enabled)
        {
            SetValue(action, enabled ? 1u : 0u);
        }
    }
}



