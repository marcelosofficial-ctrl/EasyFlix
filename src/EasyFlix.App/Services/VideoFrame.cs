using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using EasyFlix.Core.Services;

namespace EasyFlix.App.Services;

/// <summary>A picture out of a video, the one Windows shows in its folders. The video itself is only read.</summary>
public static class VideoFrame
{
    private const int ThumbnailOnly = 8;

    /// <returns>Where the picture was saved, or null if Windows has none for this video.</returns>
    public static Task<string?> SaveAsync(string video, string folder, string titleId)
    {
        var done = new TaskCompletionSource<string?>();
        // The programs that make these pictures expect a thread of this kind.
        var thread = new Thread(() =>
        {
            try { done.SetResult(Save(video, Path.Combine(folder, titleId + HomeVideo.FrameEnding))); }
            catch (Exception problem) when (problem is COMException or IOException or UnauthorizedAccessException or InvalidCastException or ArgumentException) { done.SetResult(null); }
            catch (Exception problem) { done.SetException(problem); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return done.Task;
    }

    private static string Save(string video, string picture)
    {
        SHCreateItemFromParsingName(video, 0, typeof(IShellItemImageFactory).GUID, out var item);
        var bitmap = item.GetImage(new NativeSize(800, 800), ThumbnailOnly);
        try
        {
            var encoder = new JpegBitmapEncoder { QualityLevel = 88 };
            encoder.Frames.Add(BitmapFrame.Create(Imaging.CreateBitmapSourceFromHBitmap(bitmap, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions())));
            Directory.CreateDirectory(Path.GetDirectoryName(picture)!);
            using var file = File.Create(picture);
            encoder.Save(file);
            return picture;
        }
        finally
        {
            DeleteObject(bitmap);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct NativeSize(int Width, int Height);

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        nint GetImage(NativeSize size, int flags);
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    private static extern void SHCreateItemFromParsingName(string path, nint context, in Guid id, out IShellItemImageFactory item);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(nint handle);
}
