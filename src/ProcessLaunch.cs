using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace MultiBrowser
{
    /// <summary>
    /// 提权 / 降权启动。
    /// 程序本身以管理员运行（为了能写数据目录），但浏览器必须用「当前登录用户」的普通权限启动，
    /// 否则浏览器会以管理员身份运行，既不安全，部分站点和自动更新也会出问题。
    /// </summary>
    internal static class ProcessLaunch
    {
        private static bool? elevated;

        public static bool IsElevated
        {
            get
            {
                if (elevated == null)
                {
                    try
                    {
                        using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                        {
                            WindowsPrincipal p = new WindowsPrincipal(id);
                            elevated = p.IsInRole(WindowsBuiltInRole.Administrator);
                        }
                    }
                    catch { elevated = false; }
                }
                return elevated.Value;
            }
        }

        /// <summary>
        /// 以普通用户权限启动进程：复制桌面资源管理器(explorer.exe)的令牌来创建进程。
        /// 返回 false 表示降权失败，调用方可退回到普通启动。
        /// </summary>
        public static bool StartAsDesktopUser(string exe, string args, string workDir, out int pid)
        {
            pid = 0;
            IntPtr shellWnd = GetShellWindow();
            if (shellWnd == IntPtr.Zero) return false;

            uint shellPid;
            GetWindowThreadProcessId(shellWnd, out shellPid);
            if (shellPid == 0) return false;

            IntPtr hProc = OpenProcess(PROCESS_QUERY_INFORMATION, false, shellPid);
            if (hProc == IntPtr.Zero) return false;

            IntPtr hToken = IntPtr.Zero;
            IntPtr hNewToken = IntPtr.Zero;
            IntPtr envBlock = IntPtr.Zero;
            bool ok = false;
            try
            {
                if (!OpenProcessToken(hProc, TOKEN_QUERY | TOKEN_DUPLICATE | TOKEN_ASSIGN_PRIMARY, out hToken)) return false;
                if (!DuplicateTokenEx(hToken, MAXIMUM_ALLOWED, IntPtr.Zero, SecurityImpersonation, TokenPrimary, out hNewToken)) return false;

                STARTUPINFO si = new STARTUPINFO();
                si.cb = Marshal.SizeOf(typeof(STARTUPINFO));
                PROCESS_INFORMATION pi = new PROCESS_INFORMATION();
                string cmd = "\"" + exe + "\" " + args;

                // 用 explorer 的环境块，保证浏览器拿到正确的用户变量（如 %USERPROFILE%）
                uint flags = 0;
                if (CreateEnvironmentBlock(out envBlock, hNewToken, false))
                {
                    flags = CREATE_UNICODE_ENVIRONMENT;
                }
                else
                {
                    envBlock = IntPtr.Zero;
                }

                ok = CreateProcessWithTokenW(hNewToken, LOGON_WITH_PROFILE, exe, cmd,
                                             flags, envBlock, workDir, ref si, out pi);
                if (ok)
                {
                    pid = pi.dwProcessId;
                    if (pi.hThread != IntPtr.Zero) CloseHandle(pi.hThread);
                    if (pi.hProcess != IntPtr.Zero) CloseHandle(pi.hProcess);
                }
            }
            catch
            {
                ok = false;
            }
            finally
            {
                if (envBlock != IntPtr.Zero) DestroyEnvironmentBlock(envBlock);
                if (hNewToken != IntPtr.Zero) CloseHandle(hNewToken);
                if (hToken != IntPtr.Zero) CloseHandle(hToken);
                CloseHandle(hProc);
            }
            return ok;
        }

        private const uint PROCESS_QUERY_INFORMATION = 0x0400;
        private const uint TOKEN_QUERY = 0x0008;
        private const uint TOKEN_DUPLICATE = 0x0002;
        private const uint TOKEN_ASSIGN_PRIMARY = 0x0001;
        private const uint MAXIMUM_ALLOWED = 0x02000000;
        private const int SecurityImpersonation = 2;
        private const int TokenPrimary = 1;
        private const uint LOGON_WITH_PROFILE = 0x00000001;
        private const uint CREATE_UNICODE_ENVIRONMENT = 0x00000400;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct STARTUPINFO
        {
            public int cb;
            public string lpReserved;
            public string lpDesktop;
            public string lpTitle;
            public int dwX;
            public int dwY;
            public int dwXSize;
            public int dwYSize;
            public int dwXCountChars;
            public int dwYCountChars;
            public int dwFillAttribute;
            public int dwFlags;
            public short wShowWindow;
            public short cbReserved2;
            public IntPtr lpReserved2;
            public IntPtr hStdInput;
            public IntPtr hStdOutput;
            public IntPtr hStdError;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROCESS_INFORMATION
        {
            public IntPtr hProcess;
            public IntPtr hThread;
            public int dwProcessId;
            public int dwThreadId;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetShellWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool OpenProcessToken(IntPtr processHandle, uint desiredAccess, out IntPtr tokenHandle);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool DuplicateTokenEx(IntPtr existingToken, uint desiredAccess, IntPtr tokenAttributes,
            int impersonationLevel, int tokenType, out IntPtr newToken);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CreateProcessWithTokenW(IntPtr hToken, uint dwLogonFlags, string lpApplicationName,
            string lpCommandLine, uint dwCreationFlags, IntPtr lpEnvironment, string lpCurrentDirectory,
            ref STARTUPINFO lpStartupInfo, out PROCESS_INFORMATION lpProcessInformation);

        [DllImport("userenv.dll", SetLastError = true)]
        private static extern bool CreateEnvironmentBlock(out IntPtr lpEnvironment, IntPtr hToken, bool bInherit);

        [DllImport("userenv.dll", SetLastError = true)]
        private static extern bool DestroyEnvironmentBlock(IntPtr lpEnvironment);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);
    }
}
