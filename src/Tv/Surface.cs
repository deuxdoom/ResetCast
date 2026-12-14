using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ResetCast.Tv;

// GDI+와 UpdateLayeredWindow가 같은 하향식 DIB를 사용합니다.
internal sealed class Surface : IDisposable
{
    [DllImport("gdi32")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32")] private static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32")] private static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32")] private static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32", SetLastError = true)]
    private static extern IntPtr CreateDIBSection(IntPtr dc, int[] info, uint usage, out IntPtr data,
                                                   IntPtr section, uint offset);
    [DllImport("user32", SetLastError = true)]
    private static extern bool UpdateLayeredWindow(IntPtr window, IntPtr dst, IntPtr pos, ref Size size,
        IntPtr src, ref Point at, uint key, ref uint blend, uint flags);
    [DllImport("user32")] internal static extern int GetDpiForWindow(IntPtr hwnd);

    private IntPtr dc, dib, previous;
    internal readonly Bitmap Image;

    internal Surface(int width, int height)
    {
        try
        {
            dc = CreateCompatibleDC(IntPtr.Zero);
            int[] info = { 40, width, -height, 1 | 32 << 16, 0, 0, 0, 0, 0, 0 };
            dib = CreateDIBSection(dc, info, 0, out var data, IntPtr.Zero, 0);
            if (dc == IntPtr.Zero || dib == IntPtr.Zero ||
                (previous = SelectObject(dc, dib)) == IntPtr.Zero) throw new Win32Exception();
            Image = new Bitmap(width, height, width * 4, PixelFormat.Format32bppPArgb, data);
        }
        catch { Dispose(); throw; }
    }

    internal bool Present(IntPtr window)
    {
        var size = Image.Size;
        Point zero = default;
        uint blend = 0x01ff0000; // AC_SRC_OVER, 불투명도 255, AC_SRC_ALPHA
        return UpdateLayeredWindow(window, IntPtr.Zero, IntPtr.Zero, ref size, dc, ref zero, 0, ref blend, 2);
    }

    public void Dispose()
    {
        Image?.Dispose();
        if (previous != IntPtr.Zero) SelectObject(dc, previous);
        if (dib != IntPtr.Zero) DeleteObject(dib);
        if (dc != IntPtr.Zero) DeleteDC(dc);
        dc = dib = previous = IntPtr.Zero;
    }
}
