#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
using System;
using System.Runtime.InteropServices;

namespace Faolline.Accessibility
{
    /// <summary>Whether a Windows contrast theme is on.</summary>
    internal static class WindowsContrast
    {
        private const uint GetHighContrast = 0x0042;
        private const uint HighContrastOn = 0x1;

        [StructLayout(LayoutKind.Sequential)]
        private struct HighContrast
        {
            public uint Size;
            public uint Flags;
            public IntPtr Scheme;
        }

        [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
        private static extern bool SystemParametersInfo(uint action, uint size, ref HighContrast value, uint update);

        public static bool Requested()
        {
            var value = new HighContrast { Size = (uint)Marshal.SizeOf<HighContrast>() };
            return SystemParametersInfo(GetHighContrast, value.Size, ref value, 0) && (value.Flags & HighContrastOn) != 0;
        }
    }
}
#endif
