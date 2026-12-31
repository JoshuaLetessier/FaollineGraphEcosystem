#if UNITY_EDITOR_OSX || (UNITY_STANDALONE_OSX && !UNITY_EDITOR)
using System;
using System.Runtime.InteropServices;

namespace Faolline.Accessibility
{
    /// <summary>Whether macOS "Increase contrast" is on.</summary>
    internal static class MacContrast
    {
        private const string Objc = "/usr/lib/libobjc.A.dylib";

        [DllImport(Objc)] private static extern IntPtr objc_getClass(string name);
        [DllImport(Objc)] private static extern IntPtr sel_registerName(string name);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] private static extern IntPtr Send(IntPtr target, IntPtr selector);
        [DllImport(Objc, EntryPoint = "objc_msgSend")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool SendBool(IntPtr target, IntPtr selector);

        public static bool Requested()
        {
            var type = objc_getClass("NSWorkspace");
            if (type == IntPtr.Zero) return false;
            var workspace = Send(type, sel_registerName("sharedWorkspace"));
            return workspace != IntPtr.Zero
                && SendBool(workspace, sel_registerName("accessibilityDisplayShouldIncreaseContrast"));
        }
    }
}
#endif
