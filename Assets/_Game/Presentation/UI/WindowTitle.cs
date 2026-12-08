using System;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System.Runtime.InteropServices;
using System.Text;
#endif

namespace MarbleRush.Presentation
{
    /// <summary>
    /// Sets the Windows title bar text. Window capture does not record the title bar, so it carries
    /// streamer-only status (requirements §12). Does nothing in the Editor and on other platforms.
    /// </summary>
    public static class WindowTitle
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        delegate bool EnumWindowsProc(IntPtr window, IntPtr parameter);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern bool SetWindowTextW(IntPtr window, string text);

        [DllImport("user32.dll")]
        static extern bool EnumThreadWindows(uint threadId, EnumWindowsProc callback, IntPtr parameter);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetClassNameW(IntPtr window, StringBuilder className, int maxCount);

        [DllImport("kernel32.dll")]
        static extern uint GetCurrentThreadId();

        static readonly EnumWindowsProc Visitor = FindUnityWindow;
        static IntPtr _window;

        [AOT.MonoPInvokeCallback(typeof(EnumWindowsProc))]
        static bool FindUnityWindow(IntPtr window, IntPtr parameter)
        {
            var className = new StringBuilder(64);
            GetClassNameW(window, className, className.Capacity);
            if (className.ToString() != "UnityWndClass")
                return true;
            _window = window;
            return false;
        }
#endif

        /// <summary>Must be called from the main thread, which owns the game window.</summary>
        public static void Set(string title)
        {
            if (title == null) throw new ArgumentNullException(nameof(title));
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (_window == IntPtr.Zero)
                EnumThreadWindows(GetCurrentThreadId(), Visitor, IntPtr.Zero);
            if (_window != IntPtr.Zero)
                SetWindowTextW(_window, title);
#endif
        }
    }
}
