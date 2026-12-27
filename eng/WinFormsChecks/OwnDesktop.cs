using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Subhu.UI.WinForms.Checks;

/// <summary>
/// Runs this program again on a new Windows desktop that nobody sees. There no other program can hold the foreground, so the
/// windows of the checks always get the focus.
/// </summary>
internal static unsafe partial class OwnDesktop
{
    private const string Variable = "SUBHU_CHECKS_DESKTOP";

    /// <summary>Whether this process, or the one that started it, was started by <see cref="Run"/>.</summary>
    public static bool IsActive => Environment.GetEnvironmentVariable(Variable) is not null;

    /// <summary>Starts this program with the output of this process, waits for it and returns its exit code.</summary>
    public static int Run(string argument)
    {
        const uint GenericAll = 0x10000000;
        const int UseStandardHandles = 0x0100;
        const uint Infinite = 0xFFFFFFFF;
        const uint WaitFailed = 0xFFFFFFFF;

        // Two runs at the same time must not share a desktop, because they would take the focus from each other.
        var name = $"SubhuChecks-{Environment.ProcessId}";
        var desktop = Check(CreateDesktop(name, 0, 0, 0, GenericAll, 0));
        try
        {
            // The new process and the processes that it starts inherit this. They also inherit the desktop.
            Environment.SetEnvironmentVariable(Variable, name);
            var commandLine = $"\"{Environment.ProcessPath}\" {argument}\0".ToCharArray(); // Windows can write to it.
            ProcessInformation process;
            fixed (char* desktopName = name, command = commandLine)
            {
                var startup = new StartupInfo
                {
                    Size = sizeof(StartupInfo),
                    Desktop = desktopName,
                    Flags = UseStandardHandles,
                    Input = GetStdHandle(-10),
                    Output = GetStdHandle(-11),
                    Error = GetStdHandle(-12),
                };
                Check(CreateProcess(null, command, 0, 0, true, 0, 0, null, &startup, &process));
            }

            try
            {
                Check(WaitForSingleObject(process.Process, Infinite) != WaitFailed);
                Check(GetExitCodeProcess(process.Process, out var exitCode));
                return exitCode;
            }
            finally
            {
                CloseHandle(process.Thread);
                CloseHandle(process.Process);
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable(Variable, null);
            CloseDesktop(desktop);
        }
    }

    private static T Check<T>(T result)
        where T : struct => result.Equals(default(T)) ? throw new Win32Exception() : result;

    [StructLayout(LayoutKind.Sequential)]
    private struct StartupInfo
    {
        public int Size;
        public char* Reserved;
        public char* Desktop;
        public char* Title;
        public int X;
        public int Y;
        public int Width;
        public int Height;
        public int WidthInCharacters;
        public int HeightInCharacters;
        public int FillAttribute;
        public int Flags;
        public short ShowWindow;
        public short Reserved2Size;
        public nint Reserved2;
        public nint Input;
        public nint Output;
        public nint Error;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInformation
    {
        public nint Process;
        public nint Thread;
        public int ProcessId;
        public int ThreadId;
    }

    [LibraryImport("user32.dll", EntryPoint = "CreateDesktopW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint CreateDesktop(string name, nint device, nint mode, int flags, uint access, nint security);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseDesktop(nint desktop);

    [LibraryImport("kernel32.dll", EntryPoint = "CreateProcessW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CreateProcess(
        char* application, char* commandLine, nint processSecurity, nint threadSecurity, [MarshalAs(UnmanagedType.Bool)] bool inheritHandles,
        int flags, nint environment, char* folder, StartupInfo* startup, ProcessInformation* process);

    [LibraryImport("kernel32.dll")]
    private static partial nint GetStdHandle(int which);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    private static partial uint WaitForSingleObject(nint handle, uint milliseconds);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetExitCodeProcess(nint process, out int exitCode);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);
}
