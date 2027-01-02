using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Runtime.Versioning;
using System.Text;

namespace EasyFlix.Core.Services;

public enum ShortcutChange { None, Created, Updated }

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

    /// <summary>Writes the shortcut if it is missing or different. Without an icon of its own it keeps the one that is there.</summary>
    public ShortcutChange Repair(string path)
    {
        if (!path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"{path} does not end in .lnk, so it can't be a shortcut.");

        var before = File.Exists(path) ? Load(path) : null;
        var wanted = this with { Icon = Icon ?? before?.Icon };
        if (before is not null && wanted.SameAs(before)) return ShortcutChange.None;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        wanted.Save(path);
        return before is null ? ShortcutChange.Created : ShortcutChange.Updated;
    }

    // Windows gives folders back in their own capitals, not in the ones they were saved with.
    private bool SameAs(WindowsShortcut other) =>
        Description == other.Description
        && string.Equals(Target, other.Target, StringComparison.OrdinalIgnoreCase)
        && string.Equals(WorkingDirectory, other.WorkingDirectory, StringComparison.OrdinalIgnoreCase)
        && string.Equals(Icon, other.Icon, StringComparison.OrdinalIgnoreCase);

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
