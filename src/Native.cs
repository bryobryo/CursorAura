using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

static class Native
{
    [StructLayout(LayoutKind.Sequential)] public struct Point { public int X,Y; public Point(int x,int y){X=x;Y=y;} }
    [StructLayout(LayoutKind.Sequential)] public struct Size { public int W,H; public Size(int w,int h){W=w;H=h;} }
    [StructLayout(LayoutKind.Sequential)] public struct Blend { public byte Op,Flags,Alpha,Format; }
    [StructLayout(LayoutKind.Sequential)] public struct CursorInfo { public int Size,Flags; public IntPtr Cursor; public Point Position; }
    [StructLayout(LayoutKind.Sequential)] public struct IconInfo {
        [MarshalAs(UnmanagedType.Bool)] public bool Icon;
        public uint HotX,HotY; public IntPtr Mask,Color;
    }
    [StructLayout(LayoutKind.Sequential)] public struct BitmapInfo {
        public uint Size; public int Width,Height; public ushort Planes,Bits;
        public uint Compression,ImageSize; public int XPels,YPels; public uint Colors,Important;
    }
    [StructLayout(LayoutKind.Sequential)] public struct BitmapObject {
        public int Type,Width,Height,Stride; public ushort Planes,Bits; public IntPtr Data;
    }
    [DllImport("user32.dll",SetLastError=true)] public static extern bool UpdateLayeredWindow(IntPtr window,IntPtr dst,ref Point location,ref Size size,IntPtr src,ref Point origin,int color,ref Blend blend,uint flags);
    [DllImport("user32.dll",SetLastError=true)] public static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int w,int h,uint flags);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr window,int command);
    [DllImport("user32.dll",SetLastError=true)] public static extern bool GetCursorInfo(ref CursorInfo info);
    [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(Point point,uint flags);
    [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr monitor,int type,out uint x,out uint y);
    [DllImport("user32.dll",SetLastError=true)] public static extern IntPtr CreateIconIndirect(ref IconInfo info);
    [DllImport("user32.dll")] public static extern IntPtr CopyIcon(IntPtr icon);
    [DllImport("user32.dll")] public static extern bool DestroyCursor(IntPtr cursor);
    [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr icon);
    [DllImport("user32.dll")] public static extern IntPtr LoadCursor(IntPtr instance,IntPtr id);
    [DllImport("user32.dll",SetLastError=true)] public static extern bool SetSystemCursor(IntPtr cursor,uint id);
    [DllImport("user32.dll",SetLastError=true)] public static extern bool GetIconInfo(IntPtr icon,out IconInfo info);
    [DllImport("user32.dll")] public static extern bool SystemParametersInfo(uint action,uint param,IntPtr data,uint flags);
    [DllImport("user32.dll",SetLastError=true)] public static extern bool RegisterHotKey(IntPtr window,int id,uint modifiers,uint key);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr window,int id);
    [DllImport("gdi32.dll",SetLastError=true)] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll",SetLastError=true)] public static extern IntPtr CreateDIBSection(IntPtr dc,ref BitmapInfo info,uint usage,out IntPtr bits,IntPtr section,uint offset);
    [DllImport("gdi32.dll",SetLastError=true)] public static extern IntPtr CreateBitmap(int w,int h,uint planes,uint bits,byte[] data);
    [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] public static extern int GetObject(IntPtr obj,int size,out BitmapObject value);
    [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] public static extern IntPtr GetThreadDesktop(uint thread);
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] public static extern bool GetUserObjectInformation(IntPtr obj,int index,StringBuilder value,uint length,out uint needed);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(string cls,string title);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern uint RegisterWindowMessage(string message);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr window,uint message,IntPtr wp,IntPtr lp);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr window,out uint pid);
    [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(uint pid);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(Point point);
    [DllImport("user32.dll",SetLastError=true)] public static extern bool DrawIconEx(IntPtr dc,int x,int y,IntPtr icon,int w,int h,uint step,IntPtr brush,uint flags);
    [DllImport("user32.dll")] public static extern uint GetGuiResources(IntPtr process,uint flags);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] public static extern IntPtr CreateWaitableTimerEx(IntPtr attributes,string name,uint flags,uint access);
    [DllImport("kernel32.dll",SetLastError=true)] public static extern bool SetWaitableTimer(IntPtr timer,ref long due,int period,IntPtr callback,IntPtr arg,bool resume);
    public static void Check(bool value) { if(!value) throw new Win32Exception(Marshal.GetLastWin32Error()); }
    public static string DesktopName() {
        var text=new StringBuilder(256); uint needed;
        Check(GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()),2,text,512,out needed));
        return text.ToString();
    }
    public static double ScaleAt(Point point) {
        uint x,y;
        try { if(GetDpiForMonitor(MonitorFromPoint(point,2),0,out x,out y)==0) return x/96.0; }
        catch(DllNotFoundException) { }
        return 1;
    }
    public static string CursorDescription(IntPtr cursor) {
        IconInfo info; Check(GetIconInfo(cursor,out info));
        try {
            BitmapObject b; Check(GetObject(info.Color,Marshal.SizeOf(typeof(BitmapObject)),out b)!=0);
            return b.Width+"x"+b.Height+"@"+info.HotX+","+info.HotY;
        } finally { if(info.Mask!=IntPtr.Zero) DeleteObject(info.Mask); if(info.Color!=IntPtr.Zero) DeleteObject(info.Color); }
    }
}

