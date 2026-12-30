using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Runtime.Versioning;
using System.Text;

namespace EasyFlix.Core.Services;

/// <summary>A .lnk file, through the interface Windows itself uses. WScript.Shell only knows the letters of the PC's code page.</summary>
[SupportedOSPlatform("windows")]
public sealed record WindowsShortcut(string Target, string WorkingDirectory, string Description, string? Icon)
{
    private const int TextLength = 1024;
    private const int KeepPathAsStored = 4; // SLGP_RAWPATH

    public static WindowsShortcut Load(string path) => Use(link =>
    {
        ((IPersistFile)link).Load(path, 0);
        var text = new StringBuilder(TextLength);
        link.GetPath(text, TextLength, IntPtr.Zero, KeepPathAsStored);
        var target = text.ToString();
        link.GetWorkingDirectory(text, TextLength);
        var workingDirectory = text.ToString();
        link.GetDescription(text, TextLength);
        var description = text.ToString();
        link.GetIconLocation(text, TextLength, out _);
        return new WindowsShortcut(target, workingDirectory, description, text.Length == 0 ? null : text.ToString());
    });

    public void Save(string path) => Use(link =>
    {
        link.SetPath(Target);
        link.SetWorkingDirectory(WorkingDirectory);
        link.SetDescription(Description.Length < TextLength ? Description : Description[..(TextLength - 1)]);
        if (Icon is not null) link.SetIconLocation(Icon, 0);
        ((IPersistFile)link).Save(path, true);
        return true;
    });

    private static T Use<T>(Func<IShellLink, T> action)
    {
        var link = (IShellLink)new ShellLink();
        try { return action(link); }
        finally { Marshal.FinalReleaseComObject(link); }
    }

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    private class ShellLink;

    // The order of the methods is the interface. Those EasyFlix does not use are only there to keep it.
    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellLink
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int length, IntPtr findData, int flags);
        void GetIDList(out IntPtr list);
        void SetIDList(IntPtr list);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder text, int length);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string text);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int length);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string path);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder text, int length);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string text);
        void GetHotkey(out short key);
        void SetHotkey(short key);
        void GetShowCmd(out int command);
        void SetShowCmd(int command);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int length, out int index);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string path, int index);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, int reserved);
        void Resolve(IntPtr window, int flags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string path);
    }
}
