#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.Runtime.InteropServices;
#endif
using UnityEngine;

namespace Cardian
{
    /// <summary>
    /// 캡처·자동 실행 창이 포커스를 빼앗지 않게(사용자 12-02: "서브모니터에서 실행될 때마다 메인 모니터 게임의 마우스 잠금이 풀린다").
    /// <c>-cdBack &lt;hwnd&gt;</c>(실행한 쪽이 넘긴 원래 앞 창) 또는 <c>-cdNoFocus</c>가 있으면:
    /// 이 창에 WS_EX_NOACTIVATE를 붙여 눌러도 활성화되지 않게 하고, 켜지는 동안 앞 창이 되면 원래 창에 포커스를 돌려준다(처음 몇 초 동안 반복).
    /// 실행은 <c>Tools/run_nofocus.ps1</c>(활성화 없이 띄우기)로. 평소 실행에는 아무 일도 안 한다.
    /// </summary>
    public static class WindowFocus
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowExW(IntPtr parent, IntPtr after, string cls, string title);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetWindowLongPtr(IntPtr h, int i);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] static extern IntPtr SetWindowLongPtr(IntPtr h, int i, IntPtr v);
        [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
        const int GWL_EXSTYLE = -20;
        const long WS_EX_NOACTIVATE = 0x08000000L;

        static bool _on;
        static IntPtr _back;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        static void Early()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-cdNoFocus") _on = true;
                if (args[i] == "-cdBack" && i + 1 < args.Length && long.TryParse(args[i + 1], out long h)) { _on = true; _back = new IntPtr(h); }
            }
            if (_on) Apply();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Late()
        {
            if (!_on) return;
            var go = new GameObject("WindowFocus") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<Runner>();
        }

        /// <summary>이 프로세스의 Unity 창(클래스 UnityWndClass, 같은 pid). 다른 Unity 게임 창을 잡지 않게 pid로 거른다.</summary>
        static IntPtr OwnWindow()
        {
            uint me = GetCurrentProcessId();
            IntPtr h = IntPtr.Zero;
            while ((h = FindWindowExW(IntPtr.Zero, h, "UnityWndClass", null)) != IntPtr.Zero)
            {
                GetWindowThreadProcessId(h, out uint pid);
                if (pid == me) return h;
            }
            return IntPtr.Zero;
        }

        static void Apply()
        {
            var w = OwnWindow();
            if (w == IntPtr.Zero) return;
            long ex = GetWindowLongPtr(w, GWL_EXSTYLE).ToInt64();
            if ((ex & WS_EX_NOACTIVATE) == 0) SetWindowLongPtr(w, GWL_EXSTYLE, new IntPtr(ex | WS_EX_NOACTIVATE));
            if (_back != IntPtr.Zero && IsWindow(_back) && GetForegroundWindow() == w) SetForegroundWindow(_back);
        }

        sealed class Runner : MonoBehaviour
        {
            IEnumerator Start()
            {
                // 해상도·모니터 옮기기(-monitor 2) 뒤에 Unity가 창을 다시 앞으로 올릴 수 있어 처음 6초 동안 거듭 확인
                for (int i = 0; i < 30; i++) { Apply(); yield return new WaitForSecondsRealtime(0.2f); }
                for (int i = 0; i < 10; i++) { Apply(); yield return new WaitForSecondsRealtime(1f); }
            }
        }
#endif
    }
}
