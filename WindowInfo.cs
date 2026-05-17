using System;

namespace WindowResizer;

internal class WindowInfo
{
    public IntPtr Handle { get; }
    private readonly string _title;
    public WindowInfo(IntPtr h, string t) { Handle = h; _title = t; }
    public override string ToString()
    {
        return _title;
    }
}