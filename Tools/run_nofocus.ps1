# 게임 창을 "활성화하지 않고" 띄워 끝날 때까지 기다린다(사용자 12-02: 서브모니터 실행이 메인 모니터 게임의 마우스 잠금을 푸는 문제).
# 지금 앞에 있는 창의 핸들을 -cdBack 으로 넘겨, 게임(WindowFocus.cs)이 혹시 포커스를 가져가면 바로 돌려주게 한다.
# 쓰기: powershell -NoProfile -ExecutionPolicy Bypass -File Tools/run_nofocus.ps1 -Exe Builds/Win64/Cardian.exe -ArgLine "-monitor 2 -cdField ..."
param(
    [Parameter(Mandatory = $true)][string]$Exe,
    [string]$ArgLine = ""
)
Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class NoFocusLaunch {
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct STARTUPINFO {
        public int cb; public string lpReserved; public string lpDesktop; public string lpTitle;
        public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
        public short wShowWindow, cbReserved2; public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
    }
    [StructLayout(LayoutKind.Sequential)]
    public struct PROCESS_INFORMATION { public IntPtr hProcess, hThread; public int dwProcessId, dwThreadId; }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool CreateProcessW(string app, System.Text.StringBuilder cmd, IntPtr pa, IntPtr ta, bool inherit, int flags, IntPtr env, string dir, ref STARTUPINFO si, out PROCESS_INFORMATION pi);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr h, uint ms);
    [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(IntPtr h, out uint code);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    const int STARTF_USESHOWWINDOW = 1; const short SW_SHOWNOACTIVATE = 4;
    public static int Run(string exe, string args, string dir) {
        var si = new STARTUPINFO(); si.cb = Marshal.SizeOf(typeof(STARTUPINFO));
        si.dwFlags = STARTF_USESHOWWINDOW; si.wShowWindow = SW_SHOWNOACTIVATE;
        var cmd = new System.Text.StringBuilder("\"" + exe + "\" " + args);
        PROCESS_INFORMATION pi;
        if (!CreateProcessW(null, cmd, IntPtr.Zero, IntPtr.Zero, false, 0, IntPtr.Zero, dir, ref si, out pi)) return -1;
        WaitForSingleObject(pi.hProcess, 0xFFFFFFFF);
        uint code; GetExitCodeProcess(pi.hProcess, out code);
        CloseHandle(pi.hThread); CloseHandle(pi.hProcess);
        return (int)code;
    }
}
"@
$full = (Resolve-Path $Exe).Path
$back = [NoFocusLaunch]::GetForegroundWindow().ToInt64()
$code = [NoFocusLaunch]::Run($full, "$ArgLine -cdBack $back", (Split-Path $full))
exit $code
